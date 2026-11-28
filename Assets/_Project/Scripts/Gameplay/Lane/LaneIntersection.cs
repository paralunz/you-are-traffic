using System.Collections.Generic;
using UnityEngine;

public class LaneIntersection : MonoBehaviour
{
    const int ConflictSamples = 32;

    [Tooltip("Two routes conflict if their splines pass closer than this.")]
    [SerializeField, Min(0f)] float conflictDistance = 2.2f;
    [Tooltip("Layers checked for cars blocking an exit.")]
    [SerializeField] LayerMask carLayer;
    [SerializeField, Min(0f)] float maxWaitTime = 8f;

    readonly Dictionary<CarController, (LaneEdge lane, LaneEdge exit)> holders = new();
    readonly List<(CarController car, LaneEdge lane, float since)> queue = new();

    readonly Dictionary<LaneEdge, Vector3[]> sampleCache = new();
    readonly Dictionary<(LaneEdge, LaneEdge), bool> conflictCache = new();

    static readonly Collider[] overlaps = new Collider[16];

    public bool TryReserve(CarController car, LaneEdge lane, LaneEdge exit)
    {
        if (holders.ContainsKey(car)) return true;

        // A car that can't get all the way through must not hold a place in the queue
        bool isBlocked = lane.isClosed ||
            (exit != null && (exit.isClosed || !IsExitClear(car, exit)));

        if (isBlocked)
        {
            Release(car);
            return false;
        }

        int place = IndexInQueue(car);
        if (place < 0)
        {
            place = queue.Count;
            queue.Add((car, lane, Time.time));
        }

        foreach ((LaneEdge held, LaneEdge _) in holders.Values)
            if (Conflicts(lane, held)) return false;

        // Earlier cars only get priority once they've waited too long
        for (int i = 0; i < place; i++)
        {
            bool isOverdue = Time.time - queue[i].since >= maxWaitTime;
            if (isOverdue && Conflicts(lane, queue[i].lane)) return false;
        }

        queue.RemoveAt(place);
        holders.Add(car, (lane, exit));
        return true;
    }

    public void Release(CarController car)
    {
        holders.Remove(car);

        int place = IndexInQueue(car);
        if (place >= 0) queue.RemoveAt(place);
    }

    int IndexInQueue(CarController car)
    {
        for (int i = 0; i < queue.Count; i++)
            if (queue[i].car == car) return i;

        return -1;
    }

    // Sweeps the car's spawn box along the start of the exit lane
    bool IsExitClear(CarController car, LaneEdge exit)
    {
        float promised = 0f;
        foreach (var holder in holders)
            if (holder.Value.exit == exit) promised += holder.Key.QueueSpacing;


        Vector3 halfExtents = car.SpawnBoxSize * 0.5f;
        float step = Mathf.Max(car.SpawnBoxSize.z, 0.1f);
        float end = car.ExitDistance + promised;
        if (promised > 0f && end + halfExtents.z > exit.length) return false;
        for (float d = halfExtents.z; ; d += step)
        {
            float t = Mathf.Clamp01(Mathf.Min(d, end) / exit.length);

            Vector3 tangent = exit.GetTangent(t);
            Quaternion rotation = tangent.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(tangent, Vector3.up)
                : Quaternion.identity;
            Vector3 center = exit.GetPosition(t) + rotation * car.SpawnBoxCenter;

            int count = Physics.OverlapBoxNonAlloc(
                center, halfExtents, overlaps, rotation, carLayer,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Rigidbody body = overlaps[i].attachedRigidbody;
                if (body != null
                    && body.TryGetComponent(out CarController other)
                    && (other == car || holders.ContainsKey(other)))
                    continue;

                return false;
            }

            if (d >= end) return true;
        }
    }

    bool Conflicts(LaneEdge a, LaneEdge b)
    {
        if (a == b) return false;
        if (conflictCache.TryGetValue((a, b), out bool cached)) return cached;

        Vector3[] pointsA = GetSamples(a);
        Vector3[] pointsB = GetSamples(b);
        float distanceSqr = conflictDistance * conflictDistance;
        bool conflicts = false;

        for (int i = 0; i < pointsA.Length && !conflicts; i++)
            for (int j = 0; j < pointsB.Length; j++)
            {
                if ((pointsA[i] - pointsB[j]).sqrMagnitude < distanceSqr)
                {
                    conflicts = true;
                    break;
                }
            }

        conflictCache[(a, b)] = conflicts;
        conflictCache[(b, a)] = conflicts;
        return conflicts;
    }

    Vector3[] GetSamples(LaneEdge lane)
    {
        if (sampleCache.TryGetValue(lane, out Vector3[] points)) return points;

        points = new Vector3[ConflictSamples + 1];
        for (int i = 0; i <= ConflictSamples; i++)
            points[i] = lane.GetPosition(i / (float)ConflictSamples);

        sampleCache[lane] = points;
        return points;
    }

#if UNITY_EDITOR
    // Clear cached results so conflictDistance can be tuned in Play mode
    void OnValidate() => conflictCache.Clear();
#endif
}
