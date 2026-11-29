using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Car Specifications")]
    [SerializeField, Min(0f)] float maxSpeed = 10f;
    [SerializeField, Min(0f)] float acceleration = 4f;
    [SerializeField, Min(0.01f)] float deceleration = 20f;
    [SerializeField, Min(0)] float brakingDistance = 3f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField, Min(0)] int startLaneIndex = 0;
    [SerializeField] LaneSegment endLane;
    [SerializeField, Min(0)] int endLaneIndex = 0;
    [SerializeField, Min(0.01f)] float stoppingBuffer = 2f;

    Rigidbody rb;
    List<LaneEdge> lanePath;
    int currentIndex;
    float currentSpeed;
    float laneProgress;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        BuildPath(maxSpeed);
    }

    void FixedUpdate()
    {
        if (currentIndex >= lanePath.Count)
            enabled = false;

        float targetSpeed = GetTargetSpeed();
        float rate = targetSpeed < currentSpeed ? deceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
        FollowPath();
    }

    void BuildPath(float initialSpeed)
    {
        if (!TryGetEdge(startLane, startLaneIndex, out LaneEdge startEdge) ||
            !TryGetEdge(endLane, endLaneIndex, out LaneEdge endEdge))
        {
            enabled = false;
            return;
        }

        lanePath = LaneEdge.BFS(startEdge, endEdge);
        if (lanePath == null)
        {
            Debug.LogError(
                $"Invalid route from {startLane.name}[{startLaneIndex}] to {endLane.name}[{endLaneIndex}].",
                this
            );
            enabled = false;
            return;
        }

        currentIndex = 0;
        currentSpeed = initialSpeed;
        laneProgress = 0f;
        enabled = true;
    }

    bool TryGetEdge(LaneSegment lane, int index, out LaneEdge edge)
    {
        bool isValid = lane != null && lane.Lanes != null && index >= 0 && index < lane.Lanes.Count;
        edge = isValid ? lane.Lanes[index] : null;

        if (!isValid)
            Debug.LogError($"Missing lane or invalid lane index {index}.", this);

        return isValid;
    }

    void FollowPath()
    {
        if (currentIndex >= lanePath.Count) return;

        laneProgress += currentSpeed * Time.fixedDeltaTime / lanePath[currentIndex].Length;
        if (laneProgress >= 1)
        {
            laneProgress -= 1;
            ++currentIndex;
        }

        MoveAlongLane();
    }

    void MoveAlongLane()
    {
        if (currentIndex >= lanePath.Count) return;

        LaneEdge currentLane = lanePath[currentIndex];
        rb.MovePosition(currentLane.GetPosition(laneProgress));

        Vector3 tangent = currentLane.GetTangent(laneProgress);
        if (tangent.sqrMagnitude > 0.0001f)
            rb.MoveRotation(Quaternion.LookRotation(tangent, Vector3.up));
    }

    float GetTargetSpeed()
    {
        if (!IsNextLaneBlocked())
            return maxSpeed;

        float distance = Vector3.Distance(rb.position, lanePath[currentIndex + 1].GetPosition(0f)) - stoppingBuffer;

        if (distance <= 0f)
            return 0f;

        float brakingSpeed = Mathf.Sqrt(2f * deceleration * distance);
        return Mathf.Min(maxSpeed, brakingSpeed);
    }

    bool IsNextLaneBlocked()
    {
        int nextIndex = currentIndex + 1;
        if (nextIndex < 0 || nextIndex >= lanePath.Count)
            return false;

        return lanePath[nextIndex].IsClosed;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = Color.red;
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, brakingDistance);
        UnityEditor.Handles.color = Color.yellow;
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, stoppingBuffer);
    }
#endif
}
