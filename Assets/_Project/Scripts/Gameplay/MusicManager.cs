using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    private AudioSource _audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _audioSource = GetComponent<AudioSource>();
        _audioSource.loop = true;

        if (!_audioSource.isPlaying && _audioSource.clip != null)
        {
            _audioSource.Play();
        }
    }

    public void ChangeTrack(AudioClip newClip, bool restartIfSame = false)
    {
        if (newClip == null) return;

        if (_audioSource.clip == newClip && _audioSource.isPlaying && !restartIfSame)
            return;

        _audioSource.clip = newClip;
        _audioSource.Play();
    }
}
