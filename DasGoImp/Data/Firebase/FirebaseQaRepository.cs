namespace DasGoImp.Data.Firebase;

/// <summary>
/// Cloud Firestore implementation of <see cref="IQaRepository"/> stored under qaPosts/{postId}.
/// </summary>
public sealed class FirebaseQaRepository : IQaRepository
{
    private const string CollectionPath = "qaPosts";
    private readonly FirestoreRestClient _firestore;

    public FirebaseQaRepository(FirestoreRestClient firestore)
    {
        _firestore = firestore ?? throw new ArgumentNullException(nameof(firestore));
    }

    public async Task<IReadOnlyList<QaPost>> GetPostsAsync(
        string? currentUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(currentUserId);
        var docs = await _firestore.ListDocumentsAsync(CollectionPath, cancellationToken: cancellationToken);

        return docs
            .Select(FirestoreDocumentMapper.ToQaPostRecord)
            .OrderByDescending(record => record.Entity.CreatedAtUtc)
            .Select(record => MapToQaPost(record.Entity, record.LikedByUserIds, userKey))
            .ToList();
    }

    public async Task<QaPost> CreatePostAsync(
        string authorUserId,
        string authorName,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(authorUserId);
        var entity = new QaPostEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            AuthorUserId = userKey,
            AuthorName = string.IsNullOrWhiteSpace(authorName) ? "u/Guest" : authorName.Trim(),
            Title = title.Trim(),
            Body = body.Trim(),
            LikesCount = 0,
            CommentsCount = 0,
            CreatedAtUtc = DateTime.UtcNow
        };

        var docPath = $"{CollectionPath}/{Uri.EscapeDataString(entity.Id)}";
        var fields = FirestoreDocumentMapper.ToQaPostFields(entity, []);
        await _firestore.UpsertDocumentAsync(docPath, fields, cancellationToken: cancellationToken);

        return MapToQaPost(entity, [], userKey);
    }

    public async Task<(bool IsLiked, int LikesCount)> ToggleLikeAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId))
            return (false, 0);

        var userKey = NormalizeUserKey(userId);
        var docPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}";

        using var doc = await _firestore.GetDocumentAsync(docPath, cancellationToken);
        if (doc is null)
            return (false, 0);

        var (entity, likedBy) = FirestoreDocumentMapper.ToQaPostRecord(doc.RootElement);
        bool isLiked;
        int newLikesCount;

        if (likedBy.Remove(userKey))
        {
            isLiked = false;
            newLikesCount = Math.Max(0, entity.LikesCount - 1);
        }
        else
        {
            likedBy.Add(userKey);
            isLiked = true;
            newLikesCount = Math.Max(entity.LikesCount + 1, likedBy.Count);
        }

        var patchFields = new Dictionary<string, object>
        {
            ["likesCount"] = FirestoreDocumentMapper.IntField(newLikesCount),
            ["likedByUserIds"] = FirestoreDocumentMapper.StringArrayField(likedBy)
        };

        using var _ = await _firestore.UpsertDocumentAsync(
            docPath,
            patchFields,
            ["likesCount", "likedByUserIds"],
            cancellationToken);

        return (isLiked, newLikesCount);
    }

    public async Task<IReadOnlyList<QaComment>> GetCommentsAsync(
        string postId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId))
            return [];

        var commentsPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}/comments";
        var docs = await _firestore.ListDocumentsAsync(commentsPath, cancellationToken: cancellationToken);

        return docs
            .Select(doc => FirestoreDocumentMapper.ToQaCommentEntity(doc, postId))
            .OrderBy(entity => entity.CreatedAtUtc)
            .Select(MapToQaComment)
            .ToList();
    }

    public async Task<(QaComment Comment, int CommentsCount)> AddCommentAsync(
        string postId,
        string authorUserId,
        string authorName,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(authorUserId);
        var entity = new QaCommentEntity
        {
            Id = Guid.NewGuid().ToString("N"),
            PostId = postId,
            AuthorUserId = userKey,
            AuthorName = string.IsNullOrWhiteSpace(authorName) ? "u/Guest" : authorName.Trim(),
            Body = body.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        var escapedPostId = Uri.EscapeDataString(postId);
        var commentPath = $"{CollectionPath}/{escapedPostId}/comments/{Uri.EscapeDataString(entity.Id)}";
        var fields = FirestoreDocumentMapper.ToQaCommentFields(entity);
        using var _ = await _firestore.UpsertDocumentAsync(commentPath, fields, cancellationToken: cancellationToken);

        var postPath = $"{CollectionPath}/{escapedPostId}";
        using var postDoc = await _firestore.GetDocumentAsync(postPath, cancellationToken);
        var existingCount = postDoc is not null
            ? FirestoreDocumentMapper.ToQaPostRecord(postDoc.RootElement).Entity.CommentsCount
            : 0;
        var newCommentsCount = Math.Max(1, existingCount + 1);

        var patchFields = new Dictionary<string, object>
        {
            ["commentsCount"] = FirestoreDocumentMapper.IntField(newCommentsCount)
        };
        using var __ = await _firestore.UpsertDocumentAsync(
            postPath,
            patchFields,
            ["commentsCount"],
            cancellationToken);

        return (MapToQaComment(entity), newCommentsCount);
    }

    private static QaPost MapToQaPost(
        QaPostEntity entity,
        IReadOnlyCollection<string> likedByUserIds,
        string userKey)
    {
        var isLiked = likedByUserIds.Contains(userKey);
        var age = !string.IsNullOrWhiteSpace(entity.DisplayAgeOverride)
            ? entity.DisplayAgeOverride
            : FormatRelativeAge(entity.CreatedAtUtc);

        return new QaPost(
            entity.Id,
            entity.AuthorUserId,
            entity.AuthorName,
            entity.Title,
            entity.Body,
            age,
            entity.CreatedAtUtc,
            entity.LikesCount,
            isLiked,
            entity.CommentsCount);
    }

    private static QaComment MapToQaComment(QaCommentEntity entity)
    {
        return new QaComment(
            entity.Id,
            entity.PostId,
            entity.AuthorUserId,
            entity.AuthorName,
            entity.Body,
            FormatRelativeAge(entity.CreatedAtUtc),
            entity.CreatedAtUtc);
    }

    private static string FormatRelativeAge(DateTime createdAtUtc)
    {
        var elapsed = DateTime.UtcNow - createdAtUtc;
        if (elapsed.TotalMinutes < 1)
            return "Just now";
        if (elapsed.TotalHours < 1)
            return $"{Math.Max(1, (int)elapsed.TotalMinutes)}m";
        if (elapsed.TotalDays < 1)
            return $"{Math.Max(1, (int)elapsed.TotalHours)}h";

        return $"{Math.Max(1, (int)elapsed.TotalDays)}d";
    }

    private static string NormalizeUserKey(string? userId)
        => string.IsNullOrWhiteSpace(userId) ? "guest" : userId.Trim();
}
