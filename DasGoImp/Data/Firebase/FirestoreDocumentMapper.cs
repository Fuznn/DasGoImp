using System.Globalization;
using System.Text.Json;
using DasGoImp.Services;

namespace DasGoImp.Data.Firebase;

/// <summary>
/// Maps app entities to and from Cloud Firestore REST API JSON field payloads.
/// </summary>
public static class FirestoreDocumentMapper
{
    public static object StringField(string? value)
        => new { stringValue = value ?? string.Empty };

    public static object DoubleField(double value)
        => new { doubleValue = value };

    public static object IntField(long value)
        => new { integerValue = value.ToString(CultureInfo.InvariantCulture) };

    public static object TimestampField(DateTime utc)
    {
        var normalized = utc.Kind == DateTimeKind.Utc ? utc : utc.ToUniversalTime();
        return new { timestampValue = normalized.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) };
    }

    public static object StringArrayField(IEnumerable<string> values)
        => new { arrayValue = new { values = values.Select(StringField).ToArray() } };

    public static Dictionary<string, object> ToUserProfileFields(UserAccount user)
    {
        return new Dictionary<string, object>
        {
            ["userId"] = StringField(user.Id),
            ["fullName"] = StringField(user.FullName),
            ["email"] = StringField(user.Email),
            ["createdAtUtc"] = TimestampField(user.CreatedAtUtc == default ? DateTime.UtcNow : user.CreatedAtUtc)
        };
    }

    public static Dictionary<string, object> ToSavedRouteFields(SavedRouteEntity entity)
    {
        return new Dictionary<string, object>
        {
            ["userId"] = StringField(entity.UserId),
            ["startName"] = StringField(entity.StartName),
            ["startAddress"] = StringField(entity.StartAddress),
            ["startLatitude"] = DoubleField(entity.StartLatitude),
            ["startLongitude"] = DoubleField(entity.StartLongitude),
            ["destinationName"] = StringField(entity.DestinationName),
            ["destinationAddress"] = StringField(entity.DestinationAddress),
            ["destinationLatitude"] = DoubleField(entity.DestinationLatitude),
            ["destinationLongitude"] = DoubleField(entity.DestinationLongitude),
            ["createdAtUtc"] = TimestampField(entity.CreatedAtUtc == default ? DateTime.UtcNow : entity.CreatedAtUtc)
        };
    }

    public static SavedRouteEntity ToSavedRouteEntity(JsonElement doc)
    {
        var fields = GetFieldsElement(doc);
        return new SavedRouteEntity
        {
            Id = ExtractDocumentId(doc),
            UserId = GetString(fields, "userId"),
            StartName = GetString(fields, "startName"),
            StartAddress = GetString(fields, "startAddress"),
            StartLatitude = GetDouble(fields, "startLatitude"),
            StartLongitude = GetDouble(fields, "startLongitude"),
            DestinationName = GetString(fields, "destinationName"),
            DestinationAddress = GetString(fields, "destinationAddress"),
            DestinationLatitude = GetDouble(fields, "destinationLatitude"),
            DestinationLongitude = GetDouble(fields, "destinationLongitude"),
            CreatedAtUtc = GetTimestamp(fields, "createdAtUtc")
        };
    }

    public static Dictionary<string, object> ToQaPostFields(
        QaPostEntity entity,
        IReadOnlyCollection<string> likedByUserIds)
    {
        return new Dictionary<string, object>
        {
            ["authorUserId"] = StringField(entity.AuthorUserId),
            ["authorName"] = StringField(entity.AuthorName),
            ["title"] = StringField(entity.Title),
            ["body"] = StringField(entity.Body),
            ["likesCount"] = IntField(entity.LikesCount),
            ["commentsCount"] = IntField(entity.CommentsCount),
            ["createdAtUtc"] = TimestampField(entity.CreatedAtUtc == default ? DateTime.UtcNow : entity.CreatedAtUtc),
            ["likedByUserIds"] = StringArrayField(likedByUserIds)
        };
    }

    public static (QaPostEntity Entity, HashSet<string> LikedByUserIds) ToQaPostRecord(JsonElement doc)
    {
        var fields = GetFieldsElement(doc);
        var entity = new QaPostEntity
        {
            Id = ExtractDocumentId(doc),
            AuthorUserId = GetString(fields, "authorUserId"),
            AuthorName = GetString(fields, "authorName"),
            Title = GetString(fields, "title"),
            Body = GetString(fields, "body"),
            LikesCount = GetInt(fields, "likesCount"),
            CommentsCount = GetInt(fields, "commentsCount"),
            CreatedAtUtc = GetTimestamp(fields, "createdAtUtc"),
            UpdatedAtUtc = GetOptionalTimestamp(fields, "updatedAtUtc")
        };

        var likedBy = GetStringSet(fields, "likedByUserIds");
        return (entity, likedBy);
    }

    public static Dictionary<string, object> ToQaCommentFields(QaCommentEntity entity)
    {
        var fields = new Dictionary<string, object>
        {
            ["postId"] = StringField(entity.PostId),
            ["authorUserId"] = StringField(entity.AuthorUserId),
            ["authorName"] = StringField(entity.AuthorName),
            ["body"] = StringField(entity.Body),
            ["voteScore"] = IntField(entity.VoteScore),
            ["likedByUserIds"] = StringArrayField([]),
            ["dislikedByUserIds"] = StringArrayField([]),
            ["createdAtUtc"] = TimestampField(entity.CreatedAtUtc == default ? DateTime.UtcNow : entity.CreatedAtUtc)
        };

        if (!string.IsNullOrWhiteSpace(entity.ParentCommentId))
            fields["parentCommentId"] = StringField(entity.ParentCommentId);

        if (!string.IsNullOrWhiteSpace(entity.ReplyToAuthor))
            fields["replyToAuthor"] = StringField(entity.ReplyToAuthor);

        return fields;
    }

    public static (QaCommentEntity Entity, HashSet<string> LikedByUserIds, HashSet<string> DislikedByUserIds) ToQaCommentRecord(
        JsonElement doc,
        string fallbackPostId)
    {
        var fields = GetFieldsElement(doc);
        var postId = GetString(fields, "postId");
        var parentCommentId = GetString(fields, "parentCommentId");
        var replyToAuthor = GetString(fields, "replyToAuthor");
        var entity = new QaCommentEntity
        {
            Id = ExtractDocumentId(doc),
            PostId = string.IsNullOrWhiteSpace(postId) ? fallbackPostId : postId,
            AuthorUserId = GetString(fields, "authorUserId"),
            AuthorName = GetString(fields, "authorName"),
            Body = GetString(fields, "body"),
            ParentCommentId = string.IsNullOrWhiteSpace(parentCommentId) ? null : parentCommentId,
            ReplyToAuthor = string.IsNullOrWhiteSpace(replyToAuthor) ? null : replyToAuthor,
            VoteScore = GetInt(fields, "voteScore"),
            CreatedAtUtc = GetTimestamp(fields, "createdAtUtc"),
            UpdatedAtUtc = GetOptionalTimestamp(fields, "updatedAtUtc")
        };

        return (entity, GetStringSet(fields, "likedByUserIds"), GetStringSet(fields, "dislikedByUserIds"));
    }

    public static QaCommentEntity ToQaCommentEntity(JsonElement doc, string fallbackPostId)
        => ToQaCommentRecord(doc, fallbackPostId).Entity;

    public static JsonElement GetFieldsElement(JsonElement doc)
        => doc.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Object
            ? fields
            : default;

    public static string ExtractDocumentId(JsonElement doc)
    {
        if (!doc.TryGetProperty("name", out var nameProp) || nameProp.ValueKind != JsonValueKind.String)
            return string.Empty;

        var fullName = nameProp.GetString() ?? string.Empty;
        var lastSlash = fullName.LastIndexOf('/');
        return lastSlash >= 0 && lastSlash < fullName.Length - 1
            ? fullName[(lastSlash + 1)..]
            : fullName;
    }

    public static string GetString(JsonElement fields, string name)
    {
        if (fields.ValueKind != JsonValueKind.Object ||
            !fields.TryGetProperty(name, out var fieldObj) ||
            !fieldObj.TryGetProperty("stringValue", out var val))
        {
            return string.Empty;
        }

        return val.ValueKind == JsonValueKind.String ? val.GetString() ?? string.Empty : string.Empty;
    }

    public static double GetDouble(JsonElement fields, string name)
    {
        if (fields.ValueKind != JsonValueKind.Object || !fields.TryGetProperty(name, out var fieldObj))
            return 0;

        if (fieldObj.TryGetProperty("doubleValue", out var dblProp))
        {
            if (dblProp.ValueKind == JsonValueKind.Number && dblProp.TryGetDouble(out var d))
                return d;
            if (dblProp.ValueKind == JsonValueKind.String &&
                double.TryParse(dblProp.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedD))
            {
                return parsedD;
            }
        }

        if (fieldObj.TryGetProperty("integerValue", out var intProp))
        {
            if (intProp.ValueKind == JsonValueKind.Number && intProp.TryGetInt64(out var i))
                return i;
            if (intProp.ValueKind == JsonValueKind.String &&
                long.TryParse(intProp.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedI))
            {
                return parsedI;
            }
        }

        return 0;
    }

    public static int GetInt(JsonElement fields, string name)
    {
        if (fields.ValueKind != JsonValueKind.Object ||
            !fields.TryGetProperty(name, out var fieldObj) ||
            !fieldObj.TryGetProperty("integerValue", out var intProp))
        {
            return 0;
        }

        if (intProp.ValueKind == JsonValueKind.Number && intProp.TryGetInt32(out var numeric))
            return numeric;

        if (intProp.ValueKind == JsonValueKind.String &&
            int.TryParse(intProp.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    public static DateTime GetTimestamp(JsonElement fields, string name)
        => GetOptionalTimestamp(fields, name) ?? DateTime.UtcNow;

    public static DateTime? GetOptionalTimestamp(JsonElement fields, string name)
    {
        if (fields.ValueKind != JsonValueKind.Object ||
            !fields.TryGetProperty(name, out var fieldObj) ||
            !fieldObj.TryGetProperty("timestampValue", out var tsProp) ||
            tsProp.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return DateTime.TryParse(
            tsProp.GetString(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : null;
    }

    public static HashSet<string> GetStringSet(JsonElement fields, string name)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (fields.ValueKind != JsonValueKind.Object ||
            !fields.TryGetProperty(name, out var fieldObj) ||
            !fieldObj.TryGetProperty("arrayValue", out var arrayObj) ||
            !arrayObj.TryGetProperty("values", out var valuesProp) ||
            valuesProp.ValueKind != JsonValueKind.Array)
        {
            return set;
        }

        foreach (var item in valuesProp.EnumerateArray())
        {
            if (item.TryGetProperty("stringValue", out var strProp) && strProp.ValueKind == JsonValueKind.String)
            {
                var value = strProp.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    set.Add(value);
            }
        }

        return set;
    }
}

