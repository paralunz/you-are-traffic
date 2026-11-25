using UnityEngine;
using System.Collections.Generic;
using System;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Car Specs")]
    [SerializeField] float speed;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField] int startLaneIndex;
    [SerializeField] LaneSegment endLane;
    [SerializeField] int endLaneIndex;

    Rigidbody rb;
    List<LaneEdge> lanePath = new();

    int currentIndex = 0;
    float progress = 0f;

    void Awake()
    {
        Debug.Assert(startLane != null, $"{name}: startLane reference is missing!", this);
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        LaneEdge startEdge = startLane.Edges[startLaneIndex];
        LaneEdge endEdge = endLane.Edges[endLaneIndex];

        lanePath = LaneEdge.BFS(startEdge, endEdge);
        if (lanePath == null)
        {
            Debug.LogError(
                $"[{name}] Pathfinding failed: no route from {startLane.name}[{startLaneIndex}] to {endLane.name}[{endLaneIndex}].",
                this
            );
            enabled = false;
            return;
        }
    }

    void FixedUpdate()
    {
        if (currentIndex >= lanePath.Count) return;

        UpdateDriving();
    }

    void UpdateDriving()
    {
        float laneLength = lanePath[currentIndex].Length;
        progress += speed * Time.fixedDeltaTime / laneLength;

        while (progress >= 1f)
        {
            float overflowMeters = (progress - 1f) * laneLength;

            // If no more road, complete moving alone the lane so it doesn't stop just short of it.
            if (currentIndex + 1 >= lanePath.Count)
            {
                progress = 1f;
                MoveAlongLane();
                currentIndex++;
                return;
            }

            currentIndex++;
            laneLength = lanePath[currentIndex].Length;
            progress = overflowMeters / laneLength;
        }

        MoveAlongLane();
    }

    void MoveAlongLane()
    {
        if (currentIndex >= lanePath.Count) return;

        rb.MovePosition(lanePath[currentIndex].GetPosition(progress));

        Vector3 tangent = lanePath[currentIndex].GetTangent(progress);
        if (tangent.sqrMagnitude > 0.0001f)
        {
            var rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            rb.MoveRotation(rotation);
        }
    }
}
