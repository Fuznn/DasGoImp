namespace DasGoImp.Data;

/// <summary>
/// Session-scoped local implementation of <see cref="IQaRepository"/> ready to swap for a database backend.
/// </summary>
public sealed partial class LocalQaRepository : IQaRepository
{
    private readonly object _syncLock = new();
    private readonly List<QaPostEntity> _posts =
    [
        new()
        {
            Id = "seed-post-1",
            AuthorUserId = "seed-user-1",
            AuthorName = "u/Shawn Alberto",
            Title = "San papuntang salitran?",
            Body = "anyone ano sasakyan papuntang salitran? Baguhan kase ako di ko alam.",
            LikesCount = 17,
            CommentsCount = 0,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-15),
            DisplayAgeOverride = "15 mins"
        },
        new()
        {
            Id = "seed-post-2",
            AuthorUserId = "seed-user-2",
            AuthorName = "u/Aaron Salangsang",
            Title = "Ano sasakyan papuntang Vistamall?",
            Body = "Galing ako STI anong jeep sasakyan papuntang vista?",
            LikesCount = 52,
            CommentsCount = 7,
            CreatedAtUtc = DateTime.UtcNow.AddHours(-5),
            DisplayAgeOverride = "5 hrs"
        }
    ];

    private readonly List<QaCommentEntity> _comments = [];
    private readonly HashSet<string> _sessionLikes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CommentVoteState> _commentVotes = new(StringComparer.Ordinal);

    public Task<IReadOnlyList<QaPost>> GetPostsAsync(
        string? currentUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(currentUserId);

        lock (_syncLock)
        {
            var result = _posts
                .OrderByDescending(entity => entity.CreatedAtUtc)
                .Select(entity => MapToQaPost(entity, userKey))
                .ToList();

            return Task.FromResult<IReadOnlyList<QaPost>>(result);
        }
    }

    public Task<QaPost> CreatePostAsync(
        string authorUserId,
        string authorName,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(authorUserId);

        lock (_syncLock)
        {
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

            _posts.Insert(0, entity);
            return Task.FromResult(MapToQaPost(entity, userKey));
        }
    }

    public Task<QaPost> UpdatePostAsync(
        string postId,
        string userId,
        string title,
        string body,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);

        lock (_syncLock)
        {
            var entity = _posts.FirstOrDefault(post => string.Equals(post.Id, postId, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("Post not found.");

            if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You can only edit your own posts.");

            entity.Title = title.Trim();
            entity.Body = body.Trim();
            entity.UpdatedAtUtc = DateTime.UtcNow;

            return Task.FromResult(MapToQaPost(entity, userKey));
        }
    }

    public Task<bool> DeletePostAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);

        lock (_syncLock)
        {
            var entity = _posts.FirstOrDefault(post => string.Equals(post.Id, postId, StringComparison.Ordinal));
            if (entity is null)
                return Task.FromResult(false);

            if (!string.Equals(entity.AuthorUserId, userKey, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You can only delete your own posts.");

            _posts.Remove(entity);
            _comments.RemoveAll(comment => string.Equals(comment.PostId, postId, StringComparison.Ordinal));
            return Task.FromResult(true);
        }
    }

    public Task<(bool IsLiked, int LikesCount)> ToggleLikeAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var userKey = NormalizeUserKey(userId);
        var likeKey = BuildLikeKey(postId, userKey);

        lock (_syncLock)
        {
            var entity = _posts.FirstOrDefault(post => string.Equals(post.Id, postId, StringComparison.Ordinal));
            if (entity is null)
                return Task.FromResult((false, 0));

            bool isLiked;
            if (_sessionLikes.Remove(likeKey))
            {
                entity.LikesCount = Math.Max(0, entity.LikesCount - 1);
                isLiked = false;
            }
            else
            {
                _sessionLikes.Add(likeKey);
                entity.LikesCount += 1;
                isLiked = true;
            }

            return Task.FromResult((isLiked, entity.LikesCount));
        }
    }

    private QaPost MapToQaPost(QaPostEntity entity, string userKey)
    {
        var isLiked = _sessionLikes.Contains(BuildLikeKey(entity.Id, userKey));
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

    private QaComment MapToQaComment(QaCommentEntity entity, string? userKey = null)
    {
        var userVote = !string.IsNullOrWhiteSpace(userKey) &&
                       _commentVotes.TryGetValue(BuildCommentVoteKey(entity.PostId, entity.Id, userKey), out var savedVote)
            ? savedVote
            : CommentVoteState.None;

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

    private static string BuildLikeKey(string postId, string userId)
        => $"{postId}::{userId}";

    private static string BuildCommentVoteKey(string postId, string commentId, string userId)
        => $"{postId}::{commentId}::{userId}";
}
