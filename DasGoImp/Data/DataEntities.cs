using DasGoImp.Routing;

namespace DasGoImp.Data;

/// <summary>
/// Flat database-ready record for a user's saved route.
/// </summary>
public sealed class SavedRouteEntity
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string StartName { get; set; } = string.Empty;
    public string StartAddress { get; set; } = string.Empty;
    public double StartLatitude { get; set; }
    public double StartLongitude { get; set; }
    public string DestinationName { get; set; } = string.Empty;
    public string DestinationAddress { get; set; } = string.Empty;
    public double DestinationLatitude { get; set; }
    public double DestinationLongitude { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public RouteSelection ToRouteSelection()
    {
        return new RouteSelection(
            DasmarinasLandmarksData.Correct(new PlaceItem(StartName, StartAddress, StartLatitude, StartLongitude, isSaved: true)),
            DasmarinasLandmarksData.Correct(new PlaceItem(DestinationName, DestinationAddress, DestinationLatitude, DestinationLongitude, isSaved: true)),
            Id);
    }

    public static SavedRouteEntity FromRouteSelection(string userId, RouteSelection route)
    {
        return new SavedRouteEntity
        {
            Id = string.IsNullOrWhiteSpace(route.SavedRouteId)
                ? Guid.NewGuid().ToString("N")
                : route.SavedRouteId,
            UserId = userId,
            StartName = route.StartingPoint.Name,
            StartAddress = route.StartingPoint.Address,
            StartLatitude = route.StartingPoint.Latitude,
            StartLongitude = route.StartingPoint.Longitude,
            DestinationName = route.Destination.Name,
            DestinationAddress = route.Destination.Address,
            DestinationLatitude = route.Destination.Latitude,
            DestinationLongitude = route.Destination.Longitude,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}

/// <summary>
/// Flat database-ready record for a community Q&amp;A post.
/// </summary>
public sealed class QaPostEntity
{
    public string Id { get; set; } = string.Empty;
    public string AuthorUserId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int LikesCount { get; set; }
    public int CommentsCount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public string? DisplayAgeOverride { get; set; }
}

/// <summary>
/// Join-table record tracking which user liked which Q&amp;A post.
/// </summary>
public sealed class QaPostLikeEntity
{
    public string PostId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Flat database-ready record for a comment on a community Q&amp;A post.
/// </summary>
public sealed class QaCommentEntity
{
    public string Id { get; set; } = string.Empty;
    public string PostId { get; set; } = string.Empty;
    public string AuthorUserId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? ParentCommentId { get; set; }
    public string? ReplyToAuthor { get; set; }
    public int VoteScore { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
