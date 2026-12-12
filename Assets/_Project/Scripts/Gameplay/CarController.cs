using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public enum Mood { Calm, Annoyed, Angry }

    [Header("Car Specifications")]
    [SerializeField, Min(0f)] float maxSpeed = 10f;
    [SerializeField, Min(0f)] float acceleration = 4f;
    [SerializeField, Min(0.01f)] float deceleration = 20f;

    [Header("Happiness")]
    [Tooltip("Seconds stopped before the car becomes annoyed.")]
    [SerializeField, Min(0f)] float annoyanceTime = 5f;
    [Tooltip("Extra seconds stopped, on top of annoyance, before the car becomes angry.")]
    [SerializeField, Min(0f)] float angerTime = 5f;
    [Tooltip("Seconds of annoyance/frustration reduced per second while moving.")]
    [SerializeField, Min(0f)] float moodRecoveryRate = 1f;

    [Header("Car Detection")]
    [SerializeField] LayerMask carLayerMask;
    [SerializeField] Transform carDetector;
    [SerializeField, Min(0.01f)] float detectorRadius = 0.5f;
    [SerializeField, Min(0f)] float brakingDistance = 6f;
    [SerializeField, Min(0.01f)] float stopGap = 2f;
    [SerializeField, Min(0.01f)] float hardStopDistance = 0.25f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField, Min(0)] int startLaneIndex = 0;
    [SerializeField] LaneSegment endLane;
    [SerializeField, Min(0)] int endLaneIndex = 0;

    [Header("Spawn Clearance")]
    [field: SerializeField] public Vector3 SpawnBoxCenter { get; private set; }
    [field: SerializeField] public Vector3 SpawnBoxSize { get; private set; } = Vector3.one;

    public Action<CarController> PathFinished;

    /// <summary>Raised once when the annoyance timer completes (Calm -> Annoyed).</summary>
    public event Action<CarController> Annoyed;

    /// <summary>Raised once when the anger timer completes (Annoyed -> Angry).</summary>
    public event Action<CarController> Angered;

    /// <summary>Raised when an annoyed car fully calms down while moving (Annoyed -> Calm).</summary>
    public event Action<CarController> Calmed;

    public Mood CurrentMood { get; private set; } = Mood.Calm;

    const float StoppedSpeedThreshold = 0.1f;

    Rigidbody rb;
    List<LaneEdge> lanePath;
    int currentIndex;
    float currentSpeed;
    float laneProgress;

    bool hasCrashed;
    bool ignoreSafety;
    float frustrationTimer;

    public void SetIgnoreSafety(bool ignore) => ignoreSafety = ignore;

    public void SetRoute(LaneSegment startLane, LaneSegment endLane, int startLaneIndex, int endLaneIndex)
    {
        this.startLane = startLane;
        this.endLane = endLane;
        this.startLaneIndex = startLaneIndex;
        this.endLaneIndex = endLaneIndex;
        BuildPath(maxSpeed);
    }

    public LaneEdge CurrentLane => GetLane(currentIndex);
    LaneEdge NextLane => GetLane(currentIndex + 1);

    LaneEdge GetLane(int index) =>
        lanePath != null && index >= 0 && index < lanePath.Count ? lanePath[index] : null;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        if (lanePath == null)
            BuildPath(maxSpeed);
    }

    void FixedUpdate()
    {
        if (lanePath == null || currentIndex >= lanePath.Count)
        {
            enabled = false;
            return;
        }

        if (!ignoreSafety)
            UpdateMood();
        float targetSpeed = (CurrentMood == Mood.Angry || ignoreSafety) ? maxSpeed : GetTargetSpeed();
        float rate = targetSpeed < currentSpeed ? deceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
        FollowPath();
    }

    void OnTriggerEnter(Collider hitCollider) => HandleCarTrigger(hitCollider);

    void OnTriggerStay(Collider hitCollider)
    {
        if (CurrentMood == Mood.Angry || ignoreSafety)
            HandleCarTrigger(hitCollider);
    }

    void HandleCarTrigger(Collider hitCollider)
    {
        Rigidbody body = hitCollider.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out CarController other)) return;
        if (other == this || hasCrashed || other.hasCrashed) return;

        // Calm/annoyed cars travelling the same direction never crash (following, merging, overlapping spawns),
        // unless at least one of them is angry or has safety bypassed (e.g. main menu traffic).
        bool allowAnyCollision = ignoreSafety || other.ignoreSafety
            || CurrentMood == Mood.Angry || other.CurrentMood == Mood.Angry;
        if (!allowAnyCollision)
        {
            LaneEdge mine = CurrentLane;
            LaneEdge theirs = other.CurrentLane;
            if (mine != null && theirs != null && mine.Direction == theirs.Direction) return;
        }

        hasCrashed = other.hasCrashed = true; // handle each crash once
        Vector3 crashPosition = (transform.position + other.transform.position) * 0.5f;
        CrashManager.TryHandleCrash(crashPosition);
        if (!ignoreSafety && !other.ignoreSafety)
            ScoreManager.TryRecordCarCollision();

        Destroy(gameObject);
        Destroy(other.gameObject);
    }

    void UpdateMood()
    {
        if (CurrentMood == Mood.Angry) return;

        if (currentSpeed >= StoppedSpeedThreshold)
        {
            if (frustrationTimer > 0f)
            {
                frustrationTimer = Mathf.Max(0f, frustrationTimer - moodRecoveryRate * Time.fixedDeltaTime);
                if (CurrentMood == Mood.Annoyed && frustrationTimer <= 0f)
                {
                    CurrentMood = Mood.Calm;
                    Calmed?.Invoke(this);
                }
            }
            return;
        }

        frustrationTimer += Time.fixedDeltaTime;

        if (CurrentMood == Mood.Calm)
        {
            if (frustrationTimer < annoyanceTime) return;

            CurrentMood = Mood.Annoyed;
            Annoyed?.Invoke(this);
        }
        else // Annoyed
        {
            if (frustrationTimer < annoyanceTime + angerTime) return;

            CurrentMood = Mood.Angry;
            ReleaseIntersections(); // leave the queue so it doesn't hold others up
            Angered?.Invoke(this);
        }
    }

    void ResetMood()
    {
        CurrentMood = Mood.Calm;
        frustrationTimer = 0f;
    }

    void ReleaseIntersections()
    {
        if (lanePath == null) return;

        for (int i = currentIndex; i <= currentIndex + 1 && i < lanePath.Count; i++)
            if (lanePath[i].Intersection != null)
                lanePath[i].Intersection.Release(this);
    }

    void OnDisable() => ReleaseIntersections();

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
        hasCrashed = false;
        ResetMood();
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
        if (lanePath == null || currentIndex >= lanePath.Count) return;

        laneProgress += currentSpeed * Time.fixedDeltaTime / lanePath[currentIndex].Length;
        if (laneProgress >= 1f)
        {
            laneProgress -= 1f;
            LaneEdge previous = lanePath[currentIndex];
            ++currentIndex;
            if (previous.Intersection != null)
                previous.Intersection.Release(this, previous);

            if (currentIndex >= lanePath.Count)
            {
                OnPathFinished();
                return;
            }
        }

        MoveAlongLane();
    }

    void OnPathFinished()
    {
        enabled = false;

        if (PathFinished != null)
            PathFinished.Invoke(this);
        else
            Destroy(gameObject);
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

    readonly RaycastHit[] hitBuffer = new RaycastHit[32];
    float GetTargetSpeed()
    {
        int hitCount = Physics.SphereCastNonAlloc(
            carDetector.position,
            detectorRadius,
            carDetector.forward,
            hitBuffer,
            brakingDistance,
            carLayerMask,
            QueryTriggerInteraction.Collide
        );

        float carDistance = float.MaxValue;
        bool carAhead = false;

        for (int i = 0; i < hitCount; ++i)
        {
            RaycastHit hit = hitBuffer[i];
            if (hit.rigidbody == rb) continue;

            if (hit.rigidbody != null
                && hit.rigidbody.TryGetComponent(out CarController other))
            {
                LaneEdge theirs = other.CurrentLane;

                // Different direction: act as if it doesn't exist
                if (theirs == null || theirs.Direction != CurrentLane.Direction) continue;

                // Only follow cars on my lane or the one I'm entering
                if (theirs != CurrentLane && theirs != NextLane) continue;

                if (theirs == CurrentLane) carAhead = true;
            }

            if (hit.distance < carDistance)
                carDistance = hit.distance;
        }

        // Emergency snap-stop ONLY for an actual car right on top of us (also catches distance == 0 when overlapping).
        if (carDistance <= hardStopDistance)
        {
            currentSpeed = 0f;
            return 0f;
        }

        float distance = carDistance;

        // A closed / reserved next lane acts like a wall at its start: brake smoothly toward it.
        if (IsNextLaneBlocked(carAhead))
        {
            float laneDistance = Vector3.Distance(rb.position, lanePath[currentIndex + 1].GetPosition(0f));
            distance = Mathf.Min(distance, laneDistance);
        }

        if (distance == float.MaxValue)
            return maxSpeed;

        // Constant-deceleration braking curve. No snap to 0 here: the target just reaches 0 as room -> 0
        // and MoveTowards in FixedUpdate eases the speed down at `deceleration`.
        float room = Mathf.Max(0f, distance - stopGap);
        return Mathf.Min(maxSpeed, Mathf.Sqrt(2f * deceleration * room));
    }

    bool IsNextLaneBlocked(bool carAhead)
    {
        int nextIndex = currentIndex + 1;
        if (nextIndex >= lanePath.Count) return false;

        LaneEdge next = lanePath[nextIndex];
        if (next.IsClosed) return true;
        if (next.Intersection == null) return false;

        float remaining = (1f - laneProgress) * lanePath[currentIndex].Length;
        if (remaining > brakingDistance) return false;

        // Only the front car may reserve
        return carAhead || !next.Intersection.TryReserve(this, next);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (carDetector == null) return;

        Vector3 origin = carDetector.position;
        Vector3 forward = carDetector.forward;

        Vector3 stopEnd = origin + forward * stopGap;
        Vector3 brakeEnd = origin + forward * brakingDistance;

        // Stop gap line & end cap
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, stopEnd);
        Gizmos.DrawWireSphere(stopEnd, detectorRadius);

        // Braking distance line & end cap
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(stopEnd, brakeEnd);
        Gizmos.DrawWireSphere(brakeEnd, detectorRadius);

        // Spawn Clearance
        Gizmos.color = Color.pink;
        Gizmos.DrawWireCube(SpawnBoxCenter, SpawnBoxSize);
    }
#endif
}
