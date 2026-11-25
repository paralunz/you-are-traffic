using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class LaneSegment : MonoBehaviour
{
    [Serializable]
    public struct LanePair
    {
        public int splineIndex; // Key
        public bool isClosed;   // Value
    }

    public List<LaneEdge> Edges { get; } = new();
    public List<LanePair> ClosedLanes = new();

    void Awake()
    {
        // Convert Inspector list into a Dictionary for O(1) lookup cuz Unity is dum can't serialize Dicts
        Dictionary<int, bool> closedLookup = new();
        foreach (LanePair pair in ClosedLanes)
        {
            closedLookup[pair.splineIndex] = pair.isClosed;
        }

        SplineContainer container = GetComponent<SplineContainer>();
        for (int i = 0; i < container.Splines.Count; i++)
        {
            bool isClosed = closedLookup.TryGetValue(i, out bool closed) && closed;

            Edges.Add(new LaneEdge(container, i, isClosed));
        }
    }

    // NOTE: FOR TESTING ONLY! DELETE LATER!
    void OnValidate()
    {
        if (!Application.isPlaying || Edges.Count == 0) return;

        for (int i = 0; i < Edges.Count; i++)
            Edges[i].IsClosed = false;

        foreach (LanePair pair in ClosedLanes)
        {
            if (pair.splineIndex >= 0 && pair.splineIndex < Edges.Count)
                Edges[pair.splineIndex].IsClosed = pair.isClosed;
        }
    }


#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!UnityEditor.Selection.Contains(gameObject)) return;

        SplineContainer container = GetComponent<SplineContainer>();
        for (int i = 0; i < container.Splines.Count; i++)
        {
            if (container.Splines[i].Count == 0) continue;

            bool isClosed = ClosedLanes.Exists(p => p.splineIndex == i && p.isClosed);
            string label = isClosed ? $"Spline {i} (Closed)" : $"Spline {i}";

            Vector3 midPoint = transform.TransformPoint(container.Splines[i].EvaluatePosition(0.5f));
            UnityEditor.Handles.Label(midPoint, label);
        }
    }
#endif
}
