using System.Collections.Generic;
using UnityEngine;

public class IntersectionManager : MonoBehaviour
{
    [SerializeField] LaneSegment[] segments; // lanes inside the intersection only
    [SerializeField] float clearance = 1f;   // paths closer than this conflict
    [SerializeField, Min(0f)] float maxWait = 8f; // then waiting cars get priority

    const int Samples = 30;

    readonly Dictionary<LaneEdge, HashSet<LaneEdge>> conflicts = new();
    readonly Dictionary<object, LaneEdge> reserved = new();
    readonly List<(object car, LaneEdge edge, float since)> queue = new(); // oldest first

    void Start()
    {
        List<LaneEdge> edges = new();
        List<Vector2[]> paths = new();

        foreach (LaneSegment segment in segments)
        {
            foreach (LaneEdge edge in segment.Lanes)
            {
                edge.Intersection = this;
                conflicts[edge] = new HashSet<LaneEdge>();
                edges.Add(edge);
                paths.Add(Sample(edge));
            }
        }

        for (int i = 0; i < edges.Count; i++)
        {
            for (int j = i + 1; j < edges.Count; j++)
            {
                if (edges[i].Direction != edges[j].Direction) continue;
                if (!Overlaps(paths[i], paths[j])) continue;

                conflicts[edges[i]].Add(edges[j]);
                conflicts[edges[j]].Add(edges[i]);
            }
        }
    }

    public bool TryReserve(object car, LaneEdge path)
    {
        if (!conflicts.TryGetValue(path, out HashSet<LaneEdge> blockers))
            return false;

        if (reserved.TryGetValue(car, out LaneEdge held))
            return held == path;

        int index = queue.FindIndex(r => r.car == car);
        if (index < 0)
        {
            index = queue.Count;
            queue.Add((car, path, Time.time));
        }
        else
        {
            queue[index] = (car, path, queue[index].since);
        }

        // Is a car crossing on a conflicting path?
        foreach (LaneEdge other in reserved.Values)
            if (blockers.Contains(other)) return false;

        // Yield to an earlier conflicting car only if it has waited too long
        for (int i = 0; i < index; i++)
            if (blockers.Contains(queue[i].edge) && Time.time - queue[i].since >= maxWait)
                return false;

        queue.RemoveAt(index);
        reserved.Add(car, path);
        return true;
    }

    public void Release(object car, LaneEdge path)
    {
        if (reserved.TryGetValue(car, out LaneEdge held) && held == path)
            reserved.Remove(car);
    }

    public void Release(object car)
    {
        reserved.Remove(car);
        queue.RemoveAll(r => r.car == car);
    }

    // Top-down points along the lane (height is ignored)
    static Vector2[] Sample(LaneEdge edge)
    {
        Vector2[] points = new Vector2[Samples + 1];

        for (int i = 0; i <= Samples; i++)
        {
            Vector3 p = edge.GetPosition(i / (float)Samples);
            points[i] = new Vector2(p.x, p.z);
        }

        return points;
    }

    bool Overlaps(Vector2[] a, Vector2[] b)
    {
        for (int i = 1; i < a.Length; i++)
            for (int j = 1; j < b.Length; j++)
                if (SegmentDistance(a[i - 1], a[i], b[j - 1], b[j]) <= clearance)
                    return true;

        return false;
    }

    static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0)
            return 0f; // segments cross

        return Mathf.Min(PointDistance(a, c, d), PointDistance(b, c, d),
                         PointDistance(c, a, b), PointDistance(d, a, b));
    }

    static float Side(Vector2 a, Vector2 b, Vector2 p) =>
        (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

    static float PointDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0
            ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)
            : 0f;

        return Vector2.Distance(p, a + ab * t);
    }
}
