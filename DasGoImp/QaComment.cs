using System.ComponentModel;
using System.Runtime.CompilerServices;
using DasGoImp.Services;

namespace DasGoImp;

/// <summary>
/// Represents a single reply comment on a community Q&amp;A post.
/// </summary>
public sealed class QaComment : INotifyPropertyChanged
{
    private readonly string _baseAge;
    private string _body;
    private bool _isEdited;

    public QaComment(
        string id,
        string postId,
        string authorUserId,
        string author,
        string body,
        string age,
        DateTime createdAtUtc,
        bool isEdited = false)
    {
        Id = id;
        PostId = postId;
        AuthorUserId = authorUserId;
        Author = author;
        _body = body;
        _baseAge = age;
        CreatedAtUtc = createdAtUtc;
        _isEdited = isEdited;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get; }
    public string PostId { get; }
    public string AuthorUserId { get; }
    public string Author { get; }
    public DateTime CreatedAtUtc { get; }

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
