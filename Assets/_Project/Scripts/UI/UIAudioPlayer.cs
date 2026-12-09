using UnityEngine;

public class UIAudioPlayer : MonoBehaviour
{
    static UIAudioPlayer instance;
    AudioSource audioSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
    }

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || !Application.isPlaying)
            return;

        UIAudioPlayer player = GetOrCreate();
        if (player == null || player.audioSource == null)
            return;

        player.audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    static UIAudioPlayer GetOrCreate()
    {
        if (instance != null)
            return instance;

        GameObject playerObject = new GameObject("UIAudioPlayer");
        instance = playerObject.AddComponent<UIAudioPlayer>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureAudioSource();
    }

    void EnsureAudioSource()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.ignoreListenerPause = true;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
