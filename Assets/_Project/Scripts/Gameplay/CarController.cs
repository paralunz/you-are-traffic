using UnityEngine;
using System.Collections.Generic;
using System;

public enum CarLane
{
    Left,
    Right,
}

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    enum CarState
    {
        Driving,
        Stopped,
    }

    [Header("Car Specs")]
    [SerializeField] float maxSpeed = 10f;
    [SerializeField] float acceleration = 4f;
    [SerializeField] float deceleration = 20f;
    [SerializeField] float brakingDistance = 6f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField] int startLaneIndex;
    [SerializeField] LaneSegment endLane;
    [SerializeField] int endLaneIndex;
    [field: SerializeField] public CarLane DrivingLane { get; private set; }
    [SerializeField, Range(0, 1)] float stopLaneThreshold = 0.8f;

    [Header("Car Detection")]
    [Header("Car Detection")]
    [SerializeField] Transform detectTransform;
    [SerializeField] float detectDistance = 15f;
    [SerializeField] LayerMask detectLayer;

    Rigidbody rb;
    List<LaneEdge> lanePath = new();

    int currentIndex = 0;
    float currentSpeed = 0f;
    float progress = 0f;
    CarState currentState = CarState.Driving;

    bool isNextLaneClosed = false;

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

    void Update()
    {
        isNextLaneClosed = currentIndex + 1 < lanePath.Count && lanePath[currentIndex + 1].IsClosed;

        switch (currentState)
        {
            case CarState.Driving:
                if (currentSpeed <= 0f)
                    currentState = CarState.Stopped;
                break;

            case CarState.Stopped:
                if (!isNextLaneClosed)
                    currentState = CarState.Driving;
                break;
        }
    }

    void FixedUpdate()
    {
        if (currentIndex >= lanePath.Count) return;
        UpdateDriving();
    }

    float GetRemainingDistance()
    {
        float remainingDistance = float.MaxValue;

        // Closed lane
        if (isNextLaneClosed && progress <= stopLaneThreshold)
        {
            remainingDistance =
                (stopLaneThreshold - progress) * lanePath[currentIndex].Length;
        }

        // Car ahead
        if (Physics.Raycast(
                detectTransform.position,
                detectTransform.forward,
                out RaycastHit hit,
                detectDistance,
                detectLayer,
                QueryTriggerInteraction.Collide
            ))
        {
            Rigidbody otherRb = hit.collider.GetComponentInParent<Rigidbody>();

            if (otherRb != null && otherRb != rb)
            {
                float carRemainingDistance =
                    hit.distance - brakingDistance;

                remainingDistance = Mathf.Min(
                    remainingDistance,
                    carRemainingDistance
                );
            }
        }

        return remainingDistance;
    }

    void UpdateDriving()
    {
        float laneLength = lanePath[currentIndex].Length;
        float remainingDistance = GetRemainingDistance();
        float targetSpeed = maxSpeed;

        if (remainingDistance != float.MaxValue)
        {
            if (isNextLaneClosed && progress <= stopLaneThreshold && remainingDistance <= 0.05f)
            {
                progress = stopLaneThreshold;
                currentSpeed = 0f;
                MoveAlongLane();
                return;
            }

            float safeStopSpeed = Mathf.Sqrt(deceleration * Mathf.Max(0f, remainingDistance));
            targetSpeed = Mathf.Min(maxSpeed, safeStopSpeed);
        }

        float speedChange = targetSpeed < currentSpeed ? deceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            speedChange * Time.fixedDeltaTime
        );

        progress += currentSpeed * Time.fixedDeltaTime / laneLength;

        while (progress >= 1f)
        {
            float overflowMeters = (progress - 1f) * laneLength;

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

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (detectTransform == null)
            return;

        Vector3 origin = detectTransform.position;
        Vector3 direction = detectTransform.forward;

        // Stop car distance (RED)
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + direction * brakingDistance);
        Gizmos.DrawWireSphere(
            origin + direction * brakingDistance,
            0.15f
        );

        // Detection distance (BLUE)
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(origin, origin + direction * detectDistance);
        Gizmos.DrawWireSphere(
            origin + direction * detectDistance,
            0.15f
        );
    }
#endif
}
