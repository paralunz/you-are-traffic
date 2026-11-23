using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class LaneSegment : MonoBehaviour
{
    public List<LaneEdge> Edges { get; } = new();

    void Awake()
    {
        SplineContainer container = GetComponent<SplineContainer>();
        for (int i = 0; i < container.Splines.Count; i++)
        {
            LaneEdge edge = new(container, i);
            Edges.Add(edge);
        }
    }
}
