using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class LaneSegment : MonoBehaviour
{
    [Serializable]
    class LaneReference
    {
        public int splineIndex = 0;
        public bool isClosed = false;
    }

    [NonSerialized] public List<LaneEdge> lanes;
    [SerializeField] List<LaneReference> closedLanes = new();
    [SerializeField] LaneDirection laneDirection = LaneDirection.Left;

    void Awake()
    {
        SplineContainer container = GetComponent<SplineContainer>();
        LaneIntersection intersection = GetComponentInParent<LaneIntersection>();
        int splineCount = container.Splines.Count;

        lanes = new(splineCount);

        for (int i = 0; i < splineCount; i++)
        {
            bool isClosed = IsSplineClosed(i);
            LaneEdge edge = new(container, i, laneDirection, isClosed);
            edge.intersection = intersection;
            lanes.Add(edge);
        }
    }

    bool IsSplineClosed(int splineIndex)
    {
        if (closedLanes == null) return false;

        LaneReference match = closedLanes.FindLast(cl => cl != null && cl.splineIndex == splineIndex);
        return match != null && match.isClosed;
    }

    public void SetLanesClosed(bool isClosed)
    {
        foreach (LaneEdge lane in lanes)
            lane.isClosed = isClosed;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying || lanes == null || lanes.Count == 0) return;

        for (int i = 0; i < lanes.Count; i++)
            lanes[i].isClosed = false;

        if (closedLanes == null) return;

        foreach (LaneReference lref in closedLanes)
        {
            if (lref != null && lref.splineIndex >= 0 && lref.splineIndex < lanes.Count)
                lanes[lref.splineIndex].isClosed = lref.isClosed;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!UnityEditor.Selection.Contains(gameObject)) return;

        SplineContainer container = GetComponent<SplineContainer>();
        if (container == null || container.Splines == null) return;

        for (int i = 0; i < container.Splines.Count; i++)
        {
            if (container.Splines[i].Count == 0) continue;

            bool isClosed = (lanes != null && i < lanes.Count) ? lanes[i].isClosed : IsSplineClosed(i);

            string label = isClosed ? $"Spline {i} (Closed)" : $"Spline {i}";

            Vector3 midPoint = container.EvaluatePosition(i, 0.5f);
            UnityEditor.Handles.Label(midPoint, label);
        }
    }
#endif
}
