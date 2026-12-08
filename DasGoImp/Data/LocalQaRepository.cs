namespace DasGoImp.Data;

/// <summary>
/// Session-scoped local implementation of <see cref="IQaRepository"/> ready to swap for a database backend.
/// </summary>
public sealed class LocalQaRepository : IQaRepository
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

    private static string BuildLikeKey(string postId, string userId)
        => $"{postId}::{userId}";
}
