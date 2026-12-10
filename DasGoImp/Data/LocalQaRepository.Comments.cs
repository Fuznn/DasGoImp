namespace DasGoImp.Data;

public sealed partial class LocalQaRepository
{
    public Task<IReadOnlyList<QaComment>> GetCommentsAsync(
        string postId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(postId))
            return Task.FromResult<IReadOnlyList<QaComment>>([]);

        lock (_syncLock)
        {
            var result = _comments
                .Where(comment => string.Equals(comment.PostId, postId, StringComparison.Ordinal))
                .OrderBy(comment => comment.CreatedAtUtc)
                .Select(MapToQaComment)
                .ToList();

            return Task.FromResult<IReadOnlyList<QaComment>>(result);
        }
    }

    public Task<(QaComment Comment, int CommentsCount)> AddCommentAsync(
        string postId,
        string authorUserId,
        string authorName,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(authorUserId);

        lock (_syncLock)
        {
            var entity = new QaCommentEntity
            {
                Id = Guid.NewGuid().ToString("N"),
                PostId = postId,
                AuthorUserId = userKey,
                AuthorName = string.IsNullOrWhiteSpace(authorName) ? "u/Guest" : authorName.Trim(),
                Body = body.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            _comments.Add(entity);

            var post = _posts.FirstOrDefault(item => string.Equals(item.Id, postId, StringComparison.Ordinal));
            var count = 1;
            if (post is not null)
            {
                post.CommentsCount += 1;
                count = post.CommentsCount;
            }

            return Task.FromResult((MapToQaComment(entity), count));
        }
    }

    public Task<QaComment> UpdateCommentAsync(
        string postId,
        string commentId,
        string userId,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);

        lock (_syncLock)
        {
            var entity = _comments.FirstOrDefault(c =>
                string.Equals(c.PostId, postId, StringComparison.Ordinal) &&
                string.Equals(c.Id, commentId, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("Comment not found.");

            if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You can only edit your own comments.");

            entity.Body = body.Trim();
            entity.UpdatedAtUtc = DateTime.UtcNow;

            return Task.FromResult(MapToQaComment(entity));
        }
    }

    public Task<(bool Deleted, int CommentsCount)> DeleteCommentAsync(
        string postId,
        string commentId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);

        lock (_syncLock)
        {
            var entity = _comments.FirstOrDefault(c =>
                string.Equals(c.PostId, postId, StringComparison.Ordinal) &&
                string.Equals(c.Id, commentId, StringComparison.Ordinal));
            if (entity is null)
                return Task.FromResult((false, 0));

            if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You can only delete your own comments.");

            _comments.Remove(entity);

            var post = _posts.FirstOrDefault(item => string.Equals(item.Id, postId, StringComparison.Ordinal));
            var count = 0;
            if (post is not null)
            {
                post.CommentsCount = Math.Max(0, post.CommentsCount - 1);
                count = post.CommentsCount;
            }

            return Task.FromResult((true, count));
        }
    }
}

