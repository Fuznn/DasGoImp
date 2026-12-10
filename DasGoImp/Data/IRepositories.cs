namespace DasGoImp.Data;

/// <summary>
/// Repository contract for per-account saved routes (swappable with SQLite/REST DB).
/// </summary>
public interface ISavedRouteRepository
{
    Task<IReadOnlyList<SavedRouteEntity>> GetByUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        string userId,
        string startName,
        string destinationName,
        CancellationToken cancellationToken = default);

    Task<SavedRouteEntity?> AddAsync(
        string userId,
        RouteSelection route,
        CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(
        string userId,
        string savedRouteId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Repository contract for community Q&amp;A posts, likes, and comments (swappable with SQLite/REST DB).
/// </summary>
public interface IQaRepository
{
    Task<IReadOnlyList<QaPost>> GetPostsAsync(
        string? currentUserId,
        CancellationToken cancellationToken = default);

    Task<QaPost> CreatePostAsync(
        string authorUserId,
        string authorName,
        string title,
        string body,
        CancellationToken cancellationToken = default);

    Task<(bool IsLiked, int LikesCount)> ToggleLikeAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QaComment>> GetCommentsAsync(
        string postId,
        string? currentUserId = null,
        CancellationToken cancellationToken = default);

    Task<(QaComment Comment, int CommentsCount)> AddCommentAsync(
        string postId,
        string authorUserId,
        string authorName,
        string body,
        string? parentCommentId = null,
        string? replyToAuthor = null,
        CancellationToken cancellationToken = default);

    Task<QaPost> UpdatePostAsync(
        string postId,
        string userId,
        string title,
        string body,
        CancellationToken cancellationToken = default);

    Task<bool> DeletePostAsync(
        string postId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<QaComment> UpdateCommentAsync(
        string postId,
        string commentId,
        string userId,
        string body,
        CancellationToken cancellationToken = default);

    Task<(bool Deleted, int CommentsCount)> DeleteCommentAsync(
        string postId,
        string commentId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<(CommentVoteState UserVote, int VoteScore)> VoteCommentAsync(
        string postId,
        string commentId,
        string userId,
        CommentVoteState desiredVote,
        CancellationToken cancellationToken = default);
}
