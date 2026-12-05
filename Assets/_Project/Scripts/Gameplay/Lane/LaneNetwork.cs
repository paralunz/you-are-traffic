using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-10)]
public class LaneNetwork : MonoBehaviour
{
    public List<LaneEdge> AllEdges { get; } = new();

    [SerializeField, Min(0f)] float snapThreshold = 0.1f;

    void Start()
    {
        LaneSegment[] segments = FindObjectsByType<LaneSegment>();
        foreach (LaneSegment segment in segments)
        {
            AllEdges.AddRange(segment.Lanes);
        }

        ConnectEdges();
    }

    void ConnectEdges()
    {
        int count = AllEdges.Count;
        if (count == 0) return;

        // Cache start/end points once instead of re-evaluating splines inside loops
        var startPositions = new Vector3[count];
        var endPositions = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            startPositions[i] = AllEdges[i].GetPosition(0f);
            endPositions[i] = AllEdges[i].GetPosition(1f);
        }

        // Bucket edge start positions into a 3D grid for O(N) neighbor lookup
        float cellSize = Mathf.Max(snapThreshold, 0.01f);
        float snapThresholdSqr = snapThreshold * snapThreshold;
        Dictionary<Vector3Int, List<int>> startGrid = new(count);

        for (int i = 0; i < count; i++)
        {
            Vector3Int cell = GetCell(startPositions[i], cellSize);
            if (!startGrid.TryGetValue(cell, out List<int> bucket))
            {
                bucket = new List<int>();
                startGrid[cell] = bucket;
            }
            bucket.Add(i);
        }

        // Only check edges starting in the same or adjacent grid cells
        for (int a = 0; a < count; a++)
        {
            Vector3 endPos = endPositions[a];
            Vector3Int centerCell = GetCell(endPos, cellSize);

            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector3Int neighborCell = centerCell + new Vector3Int(x, y, z);
                        if (!startGrid.TryGetValue(neighborCell, out List<int> bucket))
                            continue;

                        foreach (int b in bucket)
                        {
                            if (a == b) continue;

                            if ((endPos - startPositions[b]).sqrMagnitude <= snapThresholdSqr)
                            {
                                AllEdges[a].NextEdges.Add(AllEdges[b]);
                            }
                        }
                    }
        }
    }

    static Vector3Int GetCell(Vector3 position, float cellSize) => new(
        Mathf.FloorToInt(position.x / cellSize),
        Mathf.FloorToInt(position.y / cellSize),
        Mathf.FloorToInt(position.z / cellSize)
    );
}
