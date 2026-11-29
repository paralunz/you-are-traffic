using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

[RequireComponent(typeof(SplineContainer))]
public class LaneSegment : MonoBehaviour
{
    [Serializable]
    class LaneConfig
    {
        public int SplineIndex;
        public bool IsClosed;
    }

    public List<LaneEdge> Lanes { get; private set; }
    public IntersectionManager Intersection
    {
        get => intersection;
        set
        {
            intersection = value;
            ApplyIntersection();
        }
    }

    [SerializeField] LaneDirection laneDirection;
    [SerializeField] List<LaneConfig> laneConfigurations = new();

    SplineContainer container;
    IntersectionManager intersection;

    public void SetLanesClosed(bool isClosed)
    {
        foreach (LaneEdge edge in Lanes)
            edge.IsClosed = isClosed;
    }

    public void BuildLanes()
    {
        if (container == null)
            container = GetComponent<SplineContainer>();

        Lanes = new(container.Splines.Count);

        for (int i = 0; i < container.Splines.Count; ++i)
            Lanes.Add(new LaneEdge(container, i, laneDirection));

        ApplyLaneConfigurations();
        ApplyIntersection();
    }

    void Awake() => BuildLanes();

    void ApplyIntersection()
    {
        if (Lanes == null) return;

        foreach (LaneEdge lane in Lanes)
            lane.Intersection = intersection;
    }

    void ApplyLaneConfigurations()
    {
        if (Lanes == null)
            return;

        for (int i = 0; i < Lanes.Count; ++i)
            Lanes[i].IsClosed = false;

        foreach (LaneConfig config in laneConfigurations)
        {
            if (config.SplineIndex < 0 || config.SplineIndex >= Lanes.Count)
            {
                Debug.LogWarning($"Invalid lane index {config.SplineIndex}", this);
                continue;
            }
            Lanes[config.SplineIndex].IsClosed = config.IsClosed;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        ApplyLaneConfigurations();
    }

    void OnDrawGizmosSelected()
    {
        if (UnityEditor.Selection.activeGameObject != gameObject)
            return;

        if (container == null && !TryGetComponent(out container))
            return;

        for (int i = 0; i < container.Splines.Count; i++)
        {
            Spline spline = container.Splines[i];
            if (spline.Count == 0) continue;

            bool isClosed = Lanes != null && i < Lanes.Count
                ? Lanes[i].IsClosed
                : laneConfigurations.Find(c => c.SplineIndex == i)?.IsClosed ?? false;

            string label = $"Spline {i}" + (isClosed ? " (Closed)" : "");

            Vector3 position = container.EvaluatePosition(i, 0.5f);
            UnityEditor.Handles.Label(position, label);
        }
    }
#endif
}
