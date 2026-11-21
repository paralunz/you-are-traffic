using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [SerializeField] Renderer focalPoint;

    [Header("Zoom Settings")]
    [SerializeField, Min(0f)] private float zoomStep = 1f;
    [SerializeField, Min(0.01f)] private float zoomMin = 1f;
    [SerializeField, Min(0.01f)] private float zoomMax = 25f;
    [SerializeField] private float zoomSnappiness = 20f; // Higher = snappier (15 to 30 is ideal)

    Camera cam;
    InputAction scrollAction;

    private float targetZoom;

    void Awake()
    {
        if (focalPoint == null)
        {
            Debug.LogError($"{name}: 'focalPoint' is missing. Disabling component.");
            enabled = false;
            return;
        }

        cam = GetComponent<Camera>();
        cam.orthographic = true;

        scrollAction = InputSystem.actions.FindAction("ScrollWheel");
    }

    void OnEnable()
    {
        scrollAction.performed += OnScrollPerformed;
    }

    void OnDisable()
    {
        scrollAction.performed -= OnScrollPerformed;
    }

    private void OnScrollPerformed(InputAction.CallbackContext context)
    {
        Vector2 rawScroll = context.ReadValue<Vector2>();
        if (Mathf.Abs(rawScroll.y) < 0.5f || Mathf.Abs(rawScroll.y) <= Mathf.Abs(rawScroll.x)) return;

        float step = Mathf.Sign(rawScroll.y);
        targetZoom = Mathf.Clamp(targetZoom - (step * zoomStep), zoomMin, zoomMax);
    }

    void Start()
    {
        float distance = focalPoint.bounds.extents.magnitude + cam.nearClipPlane + 1.0f;
        transform.position = focalPoint.bounds.center - (transform.forward * distance);
        targetZoom = cam.orthographicSize;
    }

    void AnimateZoom()
    {
        cam.orthographicSize = Mathf.Lerp(
                cam.orthographicSize,
                targetZoom,
                1f - Mathf.Exp(-zoomSnappiness * Time.unscaledDeltaTime)
            );
    }

    void Update()
    {
        AnimateZoom();
    }
}
