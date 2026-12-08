namespace DasGoImp;

/// <summary>
/// Represents a single reply comment on a community Q&amp;A post.
/// </summary>
public sealed class QaComment
{
    public QaComment(
        string id,
        string postId,
        string authorUserId,
        string author,
        string body,
        string age,
        DateTime createdAtUtc)
    {
        Id = id;
        PostId = postId;
        AuthorUserId = authorUserId;
        Author = author;
        Body = body;
        Age = age;
        CreatedAtUtc = createdAtUtc;
    }

    public string Id { get; }
    public string PostId { get; }
    public string AuthorUserId { get; }
    public string Author { get; }
    public string Body { get; }
    public string Age { get; }
    public DateTime CreatedAtUtc { get; }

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
}

