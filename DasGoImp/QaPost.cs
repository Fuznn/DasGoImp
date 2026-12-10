using System.ComponentModel;
using System.Runtime.CompilerServices;
using DasGoImp.Services;

namespace DasGoImp;

public sealed class QaPost : INotifyPropertyChanged
{
    private static readonly Color LikedColor = Color.FromArgb("#F6A000");
    private static readonly Color DefaultActionColor = Color.FromArgb("#909090");

    private readonly string _baseAge;
    private string _title;
    private string _body;
    private int _likes;
    private bool _isLikedByCurrentUser;
    private int _comments;
    private bool _isEdited;

    public QaPost(
        string id,
        string authorUserId,
        string author,
        string title,
        string body,
        string age,
        DateTime createdAtUtc,
        int likes,
        bool isLikedByCurrentUser,
        int comments,
        bool isEdited = false)
    {
        Id = id;
        AuthorUserId = authorUserId;
        Author = author;
        _title = title;
        _body = body;
        _baseAge = age;
        CreatedAtUtc = createdAtUtc;
        _likes = likes;
        _isLikedByCurrentUser = isLikedByCurrentUser;
        _comments = comments;
        _isEdited = isEdited;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; }
    public string AuthorUserId { get; }
    public string Author { get; }
    public DateTime CreatedAtUtc { get; }

    public string Title
    {
        get => _title;
        private set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal))
                return;

            _title = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SearchText));
        }
    }

    public string Body
    {
        get => _body;
        private set
        {
            if (string.Equals(_body, value, StringComparison.Ordinal))
                return;

            _body = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasBody));
            OnPropertyChanged(nameof(SearchText));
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
    public bool HasBody => !string.IsNullOrWhiteSpace(_body);
    public bool IsOwnedByCurrentUser =>
        !string.IsNullOrWhiteSpace(AuthorUserId) &&
        string.Equals(AuthorUserId, AuthService.CurrentUser?.Id, StringComparison.Ordinal);

    public int Comments
    {
        get => _comments;
        private set
        {
            if (_comments == value)
                return;

            _comments = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CommentsText));
        }
    }

    public int Likes
    {
        get => _likes;
        private set
        {
            if (_likes == value)
                return;

            _likes = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikesText));
        }
    }

    public bool IsLikedByCurrentUser
    {
        get => _isLikedByCurrentUser;
        private set
        {
            if (_isLikedByCurrentUser == value)
                return;

            _isLikedByCurrentUser = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikesText));
            OnPropertyChanged(nameof(LikeButtonColor));
        }
    }

    public string LikesText => IsLikedByCurrentUser ? $"♥  {Likes}" : $"♡  {Likes}";
    public Color LikeButtonColor => IsLikedByCurrentUser ? LikedColor : DefaultActionColor;
    public string CommentsText => $"◯  {Comments}";
    public string SearchText => $"{Author} {Title} {Body}";

    public void UpdateContent(string title, string body, bool markEdited = true)
    {
        Title = title;
        Body = body;
        if (markEdited)
            IsEdited = true;
    }

    public void UpdateLikeState(bool isLiked, int likesCount)
    {
        IsLikedByCurrentUser = isLiked;
        Likes = likesCount;
    }

    public void UpdateCommentsCount(int commentsCount)
    {
        Comments = Math.Max(0, commentsCount);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
