using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DasGoImp;

public sealed class QaPost : INotifyPropertyChanged
{
    private static readonly Color LikedColor = Color.FromArgb("#F6A000");
    private static readonly Color DefaultActionColor = Color.FromArgb("#909090");

    private int _likes;
    private bool _isLikedByCurrentUser;
    private int _comments;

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
        int comments)
    {
        Id = id;
        AuthorUserId = authorUserId;
        Author = author;
        Title = title;
        Body = body;
        Age = age;
        CreatedAtUtc = createdAtUtc;
        _likes = likes;
        _isLikedByCurrentUser = isLikedByCurrentUser;
        _comments = comments;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; }
    public string AuthorUserId { get; }
    public string Author { get; }
    public string Title { get; }
    public string Body { get; }
    public string Age { get; }
    public DateTime CreatedAtUtc { get; }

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
