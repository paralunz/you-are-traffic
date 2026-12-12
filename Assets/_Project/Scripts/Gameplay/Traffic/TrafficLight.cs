using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TrafficLight : MonoBehaviour
{
    enum TrafficState { Stop, Caution, Go }

    [SerializeField] Renderer indicatorRenderer;
    [SerializeField] Material redIndicator;
    [SerializeField] Material yellowIndicator;
    [SerializeField] Material greenIndicator;
    [SerializeField] LaneSegment managedLane;
    [SerializeField] float switchDelay = 3f;
    [SerializeField] TrafficLight mirror;
    [SerializeField] AudioClip switchSfx;
    [SerializeField, Range(0f, 1f)] float switchSfxVolume = 1f;

    Camera cam;
    TrafficState currentState = TrafficState.Go;
    Coroutine switchRoutine;
    WaitForSeconds switchWait;
    float cachedSwitchDelay = -1f;
    readonly RaycastHit[] hitResults = new RaycastHit[16];

    static bool IsInputBlocked =>
        GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing;

    void Awake()
    {
        cam = Camera.main;
        CacheSwitchWait();
    }

    void CacheSwitchWait()
    {
        if (switchWait == null || !Mathf.Approximately(cachedSwitchDelay, switchDelay))
        {
            cachedSwitchDelay = switchDelay;
            switchWait = new WaitForSeconds(switchDelay);
        }
    }

    void Start()
    {
        bool isSegmentClosed = false;
        if (managedLane != null)
        {
            foreach (LaneEdge lane in managedLane.Lanes)
            {
                if (lane.IsClosed)
                {
                    isSegmentClosed = true;
                    break;
                }
            }
        }

        currentState = isSegmentClosed ? TrafficState.Stop : TrafficState.Go;
        UpdateIndicatorMaterial();
    }

    void OnDisable()
    {
        StopSwitchRoutine();
    }

    void Update()
    {
        if (IsInputBlocked)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasReleasedThisFrame)
            return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        int hitCount = Physics.RaycastNonAlloc(ray, hitResults);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = hitResults[i].collider;
            if (col != null && col.transform.IsChildOf(transform))
            {
                TriggerStateSwitch(propagateToMirror: true);
                break;
            }
        }
    }

    public void TriggerStateSwitch(bool propagateToMirror = true)
    {
        if (currentState == TrafficState.Caution)
            return;

        if (propagateToMirror && switchSfx != null)
            UIAudioPlayer.Play(switchSfx, switchSfxVolume);

        StopSwitchRoutine();
        switchRoutine = StartCoroutine(SwitchState(currentState));

        if (propagateToMirror && mirror != null)
        {
            mirror.TriggerStateSwitch(propagateToMirror: false);
        }
    }

    void StopSwitchRoutine()
    {
        if (switchRoutine != null)
        {
            StopCoroutine(switchRoutine);
            switchRoutine = null;
        }
    }

    IEnumerator SwitchState(TrafficState startState)
    {
        currentState = TrafficState.Caution;
        if (startState == TrafficState.Go && managedLane != null)
            managedLane.SetLanesClosed(true);
        UpdateIndicatorMaterial();

        CacheSwitchWait();
        yield return switchWait;

        if (startState == TrafficState.Go)
            currentState = TrafficState.Stop;
        else
        {
            currentState = TrafficState.Go;
            if (managedLane != null)
                managedLane.SetLanesClosed(false);
        }

        UpdateIndicatorMaterial();
        switchRoutine = null;
    }

    void UpdateIndicatorMaterial()
    {
        if (indicatorRenderer == null)
            return;

        indicatorRenderer.sharedMaterial = currentState switch
        {
            TrafficState.Stop => redIndicator,
            TrafficState.Caution => yellowIndicator,
            TrafficState.Go => greenIndicator,
            _ => redIndicator,
        };
    }
}
