using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(AudioSource))]
public class CrashManager : MonoBehaviour
{
    public static CrashManager Instance { get; private set; }

    [Header("Effects")]
    [SerializeField] GameObject explosionPrefab;

    [Header("Audio")]
    [SerializeField] AudioClip[] crashSfxClips;
    [SerializeField, Range(0f, 1f)] float sfxVolume = 1f;

    AudioSource audioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void TryHandleCrash(Vector3 position)
    {
        if (Instance != null)
        {
            Instance.HandleCrash(position);
            return;
        }

        Debug.LogWarning("[CrashManager] No active CrashManager instance found.");
    }

    public void HandleCrash(Vector3 position)
    {
        SpawnExplosion(position);
        PlayRandomCrashSfx();
    }

    void SpawnExplosion(Vector3 position)
    {
        if (explosionPrefab == null)
            return;

        GameObject explosion = Instantiate(explosionPrefab, position, Quaternion.identity);
        ParticleSystem[] systems = explosion.GetComponentsInChildren<ParticleSystem>(true);

        if (systems.Length == 1 && systems[0].gameObject == explosion)
        {
            ParticleSystem.MainModule main = systems[0].main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            if (!systems[0].isPlaying)
                systems[0].Play();
            return;
        }

        float maxLifetime = 0f;
        for (int i = 0; i < systems.Length; i++)
        {
            ParticleSystem ps = systems[i];
            if (!ps.isPlaying)
                ps.Play();

            ParticleSystem.MainModule main = ps.main;
            float duration = main.duration + main.startDelay.constantMax + main.startLifetime.constantMax;
            if (duration > maxLifetime)
                maxLifetime = duration;
        }

        Destroy(explosion, maxLifetime > 0f ? maxLifetime + 0.1f : 2f);
    }

    void PlayRandomCrashSfx()
    {
        if (audioSource == null || crashSfxClips == null || crashSfxClips.Length == 0)
            return;

        AudioClip clip = GetRandomValidClip();
        if (clip != null)
            audioSource.PlayOneShot(clip, sfxVolume);
    }

    AudioClip GetRandomValidClip()
    {
        int validCount = 0;
        for (int i = 0; i < crashSfxClips.Length; i++)
        {
            if (crashSfxClips[i] != null)
                validCount++;
        }

        if (validCount == 0)
            return null;

        int targetIndex = Random.Range(0, validCount);
        for (int i = 0; i < crashSfxClips.Length; i++)
        {
            if (crashSfxClips[i] == null)
                continue;

            if (targetIndex == 0)
                return crashSfxClips[i];

            targetIndex--;
        }

        return null;
    }

#if UNITY_EDITOR
    void Reset()
    {
        explosionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Effects/Explosion.prefab");

        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/SFX" });
        var clips = new List<AudioClip>(guids.Length);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (path.IndexOf("crash", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
                clips.Add(clip);
        }

        crashSfxClips = clips.ToArray();
    }
#endif
}
