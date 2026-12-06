using Clay.Scene;

namespace Clay.Utility;

public static class FrameGraph
{
    public static List<(FrameDef Def, uint Depth)> SortParentsFirst(IEnumerable<FrameDef> defs)
    {
        var frames = defs.ToList();

        var byId = new Dictionary<uint, FrameDef>();
        foreach (var f in frames)
            if (!byId.TryAdd(f.Id, f))
                throw new InvalidOperationException($"Duplicate frame id {f.Id}: '{byId[f.Id].Name}' and '{f.Name}'");

        var rootCount = 0;
        foreach (var f in frames)
        {
            if (f.ParentId is not { } pId)
            {
                rootCount++;
                continue;
            }

            if (pId == f.Id)
                throw new InvalidOperationException($"Frame '{f.Name}' is parented to itself");
            if (!byId.ContainsKey(pId))
                throw new InvalidOperationException($"Frame '{f.Name}' has unknown parent id {pId}");
        }

        if (rootCount != 1)
            throw new InvalidOperationException($"Expected exactly only one root frame, found {rootCount}");

        var depths = new Dictionary<uint, uint>();
        var path = new List<FrameDef>();
        var onPath = new HashSet<uint>();

        foreach (var start in frames)
        {
            path.Clear();
            onPath.Clear();

            var current = start;
            while (!depths.ContainsKey(current.Id))
            {
                if (!onPath.Add(current.Id))
                    throw new InvalidOperationException(
                        $"Frame cycle: {string.Join(" -> ", path.Select(p => p.Name))} -> {current.Name}");

                path.Add(current);
                if (current.ParentId is not { } pId) break;
                current = byId[pId];
            }

            var i = path.Count - 1;
            uint depth;
            if (i >= 0 && path[i].ParentId is null)
            {
                depths[path[i].Id] = 0;
                depth = 0;
                i--;
            }
            else
            {
                depth = depths[current.Id];
            }

            for (; i >= 0; i--)
            {
                depths[path[i].Id] = ++depth;
            }
        }

        return frames.Select(f => (Def: f, Depth: depths[f.Id])).OrderBy(x => x.Depth).ToList();
    }
}