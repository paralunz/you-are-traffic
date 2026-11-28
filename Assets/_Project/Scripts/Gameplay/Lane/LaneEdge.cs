using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public enum LaneDirection { Left, Right }

public class LaneEdge
{
    public readonly int splineIndex;
    public readonly float length;
    public LaneDirection laneDirection = LaneDirection.Left;
    public bool isClosed = false;
    public LaneIntersection intersection; // null on normal roads
    public List<LaneEdge> nextEdges;

    public Vector3 StartPosition => GetPosition(0f);
    public Vector3 EndPosition => GetPosition(1f);
    public Transform ContainerTransform => container.transform;

    readonly SplineContainer container;

    public LaneEdge(
        SplineContainer container,
        int splineIndex = 0,
        LaneDirection laneDirection = LaneDirection.Left,
        bool isClosed = false)
    {
        this.container = container;
        this.splineIndex = splineIndex;
        this.laneDirection = laneDirection;
        this.isClosed = isClosed;

        length = this.container.CalculateLength(splineIndex);
        nextEdges ??= new();
    }

    public Vector3 GetPosition(float t) => container.EvaluatePosition(splineIndex, t);
    public Vector3 GetTangent(float t) => container.EvaluateTangent(splineIndex, t);

    private static List<LaneEdge> BFSBacktrace(Dictionary<LaneEdge, LaneEdge> parent, LaneEdge start, LaneEdge end)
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

            if (current.nextEdges == null) continue;

            foreach (LaneEdge adjacent in current.nextEdges)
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
