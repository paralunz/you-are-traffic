using UnityEngine;
using UnityEngine.EventSystems;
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
    bool isDragging;
    float pendingScrollSteps;

    static bool IsInputBlocked =>
        GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing;

    static bool IsPointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;

        if (InputSystem.actions != null)
        {
            scrollAction = InputSystem.actions.FindAction("ScrollWheel");
            clickAction = InputSystem.actions.FindAction("Click");
        }
    }

    void OnEnable()
    {
        if (scrollAction != null)
            scrollAction.performed += OnScroll;

        if (clickAction != null)
            clickAction.Enable();
    }

    void OnDisable()
    {
        if (scrollAction != null)
            scrollAction.performed -= OnScroll;

        if (clickAction != null)
            clickAction.Disable();
    }

    void OnScroll(InputAction.CallbackContext context)
    {
        if (IsInputBlocked) return;

        Vector2 rawScroll = context.ReadValue<Vector2>();
        if (Mathf.Abs(rawScroll.y) < 0.5f || Mathf.Abs(rawScroll.y) <= Mathf.Abs(rawScroll.x)) return;

        pendingScrollSteps += Mathf.Sign(rawScroll.y);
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

    void DragCamera(bool pointerOverUI)
    {
        if (IsInputBlocked || clickAction == null || Pointer.current == null)
        {
            isDragging = false;
            return;
        }

        if (!clickAction.IsPressed())
        {
            isDragging = false;
            return;
        }

        if (!isDragging)
        {
            if (pointerOverUI)
                return;
            isDragging = true;
        }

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
        if (IsInputBlocked)
        {
            isDragging = false;
            pendingScrollSteps = 0f;
            return;
        }

        bool pointerOverUI = IsPointerOverUI();

        if (pendingScrollSteps != 0f)
        {
            if (!pointerOverUI)
                targetZoom = Mathf.Clamp(targetZoom - (pendingScrollSteps * zoomStep), zoomMin, zoomMax);

            pendingScrollSteps = 0f;
        }

        AnimateZoom();
        DragCamera(pointerOverUI);
    }
}
