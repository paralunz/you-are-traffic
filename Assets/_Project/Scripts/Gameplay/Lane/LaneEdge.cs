using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class LaneEdge
{
    public SplineContainer Container { get; }
    public int SplineIndex { get; }
    public float Length { get; }

    public List<LaneEdge> NextEdges { get; } = new();

    public Vector3 StartPosition => GetPosition(0f);
    public Vector3 EndPosition => GetPosition(1f);

    public LaneEdge(SplineContainer container, int splineIndex)
    {
        Container = container;
        SplineIndex = splineIndex;
        Length = container.CalculateLength(splineIndex);
    }

    public Vector3 GetPosition(float t) => Container.EvaluatePosition(SplineIndex, t);
    public Vector3 GetTangent(float t) => Container.EvaluateTangent(SplineIndex, t);
}
