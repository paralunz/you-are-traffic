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

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverReasonText;

    [Header("Preview Values (Test in Play Mode)")]
    [Range(0, 100)] public float Happiness = 100f;
    public int previewScore = 0;
    public int previewLevel = 1;
    public float previewTimerSeconds = 60f;
    public string previewLightState = "RED";

    private static readonly Color RedActive = new Color(1.00f, 0.24f, 0.24f, 1.00f);
    private static readonly Color YellowActive = new Color(1.00f, 0.82f, 0.15f, 1.00f);
    private static readonly Color GreenActive = new Color(0.20f, 0.88f, 0.42f, 1.00f);
    private static readonly Color LampDim = new Color(0.32f, 0.35f, 0.40f, 0.45f);
    private static readonly Color BarHealthy = new Color(0.16f, 0.83f, 0.49f, 1.00f);
    private static readonly Color BarWarning = new Color(1.00f, 0.76f, 0.16f, 1.00f);
    private static readonly Color BarCritical = new Color(0.95f, 0.24f, 0.31f, 1.00f);

    private Image laneFillImage;
    private int lastScore = int.MinValue;
    private int lastLevel = int.MinValue;
    private int lastTimerSeconds = int.MinValue;
    private int lastLaneHappiness = int.MinValue;
    private string lastLightState;

    private void Awake()
    {
        CacheSliderFillImages();
    }

    private void CacheSliderFillImages()
    {
        if (laneFillImage == null && laneHappinessSlider != null && laneHappinessSlider.fillRect != null)
            laneFillImage = laneHappinessSlider.fillRect.GetComponent<Image>();
    }

    private void Update()
    {
        if (previewScore != lastScore)
            UpdateScore(previewScore);

        if (previewLevel != lastLevel)
            UpdateLevel(previewLevel);

        int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(previewTimerSeconds));
        if (wholeSeconds != lastTimerSeconds)
            UpdateTimer(previewTimerSeconds);

        int roundedLane = Mathf.RoundToInt(Mathf.Clamp(Happiness, 0f, 100f));
        if (roundedLane != lastLaneHappiness)
            UpdateLaneHappiness(Happiness);

        if (!string.Equals(previewLightState, lastLightState, System.StringComparison.Ordinal))
            SetLightState(previewLightState, Color.white);
    }

    public void UpdateScore(int score)
    {
        lastScore = score;
        if (scoreText != null)
            scoreText.SetText("Score\n{0}", (float)score);
    }

    public void UpdateLevel(int level)
    {
        lastLevel = level;
        if (levelText != null)
            levelText.SetText("Level\n{0}", (float)level);
    }

    public void UpdateTimer(float seconds)
    {
        int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        lastTimerSeconds = wholeSeconds;
        int mins = wholeSeconds / 60;
        int secs = wholeSeconds % 60;
        if (timerText != null)
        {
            if (secs < 10)
                timerText.SetText("Time Left\n{0}:0{1}", (float)mins, (float)secs);
            else
                timerText.SetText("Time Left\n{0}:{1}", (float)mins, (float)secs);
        }
    }

    public void UpdateLaneHappiness(float happiness)
    {
        CacheSliderFillImages();
        float clamped = Mathf.Clamp(happiness, 0f, 100f);
        int rounded = Mathf.RoundToInt(clamped);
        lastLaneHappiness = rounded;
        if (laneHappinessText != null)
            laneHappinessText.SetText("Happiness: {0}%", (float)rounded);
        if (laneHappinessSlider != null)
            laneHappinessSlider.value = clamped / 100f;
        ApplyBarColor(laneFillImage, clamped);
    }

    private static void ApplyBarColor(Image fillImage, float happiness)
    {
        if (fillImage == null)
            return;

        if (happiness >= 60f)
            fillImage.color = BarHealthy;
        else if (happiness >= 30f)
            fillImage.color = BarWarning;
        else
            fillImage.color = BarCritical;
    }

    public void SetLightState(string stateLabel, Color badgeColor)
    {
        lastLightState = stateLabel;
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

    public void ResetSession(int level)
    {
        previewLevel = Mathf.Clamp(level, 1, 3);
        previewScore = 0;
        previewTimerSeconds = 300f;
        Happiness = 100f;
        UpdateLevel(previewLevel);
        UpdateScore(previewScore);
        UpdateTimer(previewTimerSeconds);
        UpdateLaneHappiness(Happiness);
    }
}