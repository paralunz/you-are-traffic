using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UILevelManager : MonoBehaviour
{
    [Header("Level Panels")]
    [SerializeField] GameObject labelsPanel;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;

    [Header("Scenes")]
    [SerializeField] string mainMenuScene = "MainMenu";

    [Header("Pause Backdrop")]
    [SerializeField] CanvasGroup labelsCanvasGroup;
    [SerializeField, Range(0.1f, 1f)] float pausedHudAlpha = 0.35f;

    public event Action OnResumeRequested;
    public event Action OnRetryRequested;
    public event Action OnMainMenuRequested;

    public bool IsPaused => pausePanel != null && pausePanel.activeSelf;
    public bool IsGameOver => gameOverPanel != null && gameOverPanel.activeSelf;

    void Awake()
    {
        if (labelsCanvasGroup == null && labelsPanel != null)
            labelsCanvasGroup = labelsPanel.GetComponent<CanvasGroup>();

        ShowGameplay();
    }

    public void ShowGameplay()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(labels: true, pause: false, gameOver: false);
    }

    public void TogglePause()
    {
        if (pausePanel == null || IsGameOver)
            return;

        if (labelsPanel != null && !labelsPanel.activeSelf)
            return;

        bool openingPause = !pausePanel.activeSelf;
        pausePanel.SetActive(openingPause);
        Time.timeScale = openingPause ? 0f : 1f;
        SetLabelsDimmed(openingPause);
    }

    public void ShowGameOver()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(labels: false, pause: false, gameOver: true);
    }

    public void RequestResume()
    {
        if (!IsPaused)
            return;

        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        OnResumeRequested?.Invoke();
    }

    public void RequestRetry()
    {
        ShowGameplay();
        OnRetryRequested?.Invoke();
    }

    public void RequestMainMenu()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(labels: false, pause: false, gameOver: false);
        OnMainMenuRequested?.Invoke();

        if (!string.IsNullOrWhiteSpace(mainMenuScene))
            SceneManager.LoadScene(mainMenuScene);
        else
            Debug.LogWarning("[UILevelManager] mainMenuScene is not set.", this);
    }

    void SetLabelsDimmed(bool dimmed)
    {
        if (labelsCanvasGroup == null && labelsPanel != null)
            labelsCanvasGroup = labelsPanel.GetComponent<CanvasGroup>();

        if (labelsCanvasGroup == null)
            return;

        labelsCanvasGroup.alpha = dimmed ? pausedHudAlpha : 1f;
        labelsCanvasGroup.interactable = !dimmed;
        labelsCanvasGroup.blocksRaycasts = !dimmed;
    }

    void SetPanels(bool labels, bool pause, bool gameOver)
    {
        if (labelsPanel != null) labelsPanel.SetActive(labels);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
