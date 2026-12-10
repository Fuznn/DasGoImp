using System.ComponentModel;
using System.Runtime.CompilerServices;
using DasGoImp.Services;

namespace DasGoImp;

public enum CommentVoteState
{
    None = 0,
    Liked = 1,
    Disliked = -1
}

/// <summary>
/// Represents a single comment or nested reply on a community Q&amp;A post.
/// </summary>
public sealed class QaComment : INotifyPropertyChanged
{
    private static readonly Color RootCardBackground = Colors.White;
    private static readonly Color ReplyCardBackground = Color.FromArgb("#FFFCF7");
    private static readonly Color LikedColor = Color.FromArgb("#F6A000");
    private static readonly Color DislikedColor = Color.FromArgb("#D9534F");
    private static readonly Color DefaultActionColor = Color.FromArgb("#909090");
    private static readonly Color DefaultScoreColor = Color.FromArgb("#555555");

    private readonly string _baseAge;
    private string _body;
    private bool _isEdited;
    private int _depth;
    private int _voteScore;
    private CommentVoteState _currentUserVote;

    public QaComment(
        string id,
        string postId,
        string authorUserId,
        string author,
        string body,
        string age,
        DateTime createdAtUtc,
        bool isEdited = false,
        string? parentCommentId = null,
        string? replyToAuthor = null,
        int voteScore = 0,
        CommentVoteState currentUserVote = CommentVoteState.None)
    {
        Id = id;
        PostId = postId;
        AuthorUserId = authorUserId;
        Author = author;
        _body = body;
        _baseAge = age;
        CreatedAtUtc = createdAtUtc;
        _isEdited = isEdited;
        ParentCommentId = string.IsNullOrWhiteSpace(parentCommentId) ? null : parentCommentId;
        ReplyToAuthor = string.IsNullOrWhiteSpace(replyToAuthor) ? null : replyToAuthor;
        _voteScore = voteScore;
        _currentUserVote = currentUserVote;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; }
    public string PostId { get; }
    public string AuthorUserId { get; }
    public string Author { get; }
    public DateTime CreatedAtUtc { get; }
    public string? ParentCommentId { get; }
    public string? ReplyToAuthor { get; }

    public int VoteScore
    {
        get => _voteScore;
        private set
        {
            if (_voteScore == value)
                return;

            _voteScore = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(VoteScoreText));
            OnPropertyChanged(nameof(ScoreTextColor));
        }
    }

    public CommentVoteState CurrentUserVote
    {
        get => _currentUserVote;
        private set
        {
            if (_currentUserVote == value)
                return;

            _currentUserVote = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikeButtonColor));
            OnPropertyChanged(nameof(DislikeButtonColor));
            OnPropertyChanged(nameof(ScoreTextColor));
        }
    }

    public string VoteScoreText => VoteScore.ToString();
    public Color LikeButtonColor => CurrentUserVote == CommentVoteState.Liked ? LikedColor : DefaultActionColor;
    public Color DislikeButtonColor => CurrentUserVote == CommentVoteState.Disliked ? DislikedColor : DefaultActionColor;
    public Color ScoreTextColor => CurrentUserVote switch
    {
        CommentVoteState.Liked => LikedColor,
        CommentVoteState.Disliked => DislikedColor,
        _ => DefaultScoreColor
    };

    public int Depth
    {
        get => _depth;
        private set
        {
            if (_depth == value)
                return;

            _depth = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowThreadLine));
            OnPropertyChanged(nameof(CardMargin));
            OnPropertyChanged(nameof(CardBackgroundColor));
        }
    }

    public bool ShowThreadLine => Depth > 0;
    public bool HasReplyTarget => !string.IsNullOrWhiteSpace(ReplyToAuthor);
    public string ReplyTargetText => HasReplyTarget ? $"↳ Replying to {ReplyToAuthor}" : string.Empty;

    public Thickness CardMargin => Depth switch
    {
        <= 0 => new Thickness(16, 5, 16, 5),
        1 => new Thickness(38, 4, 16, 4),
        2 => new Thickness(56, 4, 16, 4),
        _ => new Thickness(70, 4, 16, 4)
    };

    public Color CardBackgroundColor => Depth > 0 ? ReplyCardBackground : RootCardBackground;

    public string Body
    {
        get => _body;
        private set
        {
            if (string.Equals(_body, value, StringComparison.Ordinal))
                return;

            _body = value;
            OnPropertyChanged();
        }
    }

    public bool IsEdited
    {
        get => _isEdited;
        private set
        {
            if (_isEdited == value)
                return;

            _isEdited = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Age));
        }
    }

    public string Age => _isEdited ? $"{_baseAge} (edited)" : _baseAge;
    public bool IsOwnedByCurrentUser =>
        !string.IsNullOrWhiteSpace(AuthorUserId) &&
        string.Equals(AuthorUserId, AuthService.CurrentUser?.Id, StringComparison.Ordinal);

    public string AuthorInitial
    {
        get
        {
            var name = Author.Trim();
            if (name.StartsWith("u/", StringComparison.OrdinalIgnoreCase))
            {
                name = name[2..].Trim();
            }

            return string.IsNullOrEmpty(name)
                ? "U"
                : char.ToUpperInvariant(name[0]).ToString();
        }
    }

    public void SetDepth(int depth)
    {
        Depth = Math.Max(0, depth);
    }

    public void UpdateVoteState(CommentVoteState voteState, int voteScore)
    {
        CurrentUserVote = voteState;
        VoteScore = voteScore;
    }

    public void UpdateBody(string body, bool markEdited = true)
    {
        Body = body;
        if (markEdited)
            IsEdited = true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
