using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Car Specifications")]
    [SerializeField, Min(0f)] float maxSpeed = 10f;
    [SerializeField, Min(0f)] float acceleration = 4f;
    [SerializeField, Min(0.01f)] float deceleration = 20f;
    [SerializeField, Min(0f)] float brakingDistance = 2f;
    [SerializeField, Min(1f)] float brakingSafetyFactor = 1.5f;

    [Header("Lane Pathfinding")]
    [SerializeField] LaneSegment startLane;
    [SerializeField] int startLaneIndex = 0;
    [SerializeField] LaneSegment endLane;
    [SerializeField] int endLaneIndex = 0;

    [Header("Car Detection")]
    [SerializeField] Transform detectTransform;
    [SerializeField, Min(0f)] float detectDistance = 6f;
    [SerializeField] LayerMask detectLayer;

    Rigidbody rb;

    List<LaneEdge> lanePath;
    float currentSpeed = 0f;
    float laneProgress = 0f;
    int currentIndex = 0;
    bool isNextLaneClosed = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Start()
    {
        LaneEdge startEdge = startLane.lanes[startLaneIndex];
        LaneEdge endEdge = endLane.lanes[endLaneIndex];
        lanePath = LaneEdge.BFS(startEdge, endEdge);

        if (lanePath == null || lanePath.Count == 0 || lanePath.Exists(edge => edge == null || edge.length <= 0f))
        {
            Debug.LogError(
                $"[{name}] Pathfinding failed: invalid route from {startLane.name}[{startLaneIndex}] to {endLane.name}[{endLaneIndex}].",
                this
            );
            enabled = false;
        }
    }

    void FixedUpdate()
    {
        if (currentIndex >= lanePath.Count) return;
        isNextLaneClosed = currentIndex + 1 < lanePath.Count && lanePath[currentIndex + 1].isClosed;
        FollowPath();
    }

    float GetTargetSpeed(float laneLength)
    {
        if (lanePath[currentIndex].isClosed)
            return 0f;

        float stoppingDistance = float.PositiveInfinity;

        // Closed lane ahead
        if (isNextLaneClosed)
        {
            float distanceToLaneEnd = (1f - laneProgress) * laneLength;
            stoppingDistance = Mathf.Max(0f, distanceToLaneEnd - brakingDistance);
        }

        // Vehicle ahead
        if (detectTransform != null && Physics.SphereCast(
                detectTransform.position,
                0.5f,
                detectTransform.forward,
                out RaycastHit hit,
                detectDistance,
                detectLayer,
                QueryTriggerInteraction.Ignore
            ))
        {
            if (hit.rigidbody != null && hit.rigidbody != rb)
            {
                float carStoppingDistance = Mathf.Max(0f, hit.distance - brakingDistance);
                stoppingDistance = Mathf.Min(stoppingDistance, carStoppingDistance);
            }
        }

        if (float.IsPositiveInfinity(stoppingDistance))
            return maxSpeed;

        float safeStopSpeed = Mathf.Sqrt(2f * deceleration * stoppingDistance / brakingSafetyFactor);
        return Mathf.Min(maxSpeed, safeStopSpeed);
    }

    void FollowPath()
    {
        if (currentIndex >= lanePath.Count)
            return;

        float laneLength = lanePath[currentIndex].length;
        float targetSpeed = GetTargetSpeed(laneLength);

        float speedRate = targetSpeed < currentSpeed ? deceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedRate * Time.fixedDeltaTime);

        float stepDistance = currentSpeed * Time.fixedDeltaTime;

        // Stop cleanly at the braking buffer before a closed next lane
        if (isNextLaneClosed)
        {
            float distanceToLaneEnd = (1f - laneProgress) * laneLength;
            float distanceToStopPoint = distanceToLaneEnd - brakingDistance;

            if (distanceToStopPoint > 0f && stepDistance >= distanceToStopPoint)
            {
                laneProgress += distanceToStopPoint / laneLength;
                currentSpeed = 0f;
                MoveAlongLane();
                return;
            }
        }

        laneProgress += stepDistance / laneLength;

        while (laneProgress >= 1f)
        {
            float overflowDistance = (laneProgress - 1f) * laneLength;

            if (currentIndex + 1 >= lanePath.Count || lanePath[currentIndex + 1].isClosed)
            {
                laneProgress = 1f;
                currentSpeed = 0f;
                MoveAlongLane();

                if (currentIndex + 1 >= lanePath.Count)
                    currentIndex++;

                return;
            }

            currentIndex++;
            laneLength = lanePath[currentIndex].length;
            laneProgress = overflowDistance / laneLength;
        }

        MoveAlongLane();
    }

    void MoveAlongLane()
    {
        if (currentIndex >= lanePath.Count)
            return;

        LaneEdge currentLane = lanePath[currentIndex];
        rb.MovePosition(currentLane.GetPosition(laneProgress));

        Vector3 tangent = currentLane.GetTangent(laneProgress);
        if (tangent.sqrMagnitude > 0.0001f)
        {
            var targetRotation = Quaternion.LookRotation(tangent, Vector3.up);
            rb.MoveRotation(targetRotation);
        }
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

        // Detection distance
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(origin, origin + direction * detectDistance);
        Gizmos.DrawWireSphere(origin + direction * detectDistance, 0.15f);
    }
#endif
}
