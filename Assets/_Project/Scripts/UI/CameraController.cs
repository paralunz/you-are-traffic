using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Zoom Settings")]
    [SerializeField] float startingDistance = 50f;
    [SerializeField, Min(0f)] float zoomStep = 1f;
    [SerializeField, Min(0.01f)] float zoomMin = 1f;
    [SerializeField, Min(0.01f)] float zoomMax = 25f;
    [SerializeField] float zoomSnappiness = 20f; // Higher = snappier (15 to 30 is ideal)

    [Header("Drag Settings")]
    [SerializeField] float dragSpeed = 0.02f;
    [SerializeField] float dragSmoothing = 15f;
    [SerializeField] bool invertDrag = true;

    Camera cam;
    InputAction scrollAction;
    InputAction clickAction;

    float targetZoom;
    Vector3 targetPosition;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;

        scrollAction = InputSystem.actions.FindAction("ScrollWheel");
        clickAction = InputSystem.actions.FindAction("Click");
    }

    void OnEnable()
    {
        scrollAction.performed += OnScroll;
        clickAction.Enable();
    }

    void OnDisable()
    {
        scrollAction.performed -= OnScroll;
        clickAction.Disable();
    }

    void OnScroll(InputAction.CallbackContext context)
    {
        Vector2 rawScroll = context.ReadValue<Vector2>();
        if (Mathf.Abs(rawScroll.y) < 0.5f || Mathf.Abs(rawScroll.y) <= Mathf.Abs(rawScroll.x)) return;

        float step = Mathf.Sign(rawScroll.y);
        targetZoom = Mathf.Clamp(targetZoom - (step * zoomStep), zoomMin, zoomMax);
    }

    void Start()
    {
        transform.position = Vector3.zero - (transform.forward * startingDistance); // Center our camera on our target
        targetZoom = cam.orthographicSize;
        targetPosition = transform.position;
    }

    void AnimateZoom()
    {
        cam.orthographicSize = Mathf.Lerp(
                cam.orthographicSize,
                targetZoom,
                1f - Mathf.Exp(-zoomSnappiness * Time.unscaledDeltaTime)
            );
    }

    void DragCamera()
    {
        if (!clickAction.IsPressed() || Pointer.current == null) return;

        Vector2 delta = Pointer.current.delta.ReadValue();
        float direction = invertDrag ? -1f : 1f;

        Vector3 right = cam.transform.right;
        Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

        float zoomFactor = cam.orthographicSize;

        Vector3 move = (right * delta.x + forward * delta.y) * (direction * dragSpeed * zoomFactor);
        targetPosition += move;

        transform.position = Vector3.Lerp(transform.position, targetPosition, dragSmoothing * Time.deltaTime);
    }

    void Update()
    {
        AnimateZoom();
        DragCamera();
    }
}
