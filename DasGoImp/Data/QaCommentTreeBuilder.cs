namespace DasGoImp.Data;

/// <summary>
/// Orders flat comments into a chronological depth-first thread and assigns visual nesting depths.
/// </summary>
public static class QaCommentTreeBuilder
{
    public static List<QaComment> BuildThreadedList(IEnumerable<QaComment> comments)
    {
        var list = comments.ToList();
        if (list.Count == 0)
            return [];

        var byId = new Dictionary<string, QaComment>(StringComparer.Ordinal);
        foreach (var comment in list)
        {
            if (!string.IsNullOrWhiteSpace(comment.Id))
                byId[comment.Id] = comment;
        }

        var childrenByParent = new Dictionary<string, List<QaComment>>(StringComparer.Ordinal);
        var roots = new List<QaComment>();

        foreach (var comment in list.OrderBy(c => c.CreatedAtUtc))
        {
            var parentId = comment.ParentCommentId;
            if (!string.IsNullOrWhiteSpace(parentId) &&
                !string.Equals(parentId, comment.Id, StringComparison.Ordinal) &&
                byId.ContainsKey(parentId))
            {
                if (!childrenByParent.TryGetValue(parentId, out var bucket))
                {
                    bucket = [];
                    childrenByParent[parentId] = bucket;
                }
                bucket.Add(comment);
            }
            else
            {
                roots.Add(comment);
            }
        }

        var ordered = new List<QaComment>(list.Count);
        var visited = new HashSet<string>(StringComparer.Ordinal);

        void Visit(QaComment node, int depth)
        {
            if (!string.IsNullOrWhiteSpace(node.Id) && !visited.Add(node.Id))
                return;

            node.SetDepth(depth);
            ordered.Add(node);

            if (!string.IsNullOrWhiteSpace(node.Id) &&
                childrenByParent.TryGetValue(node.Id, out var children))
            {
                foreach (var child in children.OrderBy(c => c.CreatedAtUtc))
                    Visit(child, depth + 1);
            }
        }

        foreach (var root in roots)
            Visit(root, 0);

        return ordered;
    }
}

