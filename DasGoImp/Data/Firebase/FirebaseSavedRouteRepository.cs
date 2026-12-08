namespace DasGoImp.Data.Firebase;

/// <summary>
/// Cloud Firestore implementation of <see cref="ISavedRouteRepository"/> stored under users/{userId}/savedRoutes.
/// </summary>
public sealed class FirebaseSavedRouteRepository : ISavedRouteRepository
{
    private readonly FirestoreRestClient _firestore;

    public FirebaseSavedRouteRepository(FirestoreRestClient firestore)
    {
        _firestore = firestore ?? throw new ArgumentNullException(nameof(firestore));
    }

    public async Task<IReadOnlyList<SavedRouteEntity>> GetByUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId))
            return [];

        var collectionPath = BuildCollectionPath(userId);
        var docs = await _firestore.ListDocumentsAsync(collectionPath, cancellationToken: cancellationToken);

        return docs
            .Select(FirestoreDocumentMapper.ToSavedRouteEntity)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToList();
    }

    public async Task<bool> ExistsAsync(
        string userId,
        string startName,
        string destinationName,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetByUserAsync(userId, cancellationToken);
        return HasMatchingRoute(existing, startName, destinationName);
    }

    public async Task<SavedRouteEntity?> AddAsync(
        string userId,
        RouteSelection route,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        var existing = await GetByUserAsync(userId, cancellationToken);
        if (HasMatchingRoute(existing, route.StartingPoint.Name, route.Destination.Name))
            return null;

        var entity = SavedRouteEntity.FromRouteSelection(userId, route);
        var docPath = $"{BuildCollectionPath(userId)}/{Uri.EscapeDataString(entity.Id)}";
        var fields = FirestoreDocumentMapper.ToSavedRouteFields(entity);

        await _firestore.UpsertDocumentAsync(docPath, fields, cancellationToken: cancellationToken);
        return entity;
    }

    public async Task<bool> RemoveAsync(
        string userId,
        string savedRouteId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(savedRouteId))
            return false;

        var docPath = $"{BuildCollectionPath(userId)}/{Uri.EscapeDataString(savedRouteId)}";
        return await _firestore.DeleteDocumentAsync(docPath, cancellationToken);
    }

    private static string BuildCollectionPath(string userId)
        => $"users/{Uri.EscapeDataString(userId)}/savedRoutes";

    private static bool HasMatchingRoute(
        IEnumerable<SavedRouteEntity> existing,
        string startName,
        string destinationName)
    {
        return existing.Any(item =>
            string.Equals(item.StartName, startName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(item.DestinationName, destinationName, StringComparison.OrdinalIgnoreCase));
    }
}

