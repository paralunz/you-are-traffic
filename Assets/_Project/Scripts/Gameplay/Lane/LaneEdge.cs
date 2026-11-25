using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class LaneEdge
{
    public SplineContainer Container { get; }
    public int SplineIndex { get; }
    public float Length { get; }
    public bool IsClosed = true;

    public List<LaneEdge> NextEdges { get; } = new();

    public Vector3 StartPosition => GetPosition(0f);
    public Vector3 EndPosition => GetPosition(1f);

    public LaneEdge(SplineContainer container, int splineIndex, bool isClosed)
    {
        Container = container;
        SplineIndex = splineIndex;
        Length = container.CalculateLength(splineIndex);
        IsClosed = isClosed;
    }

    public Vector3 GetPosition(float t) => Container.EvaluatePosition(SplineIndex, t);
    public Vector3 GetTangent(float t) => Container.EvaluateTangent(SplineIndex, t);

    private static List<LaneEdge> BFSBacktrace(
        Dictionary<LaneEdge, LaneEdge> parent,
        LaneEdge start,
        LaneEdge end)
    {
        List<LaneEdge> path = new() { end };

        while (path[^1] != start)
        {
            LaneEdge prev = parent[path[^1]];
            if (prev == null) break;

            path.Add(prev);
        }

        path.Reverse();
        return path;
    }

    public static List<LaneEdge> BFS(LaneEdge root, LaneEdge target)
    {
        Dictionary<LaneEdge, LaneEdge> parent = new();
        Queue<LaneEdge> queue = new();
        HashSet<LaneEdge> visited = new() { root };
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            LaneEdge current = queue.Dequeue();
            if (current == target)
                return BFSBacktrace(parent, root, target);

            if (current.NextEdges == null) continue;

            foreach (LaneEdge adjacent in current.NextEdges)
            {
                if (visited.Add(adjacent))
                {
                    parent[adjacent] = current;
                    queue.Enqueue(adjacent);
                }
            }
        }

        return null;
    }
}
