using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public static event Action<CarController> OnFinishedPath;

    [Header("Car Specifications")]
    [SerializeField, Min(0f)] float maxSpeed = 10f;
    [SerializeField, Min(0f)] float acceleration = 4f;
    [SerializeField, Min(0.01f)] float deceleration = 20f;
    [SerializeField, Min(0f)] float brakingDistance = 2f;
    [SerializeField, Min(1f)] float brakingSafetyFactor = 1.5f;
    [SerializeField, Min(0.01f)] float stopEpsilon = 0.05f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField, Min(0)] int startLaneIndex = 0;
    [SerializeField] LaneSegment endLane;
    [SerializeField, Min(0)] int endLaneIndex = 0;

    [Header("Car Detection")]
    [SerializeField] Transform detectTransform;
    [SerializeField, Min(0f)] float detectDistance = 6f;
    [SerializeField, Min(0f)] float detectRadius = 0.5f;
    [SerializeField] LayerMask detectLayer;

    [Header("Spawn Clearance")]
    [SerializeField] Vector3 spawnBoxCenter = new(0f, 0.75f, 0f);
    [SerializeField] Vector3 spawnBoxSize = new(2f, 1.5f, 4f);

    public Vector3 SpawnBoxCenter => spawnBoxCenter;
    public Vector3 SpawnBoxSize => spawnBoxSize;
    public LaneDirection LaneDirection =>
        lanePath != null && currentIndex < lanePath.Count
            ? lanePath[currentIndex].laneDirection
            : LaneDirection.Left;

    Rigidbody rb;

    List<LaneEdge> lanePath;
    float currentSpeed = 0f;
    float laneProgress = 0f;
    int currentIndex = 0;

    bool IsNextLaneClosed() => currentIndex + 1 < lanePath.Count && lanePath[currentIndex + 1].isClosed;

    public void SetRoute(LaneSegment startLane, LaneSegment endLane, int startLaneIndex = 0, int endLaneIndex = 0)
    {
        this.startLane = startLane;
        this.endLane = endLane;
        this.startLaneIndex = startLaneIndex;
        this.endLaneIndex = endLaneIndex;
        BuildPath(maxSpeed);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        if (lanePath == null) BuildPath(0f);
    }

    void FixedUpdate()
    {
        if (lanePath == null) return;
        if (currentIndex >= lanePath.Count)
        {
            enabled = false; // Makes sure it only fires once
            OnFinishedPath?.Invoke(this);
            return;
        }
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
                $"[{name}] Pathfinding failed: invalid route from {startLane.name}[{startLaneIndex}] to {endLane.name}[{endLaneIndex}].",
                this
            );
            enabled = false;
            return;
        }

        currentIndex = 0;
        laneProgress = 0f;
        currentSpeed = initialSpeed;
        enabled = true;
    }

    bool TryGetEdge(LaneSegment lane, int index, out LaneEdge edge)
    {
        bool isValid = lane != null && index >= 0 && index < lane.lanes.Count;
        edge = isValid ? lane.lanes[index] : null;

        if (!isValid)
            Debug.LogError($"[{name}] Missing lane or invalid lane index {index}.", this);

        return isValid;
    }

    void FollowPath()
    {
        float laneLength = lanePath[currentIndex].length;
        float targetSpeed = GetTargetSpeed(laneLength);
        float speedRate = targetSpeed < currentSpeed ? deceleration : acceleration;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedRate * Time.fixedDeltaTime);
        if (targetSpeed == 0f && currentSpeed < stopEpsilon)
            currentSpeed = 0f;

        float remainingStep = currentSpeed * Time.fixedDeltaTime;

        while (remainingStep > 0f)
        {
            laneLength = lanePath[currentIndex].length;

            if (IsNextLaneClosed())
            {
                float distToStop = Mathf.Max(0f, DistanceToStopPoint(laneLength));
                if (remainingStep >= distToStop)
                {
                    laneProgress += distToStop / laneLength;
                    currentSpeed = 0f;
                    break;
                }
            }

            float distToEnd = (1f - laneProgress) * laneLength;
            if (remainingStep < distToEnd)
            {
                laneProgress += remainingStep / laneLength;
                break;
            }

            remainingStep -= distToEnd;

            if (currentIndex + 1 >= lanePath.Count)
            {
                laneProgress = 1f;
                currentSpeed = 0f;
                MoveAlongLane();
                ++currentIndex;
                return;
            }

            ++currentIndex;
            laneProgress = 0f;
        }

        MoveAlongLane();
    }

    float GetTargetSpeed(float laneLength)
    {
        float stoppingDistance = DistanceToCarAhead() - brakingDistance;
        if (IsNextLaneClosed())
            stoppingDistance = Mathf.Min(stoppingDistance, DistanceToStopPoint(laneLength));

        if (stoppingDistance <= stopEpsilon)
            return 0f;

        float safeStopSpeed = Mathf.Sqrt(
            2f * deceleration * stoppingDistance / brakingSafetyFactor
        );

        return Mathf.Min(maxSpeed, safeStopSpeed);
    }

    float DistanceToStopPoint(float laneLength) => (1f - laneProgress) * laneLength - brakingDistance;

    float DistanceToCarAhead()
    {
        if (detectTransform != null
            && Physics.SphereCast(
                detectTransform.position, detectRadius, detectTransform.forward,
                out RaycastHit hit, detectDistance, detectLayer,
                QueryTriggerInteraction.Ignore)
            && hit.rigidbody != null
            && hit.rigidbody != rb)
            return hit.distance;

        return float.PositiveInfinity;
    }

    void MoveAlongLane()
    {
        LaneEdge currentLane = lanePath[currentIndex];
        rb.MovePosition(currentLane.GetPosition(laneProgress));

        Vector3 tangent = currentLane.GetTangent(laneProgress);
        if (tangent.sqrMagnitude > 0.0001f)
            rb.MoveRotation(Quaternion.LookRotation(tangent, Vector3.up));
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (detectTransform == null)
            return;

        Vector3 origin = detectTransform.position;
        Vector3 direction = detectTransform.forward;

        // Braking distance
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + direction * brakingDistance);
        Gizmos.DrawWireSphere(origin + direction * brakingDistance, 0.15f);

        // Detection distance, with the end sphere showing the cast radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(origin, origin + direction * detectDistance);
        Gizmos.DrawWireSphere(origin + direction * detectDistance, detectRadius);

        // Draw relative to the car's position and rotation
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = Color.pink;
        Gizmos.DrawWireCube(spawnBoxCenter, spawnBoxSize);

        // Reset so the other gizmos aren't affected
        Gizmos.matrix = Matrix4x4.identity;
    }
#endif
}
