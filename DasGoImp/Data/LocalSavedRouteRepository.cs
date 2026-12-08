using System.Text.Json;
using DasGoImp.Services;
using Microsoft.Maui.Storage;

namespace DasGoImp.Data;

/// <summary>
/// Local Preferences-backed implementation of <see cref="ISavedRouteRepository"/> scoped by UserId.
/// </summary>
public sealed class LocalSavedRouteRepository : ISavedRouteRepository
{
    private const string SavedRoutesPreferenceKey = "dasgo_saved_routes_v1";
    private const string DemoSeededPreferenceKey = "dasgo_demo_routes_seeded_v1";

    private readonly object _syncLock = new();
    private List<SavedRouteEntity>? _entities;

    public Task<IReadOnlyList<SavedRouteEntity>> GetByUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId))
            return Task.FromResult<IReadOnlyList<SavedRouteEntity>>([]);

        lock (_syncLock)
        {
            var list = EnsureLoaded()
                .Where(item => string.Equals(item.UserId, userId, StringComparison.Ordinal))
                .OrderByDescending(item => item.CreatedAtUtc)
                .ToList();
            return Task.FromResult<IReadOnlyList<SavedRouteEntity>>(list);
        }
    }

    public Task<bool> ExistsAsync(
        string userId,
        string startName,
        string destinationName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId))
            return Task.FromResult(false);

        lock (_syncLock)
        {
            var exists = ExistsInternal(EnsureLoaded(), userId, startName, destinationName);
            return Task.FromResult(exists);
        }
    }

    public Task<SavedRouteEntity?> AddAsync(
        string userId,
        RouteSelection route,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId))
            return Task.FromResult<SavedRouteEntity?>(null);

        lock (_syncLock)
        {
            var entities = EnsureLoaded();
            if (ExistsInternal(entities, userId, route.StartingPoint.Name, route.Destination.Name))
                return Task.FromResult<SavedRouteEntity?>(null);

            var entity = SavedRouteEntity.FromRouteSelection(userId, route);
            entities.Add(entity);
            Persist(entities);
            return Task.FromResult<SavedRouteEntity?>(entity);
        }
    }

    public Task<bool> RemoveAsync(
        string userId,
        string savedRouteId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(savedRouteId))
            return Task.FromResult(false);

        lock (_syncLock)
        {
            var entities = EnsureLoaded();
            var removedCount = entities.RemoveAll(item =>
                string.Equals(item.UserId, userId, StringComparison.Ordinal) &&
                string.Equals(item.Id, savedRouteId, StringComparison.Ordinal));

            if (removedCount > 0)
                Persist(entities);

            return Task.FromResult(removedCount > 0);
        }
    }

    private List<SavedRouteEntity> EnsureLoaded()
    {
        if (_entities is not null)
            return _entities;

        List<SavedRouteEntity> loaded = [];
        var alreadySeededDemo = false;

        try
        {
            var json = Preferences.Default.Get(SavedRoutesPreferenceKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(json))
                loaded = JsonSerializer.Deserialize<List<SavedRouteEntity>>(json) ?? [];

            alreadySeededDemo = Preferences.Default.Get(DemoSeededPreferenceKey, false);
        }
        catch
        {
            // Fall back to in-memory storage when Preferences is unavailable.
        }

        if (!alreadySeededDemo)
        {
            SeedDemoUserRoutes(loaded);
            Persist(loaded);
            MarkDemoSeeded();
        }

        _entities = loaded;
        return _entities;
    }

    private static void SeedDemoUserRoutes(List<SavedRouteEntity> entities)
    {
        var baseTime = DateTime.UtcNow.AddMinutes(-10);
        var starterRoutes = new RouteSelection[]
        {
            new(RouteDataStore.RecentPlaces[3], RouteDataStore.RecentPlaces[5]),
            new(
                new PlaceItem("Dasma Bayan", "Zone I (Pob.), Dasmariñas City, Cavite", 14.326752, 120.936308),
                new PlaceItem("Vista Mall", "Aguinaldo Highway, Dasmariñas City, Cavite", 14.317633, 120.944785)),
            new(
                new PlaceItem("Blvd Rd", "Governor D. Mangubat Blvd, Dasmariñas City, Cavite", 14.326893, 120.946161),
                RouteDataStore.RecentPlaces[0]),
            new(
                new PlaceItem("Robinson Pala - Pala", "Governor Drive, Sampaloc I, Dasmariñas City, Cavite", 14.300918, 120.954297),
                new PlaceItem("Paliparan III", "Molino - Paliparan Rd, Dasmariñas City, Cavite", 14.320521, 120.985000))
        };

        for (var i = 0; i < starterRoutes.Length; i++)
        {
            var route = starterRoutes[i];
            if (ExistsInternal(entities, AuthService.DemoUserId, route.StartingPoint.Name, route.Destination.Name))
                continue;

            var entity = SavedRouteEntity.FromRouteSelection(AuthService.DemoUserId, route);
            entity.CreatedAtUtc = baseTime.AddMinutes(-i);
            entities.Add(entity);
        }
    }

    private static bool ExistsInternal(
        List<SavedRouteEntity> entities,
        string userId,
        string startName,
        string destinationName)
    {
        return entities.Any(existing =>
            string.Equals(existing.UserId, userId, StringComparison.Ordinal) &&
            string.Equals(existing.StartName, startName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(existing.DestinationName, destinationName, StringComparison.OrdinalIgnoreCase));
    }

    private static void Persist(List<SavedRouteEntity> entities)
    {
        try
        {
            Preferences.Default.Set(SavedRoutesPreferenceKey, JsonSerializer.Serialize(entities));
        }
        catch
        {
            // Keep in-memory state if Preferences write fails.
        }
    }

    private static void MarkDemoSeeded()
    {
        try
        {
            Preferences.Default.Set(DemoSeededPreferenceKey, true);
        }
        catch
        {
            // Ignore Preferences write failures.
        }
    }
}

