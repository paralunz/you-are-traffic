using UnityEngine;
using System.Collections.Generic;

public class LaneNetwork : MonoBehaviour
{
    public List<LaneEdge> AllEdges { get; } = new();

    [SerializeField] float snapThreshold = 0.1f;

    void Start()
    {
        foreach (LaneSegment segment in FindObjectsByType<LaneSegment>())
        {
            AllEdges.AddRange(segment.Edges);
        }

        foreach (LaneEdge edgeA in AllEdges)
        {
            foreach (LaneEdge edgeB in AllEdges)
            {
                if (edgeA == edgeB) continue;

                if (Vector3.Distance(edgeA.EndPosition, edgeB.StartPosition) <= snapThreshold)
                {
                    edgeA.NextEdges.Add(edgeB);
                }
            }
        }
    }
}
