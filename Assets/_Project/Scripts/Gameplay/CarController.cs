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
    float distanceTraveled;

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

        distanceTraveled += speed * Time.fixedDeltaTime / lanePath[currentIndex].Length;
        MoveAlongLane();

        if (distanceTraveled >= 1f)
        {
            distanceTraveled -= 1f;
            currentIndex = Math.Min(currentIndex + 1, lanePath.Count);
        }
    }

    void MoveAlongLane()
    {
        if (currentIndex >= lanePath.Count) return;

        rb.MovePosition(lanePath[currentIndex].GetPosition(distanceTraveled));

        Vector3 tangent = lanePath[currentIndex].GetTangent(distanceTraveled);
        if (tangent.sqrMagnitude > 0.0001f)
        {
            var rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            rb.MoveRotation(rotation);
        }
    }
}
