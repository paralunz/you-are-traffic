using UnityEngine;

/// Put this on the emote child object (the one with the Animator and the SpriteRenderer).
/// It plays the animator state matching the car's mood and keeps the emote facing the camera.
[RequireComponent(typeof(Animator))]
public class CarEmote : MonoBehaviour
{
    [Header("Animator state names")]
    [SerializeField] string calmState = "Hidden";
    [SerializeField] string annoyedState = "Annoyed";
    [SerializeField] string angryState = "Angry";

    [Header("Billboard")]
    [SerializeField] bool faceCamera = true;

    [Header("Audio")]
    [SerializeField] AudioClip annoyedSfx;
    [SerializeField] AudioClip angrySfx;
    [SerializeField, Range(0f, 1f)] float sfxVolume = 1f;

    Camera cam;
    Animator animator;
    CarController car;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (car == null) car = GetComponentInParent<CarController>();
        cam = Camera.main;
    }

    void OnEnable()
    {
        if (car == null) return;
        car.Annoyed += OnAnnoyed;
        car.Angered += OnAngered;
        car.Calmed += OnCalmed;
        Play(calmState);
    }

    void OnDisable()
    {
        if (car == null) return;
        car.Annoyed -= OnAnnoyed;
        car.Angered -= OnAngered;
        car.Calmed -= OnCalmed;
    }

    void LateUpdate()
    {
        if (!faceCamera) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // Match the camera's rotation so the sprite is always flat to the screen
        // (looks better than LookAt, which skews it toward the camera position).
        transform.rotation = cam.transform.rotation;
    }

    void OnAnnoyed(CarController _)
    {
        Play(annoyedState);
        UIAudioPlayer.Play(annoyedSfx, sfxVolume);
    }

    void OnAngered(CarController _)
    {
        Play(angryState);
        UIAudioPlayer.Play(angrySfx, sfxVolume);
    }

    void OnCalmed(CarController _) => Play(calmState);

    void Play(string state) => animator.Play(state, 0, 0f);
}
