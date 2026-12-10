namespace DasGoImp.Data.Firebase;

public sealed partial class FirebaseQaRepository
{
    public async Task<IReadOnlyList<QaComment>> GetCommentsAsync(
        string postId,
        string? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId))
            return [];

        var userKey = NormalizeUserKey(currentUserId);
        var commentsPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}/comments";
        var docs = await _firestore.ListDocumentsAsync(commentsPath, cancellationToken: cancellationToken);

        var mapped = docs
            .Select(doc => FirestoreDocumentMapper.ToQaCommentRecord(doc, postId))
            .Select(record => MapToQaComment(record.Entity, record.LikedByUserIds, record.DislikedByUserIds, userKey));

        return QaCommentTreeBuilder.BuildThreadedList(mapped);
    }

    public async Task<(QaComment Comment, int CommentsCount)> AddCommentAsync(
        string postId,
        string authorUserId,
        string authorName,
        string body,
        string? parentCommentId = null,
        string? replyToAuthor = null,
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
            ParentCommentId = string.IsNullOrWhiteSpace(parentCommentId) ? null : parentCommentId.Trim(),
            ReplyToAuthor = string.IsNullOrWhiteSpace(replyToAuthor) ? null : replyToAuthor.Trim(),
            VoteScore = 0,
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

    public async Task<QaComment> UpdateCommentAsync(
        string postId,
        string commentId,
        string userId,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);
        var commentPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}/comments/{Uri.EscapeDataString(commentId)}";

        using var doc = await _firestore.GetDocumentAsync(commentPath, cancellationToken);
        if (doc is null)
            throw new FirebaseException("Comment not found.", "NOT_FOUND");

        var (entity, likedBy, dislikedBy) = FirestoreDocumentMapper.ToQaCommentRecord(doc.RootElement, postId);
        if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
            throw new FirebaseException("You can only edit your own comments.", "PERMISSION_DENIED");

        entity.Body = body.Trim();
        entity.UpdatedAtUtc = DateTime.UtcNow;

        var patchFields = new Dictionary<string, object>
        {
            ["body"] = FirestoreDocumentMapper.StringField(entity.Body),
            ["updatedAtUtc"] = FirestoreDocumentMapper.TimestampField(entity.UpdatedAtUtc.Value)
        };

        using var _ = await _firestore.UpsertDocumentAsync(
            commentPath,
            patchFields,
            ["body", "updatedAtUtc"],
            cancellationToken);

        return MapToQaComment(entity, likedBy, dislikedBy, userKey);
    }

    public async Task<(bool Deleted, int CommentsCount)> DeleteCommentAsync(
        string postId,
        string commentId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId) || string.IsNullOrWhiteSpace(commentId))
            return (false, 0);

        var userKey = NormalizeUserKey(userId);
        var escapedPostId = Uri.EscapeDataString(postId);
        var commentPath = $"{CollectionPath}/{escapedPostId}/comments/{Uri.EscapeDataString(commentId)}";

        using var doc = await _firestore.GetDocumentAsync(commentPath, cancellationToken);
        if (doc is null)
            return (false, 0);

        var entity = FirestoreDocumentMapper.ToQaCommentEntity(doc.RootElement, postId);
        if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
            throw new FirebaseException("You can only delete your own comments.", "PERMISSION_DENIED");

        var deleted = await _firestore.DeleteDocumentAsync(commentPath, cancellationToken);
        if (!deleted)
            return (false, 0);

        var postPath = $"{CollectionPath}/{escapedPostId}";
        using var postDoc = await _firestore.GetDocumentAsync(postPath, cancellationToken);
        var existingCount = postDoc is not null
            ? FirestoreDocumentMapper.ToQaPostRecord(postDoc.RootElement).Entity.CommentsCount
            : 0;
        var newCommentsCount = Math.Max(0, existingCount - 1);

        var patchFields = new Dictionary<string, object>
        {
            ["commentsCount"] = FirestoreDocumentMapper.IntField(newCommentsCount)
        };
        using var __ = await _firestore.UpsertDocumentAsync(
            postPath,
            patchFields,
            ["commentsCount"],
            cancellationToken);

        return (true, newCommentsCount);
    }

    public async Task<(CommentVoteState UserVote, int VoteScore)> VoteCommentAsync(
        string postId,
        string commentId,
        string userId,
        CommentVoteState desiredVote,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId) || string.IsNullOrWhiteSpace(commentId))
            return (CommentVoteState.None, 0);

        var userKey = NormalizeUserKey(userId);
        var commentPath = $"{CollectionPath}/{Uri.EscapeDataString(postId)}/comments/{Uri.EscapeDataString(commentId)}";

        using var doc = await _firestore.GetDocumentAsync(commentPath, cancellationToken);
        if (doc is null)
            return (CommentVoteState.None, 0);

        var (_, likedBy, dislikedBy) = FirestoreDocumentMapper.ToQaCommentRecord(doc.RootElement, postId);
        CommentVoteState newState;

        if (desiredVote == CommentVoteState.Liked)
        {
            if (likedBy.Remove(userKey))
            {
                newState = CommentVoteState.None;
            }
            else
            {
                dislikedBy.Remove(userKey);
                likedBy.Add(userKey);
                newState = CommentVoteState.Liked;
            }
        }
        else if (desiredVote == CommentVoteState.Disliked)
        {
            if (dislikedBy.Remove(userKey))
            {
                newState = CommentVoteState.None;
            }
            else
            {
                likedBy.Remove(userKey);
                dislikedBy.Add(userKey);
                newState = CommentVoteState.Disliked;
            }
        }
        else
        {
            likedBy.Remove(userKey);
            dislikedBy.Remove(userKey);
            newState = CommentVoteState.None;
        }

        var newScore = likedBy.Count - dislikedBy.Count;
        var patchFields = new Dictionary<string, object>
        {
            ["voteScore"] = FirestoreDocumentMapper.IntField(newScore),
            ["likedByUserIds"] = FirestoreDocumentMapper.StringArrayField(likedBy),
            ["dislikedByUserIds"] = FirestoreDocumentMapper.StringArrayField(dislikedBy)
        };

        using var _ = await _firestore.UpsertDocumentAsync(
            commentPath,
            patchFields,
            ["voteScore", "likedByUserIds", "dislikedByUserIds"],
            cancellationToken);

        return (newState, newScore);
    }
}
