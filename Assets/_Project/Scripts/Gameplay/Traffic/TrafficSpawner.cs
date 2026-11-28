using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrafficSpawner : MonoBehaviour
{
    [Header("Spawning")]
    [SerializeField, Min(0.1f)] float spawnInterval = 2f;
    [SerializeField, Min(1)] int spawnAttempts = 10;
    [SerializeField] LayerMask carLayer = 0;
    [SerializeField] List<CarController> carPrefabs = new();

    [Header("Lanes")]
    [SerializeField] List<LaneSegment> startLanes = new();
    [SerializeField] List<LaneSegment> endLanes = new();

    CarController pendingPrefab;

    void Awake()
    {
        if (carPrefabs == null || carPrefabs.Count == 0 || carPrefabs.Exists(car => car == null))
        {
            Debug.LogError($"[{name}] Car Prefabs is empty or has a missing entry.", this);
            enabled = false;
        }
    }

    void Start()
    {
        bool isValid = ValidateLanes(startLanes, "Start Lanes");
        isValid &= ValidateLanes(endLanes, "End Lanes");

        if (!isValid)
        {
            enabled = false;
            return;
        }

        StartCoroutine(SpawnLoop());
    }

    void OnEnable()
    {
        CarController.OnFinishedPath += HandleFinishedPath;
    }

    void OnDisable()
    {
        CarController.OnFinishedPath -= HandleFinishedPath;
    }

    bool ValidateLanes(List<LaneSegment> segments, string listName)
    {
        bool isValid = segments != null && segments.Count > 0 &&
            !segments.Exists(segment => segment == null || segment.lanes == null || segment.lanes.Count == 0);

        if (!isValid)
            Debug.LogError($"[{name}] {listName} is empty, or has a missing or laneless entry.", this);

        return isValid;
    }

    IEnumerator SpawnLoop()
    {
        var retryWait = new WaitForSeconds(0.25f);
        while (true)
        {
            bool spawned = false;
            for (int attempt = 0; attempt < spawnAttempts; ++attempt)
            {
                if (TrySpawnCar())
                {
                    spawned = true;
                    break;
                }
            }

            if (spawned)
                yield return new WaitForSeconds(spawnInterval);
            else
                yield return retryWait;
        }
    }

    bool TrySpawnCar()
    {
        if (pendingPrefab == null)
            pendingPrefab = carPrefabs[Random.Range(0, carPrefabs.Count)];

        LaneSegment startLane = startLanes[Random.Range(0, startLanes.Count)];
        LaneSegment endLane = endLanes[Random.Range(0, endLanes.Count)];
        int startIndex = Random.Range(0, startLane.lanes.Count);
        int endIndex = Random.Range(0, endLane.lanes.Count);

        LaneEdge startEdge = startLane.lanes[startIndex];
        LaneEdge endEdge = endLane.lanes[endIndex];
        if (startEdge.laneDirection != endEdge.laneDirection) return false;

        Vector3 spawnPosition = startEdge.StartPosition;
        Vector3 tangent = startEdge.GetTangent(0f);
        Quaternion spawnRotation = tangent.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(tangent, Vector3.up)
            : Quaternion.identity;

        if (!IsSpawnClear(pendingPrefab, spawnPosition, spawnRotation))
            return false;

        CarController car = Instantiate(pendingPrefab, spawnPosition, spawnRotation);
        car.SetRoute(startLane, endLane, startIndex, endIndex);
        if (!car.enabled) // SetRoute calls BuildPath, and if that fails, car.enabled is still set to false
        {
            Destroy(car.gameObject);
            return false;
        }

        pendingPrefab = null;
        return true;
    }

    bool IsSpawnClear(CarController prefab, Vector3 position, Quaternion rotation)
    {
        return !Physics.CheckBox(
            position + rotation * prefab.SpawnBoxCenter,
            prefab.SpawnBoxSize * 0.5f,
            rotation,
            carLayer,
            QueryTriggerInteraction.Ignore);
    }

    void HandleFinishedPath(CarController car)
    {
        if (car != null)
            Destroy(car.gameObject);
    }
}
