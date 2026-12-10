namespace DasGoImp.Data.Firebase;

/// <summary>
/// Cloud Firestore implementation of <see cref="IQaRepository"/> stored under qaPosts/{postId}.
/// </summary>
public sealed partial class FirebaseQaRepository : IQaRepository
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

    public async Task<QaPost> UpdatePostAsync(
        string postId,
        string userId,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);
        var docPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}";

        using var doc = await _firestore.GetDocumentAsync(docPath, cancellationToken);
        if (doc is null)
            throw new FirebaseException("Post not found.", "NOT_FOUND");

        var (entity, likedBy) = FirestoreDocumentMapper.ToQaPostRecord(doc.RootElement);
        if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
            throw new FirebaseException("You can only edit your own posts.", "PERMISSION_DENIED");

        entity.Title = title.Trim();
        entity.Body = body.Trim();
        entity.UpdatedAtUtc = DateTime.UtcNow;

        var patchFields = new Dictionary<string, object>
        {
            ["title"] = FirestoreDocumentMapper.StringField(entity.Title),
            ["body"] = FirestoreDocumentMapper.StringField(entity.Body),
            ["updatedAtUtc"] = FirestoreDocumentMapper.TimestampField(entity.UpdatedAtUtc.Value)
        };

        using var _ = await _firestore.UpsertDocumentAsync(
            docPath,
            patchFields,
            ["title", "body", "updatedAtUtc"],
            cancellationToken);

        return MapToQaPost(entity, likedBy, userKey);
    }

    public async Task<bool> DeletePostAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId))
            return false;

        var userKey = NormalizeUserKey(userId);
        var escapedPostId = Uri.EscapeDataString(postId);
        var docPath = $"{CollectionPath}/{escapedPostId}";

        using var doc = await _firestore.GetDocumentAsync(docPath, cancellationToken);
        if (doc is null)
            return false;

        var (entity, _) = FirestoreDocumentMapper.ToQaPostRecord(doc.RootElement);
        if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
            throw new FirebaseException("You can only delete your own posts.", "PERMISSION_DENIED");

        var commentsPath = $"{docPath}/comments";
        var commentDocs = await _firestore.ListDocumentsAsync(commentsPath, cancellationToken: cancellationToken);
        foreach (var commentDoc in commentDocs)
        {
            var commentId = FirestoreDocumentMapper.ExtractDocumentId(commentDoc);
            if (string.IsNullOrWhiteSpace(commentId))
                continue;

            try
            {
                await _firestore.DeleteDocumentAsync(
                    $"{commentsPath}/{Uri.EscapeDataString(commentId)}",
                    cancellationToken);
            }
            catch
            {
                // Best-effort cleanup so the parent post is still deleted.
            }
        }

        return await _firestore.DeleteDocumentAsync(docPath, cancellationToken);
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
            entity.CommentsCount,
            entity.UpdatedAtUtc.HasValue);
    }

    private static QaComment MapToQaComment(
        QaCommentEntity entity,
        IReadOnlyCollection<string>? likedByUserIds = null,
        IReadOnlyCollection<string>? dislikedByUserIds = null,
        string? currentUserId = null)
    {
        var userVote = CommentVoteState.None;
        if (!string.IsNullOrWhiteSpace(currentUserId))
        {
            if (likedByUserIds is not null && likedByUserIds.Contains(currentUserId))
                userVote = CommentVoteState.Liked;
            else if (dislikedByUserIds is not null && dislikedByUserIds.Contains(currentUserId))
                userVote = CommentVoteState.Disliked;
        }

        return new QaComment(
            entity.Id,
            entity.PostId,
            entity.AuthorUserId,
            entity.AuthorName,
            entity.Body,
            FormatRelativeAge(entity.CreatedAtUtc),
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc.HasValue,
            entity.ParentCommentId,
            entity.ReplyToAuthor,
            entity.VoteScore,
            userVote);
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
