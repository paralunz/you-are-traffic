using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public enum LaneDirection { Left, Right }

public class LaneEdge
{
    public bool IsClosed;
    public LaneDirection Direction;
    public List<LaneEdge> NextEdges;

    public readonly int SplineIndex;
    public readonly float Length;
    public IntersectionManager Intersection;

    readonly SplineContainer container;

    public LaneEdge(
        SplineContainer container,
        int splineIndex,
        LaneDirection direction = LaneDirection.Left,
        bool isClosed = false)
    {
        // Identity
        this.container = container;
        SplineIndex = splineIndex;

        // Configuration
        Direction = direction;
        IsClosed = isClosed;

        // Runtime state
        NextEdges = new();

        // Derived data
        Length = container.CalculateLength(splineIndex);
    }

    public Vector3 GetPosition(float t) => container.EvaluatePosition(SplineIndex, t);
    public Vector3 GetTangent(float t) => container.EvaluateTangent(SplineIndex, t);

    static List<LaneEdge> BFSBacktrace(Dictionary<LaneEdge, LaneEdge> parent, LaneEdge start, LaneEdge end)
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
