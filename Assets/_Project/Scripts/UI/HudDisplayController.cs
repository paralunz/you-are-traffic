using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HudDisplayController : MonoBehaviour
{
    [Header("Score & Level")]
    public TMP_Text scoreText;
    public TMP_Text levelText;

    [Header("Light State")]
    public TMP_Text lightStateText;
    public Image lightStateBadge;

    [Header("Happiness")]
    public TMP_Text laneHappinessText;
    public Slider laneHappinessSlider;
    public TMP_Text pedestrianHappinessText;
    public Slider pedestrianHappinessSlider;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverReasonText;

    [Header("Preview Values (Test in Play Mode)")]
    [Range(0, 100)] public float previewLaneHappiness = 100f;
    [Range(0, 100)] public float previewPedestrianHappiness = 100f;
    public int previewScore = 0;
    public int previewLevel = 1;

    private void Update()
    {
        UpdateScore(previewScore);
        UpdateLevel(previewLevel);
        UpdateLaneHappiness(previewLaneHappiness);
        UpdatePedestrianHappiness(previewPedestrianHappiness);
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = $"Score: {score}";
    }

    public void UpdateLevel(int level)
    {
        if (levelText != null)
            levelText.text = $"Level: {level}";
    }

    public void UpdateLaneHappiness(float happiness)
    {
        float clamped = Mathf.Clamp(happiness, 0f, 100f);
        if (laneHappinessText != null)
            laneHappinessText.text = $"Lane Happiness: {Mathf.RoundToInt(clamped)}%";
        if (laneHappinessSlider != null)
            laneHappinessSlider.value = clamped / 100f;
    }

    public void UpdatePedestrianHappiness(float happiness)
    {
        float clamped = Mathf.Clamp(happiness, 0f, 100f);
        if (pedestrianHappinessText != null)
            pedestrianHappinessText.text = $"Pedestrian Happiness: {Mathf.RoundToInt(clamped)}%";
        if (pedestrianHappinessSlider != null)
            pedestrianHappinessSlider.value = clamped / 100f;
    }

    public void SetLightState(string stateLabel, Color badgeColor)
    {
        if (lightStateText != null)
            lightStateText.text = stateLabel;
        if (lightStateBadge != null)
            lightStateBadge.color = badgeColor;
    }

    public void TriggerGameOver(string reason)
    {
        if (gameOverReasonText != null)
            gameOverReasonText.text = reason;
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }
}