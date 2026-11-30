using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudDisplayController : MonoBehaviour
{
    [Header("Score, Level & Timer")]
    public TMP_Text scoreText;
    public TMP_Text levelText;
    public TMP_Text timerText;

    [Header("Light State")]
    public TMP_Text lightStateText;
    public Image lightStateBadge;
    public Image redLampImage;
    public Image yellowLampImage;
    public Image greenLampImage;

    [Header("Happiness")]
    public TMP_Text laneHappinessText;
    public Slider laneHappinessSlider;
    public TMP_Text pedestrianHappinessText;
    public Slider pedestrianHappinessSlider;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverReasonText;

    [Header("Preview Values (Test in Play Mode)")]
    [Range(0, 100)] public float Happiness = 100f;
    [Range(0, 100)] public float Crosswalk = 100f;
    public int previewScore = 0;
    public int previewLevel = 1;
    public float previewTimerSeconds = 60f;
    public string previewLightState = "RED";

    private static readonly Color RedActive = new Color(1.00f, 0.24f, 0.24f, 1.00f);
    private static readonly Color YellowActive = new Color(1.00f, 0.82f, 0.15f, 1.00f);
    private static readonly Color GreenActive = new Color(0.20f, 0.88f, 0.42f, 1.00f);
    private static readonly Color LampDim = new Color(0.36f, 0.38f, 0.42f, 1.00f);

    private void Update()
    {
        UpdateScore(previewScore);
        UpdateLevel(previewLevel);
        UpdateTimer(previewTimerSeconds);
        UpdateLaneHappiness(Happiness);
        UpdatePedestrianHappiness(Crosswalk);
        SetLightState(previewLightState, Color.white);
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = $"Score\n{score}";
    }

    public void UpdateLevel(int level)
    {
        if (levelText != null)
            levelText.text = $"Level\n{level}";
    }

    public void UpdateTimer(float seconds)
    {
        int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (timerText != null)
            timerText.text = $"Time Left\n{wholeSeconds}s";
    }

    public void UpdateLaneHappiness(float happiness)
    {
        float clamped = Mathf.Clamp(happiness, 0f, 100f);
        if (laneHappinessText != null)
            laneHappinessText.text = $"Happiness: {Mathf.RoundToInt(clamped)}%";
        if (laneHappinessSlider != null)
            laneHappinessSlider.value = clamped / 100f;
    }

    public void UpdatePedestrianHappiness(float happiness)
    {
        float clamped = Mathf.Clamp(happiness, 0f, 100f);
        if (pedestrianHappinessText != null)
            pedestrianHappinessText.text = $"Crosswalk: {Mathf.RoundToInt(clamped)}%";
        if (pedestrianHappinessSlider != null)
            pedestrianHappinessSlider.value = clamped / 100f;
    }

    public void SetLightState(string stateLabel, Color badgeColor)
    {
        string normalized = (stateLabel ?? string.Empty).Trim().ToUpperInvariant();

        bool isRed = normalized == "RED" || normalized == "ALL RED" || normalized == "STOP";
        bool isYellow = normalized == "YELLOW" || normalized == "CAUTION" || normalized == "COOLDOWN";
        bool isGreen = normalized == "GREEN" || normalized == "GO";

        bool hasCustomColor = badgeColor.a > 0f && badgeColor != Color.white;
        if (lightStateBadge != null && hasCustomColor)
            lightStateBadge.color = badgeColor;

        ApplyLampVisual(redLampImage, RedActive, isRed);
        ApplyLampVisual(yellowLampImage, YellowActive, isYellow);
        ApplyLampVisual(greenLampImage, GreenActive, isGreen);

        if (lightStateText == null)
            return;

        if (isRed)
        {
            lightStateText.text = normalized == "ALL RED" ? "ALL RED" : "RED";
            lightStateText.color = hasCustomColor ? badgeColor : RedActive;
        }
        else if (isYellow)
        {
            lightStateText.text = "YELLOW";
            lightStateText.color = hasCustomColor ? badgeColor : YellowActive;
        }
        else if (isGreen)
        {
            lightStateText.text = "GREEN";
            lightStateText.color = hasCustomColor ? badgeColor : GreenActive;
        }
        else
        {
            lightStateText.text = string.IsNullOrEmpty(normalized) ? "OFF" : normalized;
            lightStateText.color = hasCustomColor ? badgeColor : Color.white;
        }
    }
    private void ApplyLampVisual(Image lamp, Color activeColor, bool isActive)
    {
        if (lamp == null)
            return;

        lamp.color = isActive ? activeColor : LampDim;
        lamp.transform.localScale = isActive ? Vector3.one * 1.12f : Vector3.one * 0.92f;
    }

    public void TriggerGameOver(string reason)
    {
        if (gameOverReasonText != null)
            gameOverReasonText.text = reason;
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }
}