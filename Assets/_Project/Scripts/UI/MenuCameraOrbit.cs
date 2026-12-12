using UnityEngine;

public class MenuCameraOrbit : MonoBehaviour
{
    [SerializeField] Vector3 pivot = Vector3.zero;
    [SerializeField] float orbitSpeed = 8f;

    float radius;
    float height;
    float angleRadians;

    void Start()
    {
        Vector3 offset = transform.position - pivot;
        height = offset.y;
        radius = new Vector2(offset.x, offset.z).magnitude;
        angleRadians = Mathf.Atan2(offset.z, offset.x);
        transform.LookAt(pivot);
    }

    void Update()
    {
        angleRadians += orbitSpeed * Mathf.Deg2Rad * Time.unscaledDeltaTime;

        Vector3 position = pivot + new Vector3(
            Mathf.Cos(angleRadians) * radius,
            height,
            Mathf.Sin(angleRadians) * radius);

        transform.position = position;
        transform.LookAt(pivot);
    }
}
