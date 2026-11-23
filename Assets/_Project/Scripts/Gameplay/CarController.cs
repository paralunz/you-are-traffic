using UnityEngine;
using System.Linq;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Car Specs")]
    [SerializeField] float speed;

    [Header("Starting Lane")]
    [SerializeField] LaneSegment startLane;
    [SerializeField] long startLaneIndex;

    Rigidbody rb;
    LaneEdge currentEdge;
    LaneEdge nextEdge;

    float distanceTraveled;

    void Awake()
    {
        Debug.Assert(startLane != null, $"{name}: startLane reference is missing!", this);
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        currentEdge = startLane.Edges[0];
        nextEdge = currentEdge?.NextEdges.FirstOrDefault();
    }

    void FixedUpdate()
    {
        if (currentEdge == null) return;

        distanceTraveled += speed * Time.fixedDeltaTime / currentEdge.Length;
        MoveAlongLane();

        if (distanceTraveled >= 1f)
        {
            distanceTraveled -= 1f;
            currentEdge = nextEdge;
            nextEdge = nextEdge?.NextEdges.FirstOrDefault();
        }
    }

    void MoveAlongLane()
    {
        if (currentEdge == null) return;

        rb.MovePosition(currentEdge.GetPosition(distanceTraveled));

        Vector3 tangent = currentEdge.GetTangent(distanceTraveled);
        if (tangent.sqrMagnitude > 0.0001f)
        {
            var rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            rb.MoveRotation(rotation);
        }
    }
}
