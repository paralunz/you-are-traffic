using UnityEngine;
using UnityEngine.Experimental.AI;
using UnityEngine.Splines;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [SerializeField] SplineContainer[] paths;
    [SerializeField] float speed = 5f;

    Rigidbody rb;
    float currentTime = 0f;
    long currentIndex = 0;
    float currentPathLength = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        currentPathLength = paths[currentIndex].CalculateLength();
    }

    void FixedUpdate()
    {
        if (currentTime < 1)
        {
            currentTime += speed * Time.fixedDeltaTime / currentPathLength;
            MoveAlongPath();
        }
        else
        {
            float overshootMeters = (currentTime - 1f) * currentPathLength;
            currentIndex = (currentIndex + 1) % paths.Length;
            currentPathLength = paths[currentIndex].CalculateLength();
            currentTime = overshootMeters / currentPathLength;
        }
    }

    void MoveAlongPath()
    {
        Vector3 position = paths[currentIndex].EvaluatePosition(currentTime);
        rb.MovePosition(position);

        Vector3 forwardDirection = paths[currentIndex].EvaluateTangent(currentTime);
        Quaternion rotation = Quaternion.LookRotation(forwardDirection);
        rb.MoveRotation(rotation);
    }
}
