using UnityEngine;
using UnityEngine.UI;

public class UIButtonSfx : MonoBehaviour
{
    [SerializeField] AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] float clickVolume = 1f;

    Button button;
    bool isListening;

    void Awake()
    {
        BindButton();
    }

    public void Configure(
        AudioClip defaultClickClip,
        float defaultClickVolume = 1f,
        bool overrideExisting = false)
    {
        if (overrideExisting || clickClip == null)
        {
            clickClip = defaultClickClip;
            clickVolume = Mathf.Clamp01(defaultClickVolume);
        }

        BindButton();
    }

    void BindButton()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button != null && !isListening)
        {
            button.onClick.AddListener(HandleClick);
            isListening = true;
        }
    }

    void HandleClick()
    {
        if (!enabled)
            return;

        UIAudioPlayer.Play(clickClip, clickVolume);
    }

    void OnDestroy()
    {
        if (button != null && isListening)
        {
            button.onClick.RemoveListener(HandleClick);
            isListening = false;
        }
    }
}
