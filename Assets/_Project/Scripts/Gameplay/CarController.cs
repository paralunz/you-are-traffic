using UnityEngine;
using System.Collections.Generic;
using System;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    enum CarState
    {
        DRIVING,
        STOPPED,
    }

    [Header("Car Specs")]
    [SerializeField] float maxSpeed = 10f;
    [SerializeField] float acceleration = 8f;
    [SerializeField] float brakingDistance = 6f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField] int startLaneIndex;
    [SerializeField] LaneSegment endLane;
    [SerializeField] int endLaneIndex;
    [SerializeField, Range(0, 1)] float stopLaneTreshold = 0.8f;

    Rigidbody rb;
    List<LaneEdge> lanePath = new();

    int currentIndex = 0;
    float currentSpeed = 0f;
    float progress = 0f;
    CarState currentState = CarState.DRIVING;

    void Awake()
    {
        Debug.Assert(startLane != null, $"{name}: startLane reference is missing!", this);
        rb = GetComponent<Rigidbody>();
        currentSpeed = maxSpeed;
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

        bool hasNextLane = currentIndex + 1 < lanePath.Count;
        bool isNextLaneClosed = hasNextLane && lanePath[currentIndex + 1].IsClosed;

        switch (currentState)
        {
            case CarState.DRIVING:
                UpdateDriving(isNextLaneClosed);
                break;
            case CarState.STOPPED:
                if (!isNextLaneClosed)
                    currentState = CarState.DRIVING;
                break;
        }
    }

    void UpdateDriving(bool isNextLaneClosed)
    {
        float laneLength = lanePath[currentIndex].Length;

        if (isNextLaneClosed && progress <= stopLaneTreshold)
        {
            float remainingMeters = (stopLaneTreshold - progress) * laneLength;
            if (remainingMeters <= 0.05f) // If we really close at stopping distance, set it all to 0 and stop
            {
                progress = stopLaneTreshold;
                currentSpeed = 0;
                currentState = CarState.STOPPED;
                MoveAlongLane();
                return;
            }

            float brakeFactor = Mathf.Clamp01(remainingMeters / brakingDistance);
            float targetSpeed = maxSpeed * brakeFactor;
            currentSpeed = Mathf.Min(currentSpeed, targetSpeed);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * Time.fixedDeltaTime);
        }

        progress += currentSpeed * Time.fixedDeltaTime / laneLength;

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
