using Clay.Scene;

namespace Clay.Utility;

public static class FrameGraph
{
    public static List<(FrameDef Def, uint Depth)> SortParentsFirst(IEnumerable<FrameDef> defs)
    {
        var frames = defs.ToList();

        var byName = new Dictionary<string, FrameDef>();
        foreach (var f in frames)
            if (!byName.TryAdd(f.Name, f))
                throw new InvalidOperationException($"Duplicate frame name: '{f.Name}'");

        var rootCount = 0;
        foreach (var f in frames)
        {
            if (f.ParentName is not { } pName)
            {
                rootCount++;
                continue;
            }

            if (pName == f.Name)
                throw new InvalidOperationException($"Frame '{f.Name}' is parented to itself");
            if (!byName.ContainsKey(pName))
                throw new InvalidOperationException($"Frame '{f.Name}' has unknown parent name '{pName}'");
        }

        if (rootCount != 1)
            throw new InvalidOperationException($"Expected exactly only one root frame, found {rootCount}");

        var depths = new Dictionary<string, uint>();
        var path = new List<FrameDef>();
        var onPath = new HashSet<string>();

        foreach (var start in frames)
        {
            path.Clear();
            onPath.Clear();

            var current = start;
            while (!depths.ContainsKey(current.Name))
            {
                if (!onPath.Add(current.Name))
                    throw new InvalidOperationException(
                        $"Frame cycle: {string.Join(" -> ", path.Select(p => p.Name))} -> {current.Name}");

                path.Add(current);
                if (current.ParentName is not { } pId) break;
                current = byName[pId];
            }

            var i = path.Count - 1;
            uint depth;
            if (i >= 0 && path[i].ParentName is null)
            {
                depths[path[i].Name] = 0;
                depth = 0;
                i--;
            }
            else
            {
                depth = depths[current.Name];
            }

            for (; i >= 0; i--)
            {
                depths[path[i].Name] = ++depth;
            }
        }

        return frames.Select(f => (Def: f, Depth: depths[f.Name])).OrderBy(x => x.Depth).ToList();
    }
}