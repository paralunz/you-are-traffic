using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public static event Action<CarController> OnFinishedPath;

    static readonly HashSet<CarController> activeCars = new();
    static readonly RaycastHit[] detectHits = new RaycastHit[16];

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

    [Header("Intersections")]
    [Tooltip("Distance from the end of the lane at which the car asks to cross. Keep above the braking distance.")]
    [SerializeField, Min(0f)] float requestDistance = 8f;
    [Tooltip("Distance into the exit lane at which the car frees the intersection.")]
    [SerializeField, Min(0f)] float clearDistance = 4f;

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
    public float ExitDistance => clearDistance + brakingDistance + detectRadius;
    public float QueueSpacing => spawnBoxSize.z + brakingDistance + detectRadius;
    public LaneDirection LaneDirection =>
        lanePath != null && currentIndex < lanePath.Count
            ? lanePath[currentIndex].laneDirection
            : LaneDirection.Left;

    // Clamped so a car that has finished its path still reports its last lane
    public LaneEdge CurrentEdge =>
        lanePath != null ? lanePath[Mathf.Min(currentIndex, lanePath.Count - 1)] : null;

    LaneEdge PreviousEdge =>
        lanePath != null && currentIndex > 0 ? lanePath[currentIndex - 1] : null;

    Rigidbody rb;

    List<LaneEdge> lanePath;
    float currentSpeed = 0f;
    float laneProgress = 0f;
    int currentIndex = 0;

    LaneIntersection requestedIntersection; // queued at or crossing
    int reservedIndex = -1;                 // path index of the approved intersection lane

    float DistanceToLaneEnd => (1f - laneProgress) * lanePath[currentIndex].length;

    bool IsNextLaneClosed() => currentIndex + 1 < lanePath.Count && lanePath[currentIndex + 1].isClosed;

    bool IsNextLaneIntersection()
    {
        int next = currentIndex + 1;
        return next < lanePath.Count
            && lanePath[next].intersection != null
            && lanePath[next].intersection != lanePath[currentIndex].intersection;
    }

    bool MustStopAtLaneEnd() =>
        IsNextLaneClosed() ||
        (IsNextLaneIntersection() && reservedIndex != currentIndex + 1);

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

    void OnEnable()
    {
        activeCars.Add(this);
    }

    void OnDisable()
    {
        activeCars.Remove(this);
        LeaveIntersection();
    }

    void Start()
    {
        if (lanePath == null) BuildPath(0f);
    }

    void FixedUpdate()
    {
        if (lanePath == null) return;
        FollowPath();
        if (currentIndex >= lanePath.Count)
        {
            enabled = false;
            OnFinishedPath?.Invoke(this);
            return;
        }
    }

    void BuildPath(float initialSpeed)
    {
        LeaveIntersection();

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

    void UpdateIntersection()
    {
        if (reservedIndex >= 0)
        {
            bool hasCleared = currentIndex > reservedIndex + 1 ||
                (currentIndex == reservedIndex + 1 &&
                 laneProgress * lanePath[currentIndex].length >= clearDistance);

            // Give up the slot if a lane closed before the car entered
            bool isCancelled = currentIndex < reservedIndex &&
                (lanePath[reservedIndex].isClosed ||
                 (reservedIndex + 1 < lanePath.Count && lanePath[reservedIndex + 1].isClosed));

            if (hasCleared || isCancelled) LeaveIntersection();
            return;
        }

        // Only the front car of a lane, close to the junction, may ask
        if (!IsNextLaneIntersection() || DistanceToLaneEnd > requestDistance || HasCarAheadOnLane())
        {
            LeaveIntersection();
            return;
        }

        int next = currentIndex + 1;
        LaneEdge lane = lanePath[next];
        LaneEdge exit = next + 1 < lanePath.Count ? lanePath[next + 1] : null;

        requestedIntersection = lane.intersection;
        if (requestedIntersection.TryReserve(this, lane, exit))
            reservedIndex = next;
    }

    void LeaveIntersection()
    {
        if (requestedIntersection != null)
            requestedIntersection.Release(this);

        requestedIntersection = null;
        reservedIndex = -1;
    }

    bool HasCarAheadOnLane()
    {
        LaneEdge lane = lanePath[currentIndex];

        foreach (CarController other in activeCars)
        {
            if (other != this && other.CurrentEdge == lane && other.laneProgress > laneProgress)
                return true;
        }

        return false;
    }

    void FollowPath()
    {
        UpdateIntersection();

        float targetSpeed = GetTargetSpeed();
        float speedRate = targetSpeed < currentSpeed ? deceleration : acceleration;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedRate * Time.fixedDeltaTime);
        if (targetSpeed == 0f && currentSpeed < stopEpsilon)
            currentSpeed = 0f;

        float remainingStep = currentSpeed * Time.fixedDeltaTime;

        while (remainingStep > 0f)
        {
            float laneLength = lanePath[currentIndex].length;

            if (MustStopAtLaneEnd())
            {
                float distToStop = Mathf.Max(0f, DistanceToStopPoint());
                if (remainingStep >= distToStop)
                {
                    laneProgress += distToStop / laneLength;
                    currentSpeed = 0f;
                    break;
                }
            }

            float distToEnd = DistanceToLaneEnd;
            if (remainingStep < distToEnd)
            {
                laneProgress += remainingStep / laneLength;
                break;
            }

            remainingStep -= distToEnd;
            ++currentIndex;
            laneProgress = 0f;

            if (currentIndex >= lanePath.Count)
                return;
        }

        MoveAlongLane();
    }

    float GetTargetSpeed()
    {
        float stoppingDistance = DistanceToCarAhead() - brakingDistance;
        if (MustStopAtLaneEnd())
            stoppingDistance = Mathf.Min(stoppingDistance, DistanceToStopPoint());

        if (stoppingDistance <= stopEpsilon)
            return 0f;

        float safeStopSpeed = Mathf.Sqrt(
            2f * deceleration * stoppingDistance / brakingSafetyFactor
        );

        return Mathf.Min(maxSpeed, safeStopSpeed);
    }

    float DistanceToStopPoint() => DistanceToLaneEnd - brakingDistance;

    float DistanceToCarAhead()
    {
        float closest = float.PositiveInfinity;
        if (detectTransform == null) return closest;

        int count = Physics.SphereCastNonAlloc(
            detectTransform.position, detectRadius, detectTransform.forward,
            detectHits, detectDistance, detectLayer,
            QueryTriggerInteraction.Ignore);

        // Approaching or crossing a junction, cross traffic must not stop the car
        bool atIntersection = reservedIndex >= 0 || IsNextLaneIntersection();

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = detectHits[i];

            // A distance of 0 means the collider already overlapped the sphere at the start
            if (hit.distance <= 0f || hit.rigidbody == null || hit.rigidbody == rb)
                continue;

            if (atIntersection
                && hit.rigidbody.TryGetComponent(out CarController other)
                && !IsInMyWay(other))
                continue;

            closest = Mathf.Min(closest, hit.distance);
        }

        return closest;
    }

    // True if the other car is on the remaining route, or has just left this car's lane
    bool IsInMyWay(CarController other)
    {
        LaneEdge edge = other.CurrentEdge;

        return edge == null
            || lanePath.IndexOf(edge, currentIndex) >= 0
            || other.PreviousEdge == lanePath[currentIndex];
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
