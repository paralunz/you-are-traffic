using UnityEngine;
using UnityEngine.UI;

public class UIPanelSfx : MonoBehaviour
{
    [Header("Default Button SFX")]
    [SerializeField] AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] float clickVolume = 1f;

    [Header("Switch Button Overrides")]
    [SerializeField] AudioClip switchClickClip;
    [SerializeField] Button[] switchClickButtons;

    void Awake()
    {
        BindButtons();
    }

    public void BindButtons()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
                continue;

            AudioClip resolvedClickClip = IsSwitchButton(button) && switchClickClip != null
                ? switchClickClip
                : clickClip;

            UIButtonSfx buttonSfx = button.GetComponent<UIButtonSfx>();
            if (buttonSfx == null)
                buttonSfx = button.gameObject.AddComponent<UIButtonSfx>();

            buttonSfx.Configure(resolvedClickClip, clickVolume);
        }
    }

    bool IsSwitchButton(Button button)
    {
        if (switchClickButtons == null || button == null)
            return false;

        for (int i = 0; i < switchClickButtons.Length; i++)
        {
            if (switchClickButtons[i] == button)
                return true;
        }

        return false;
    }
}
