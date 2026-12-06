using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UILevelManager : MonoBehaviour
{
    [Header("Level Panels")]
    [SerializeField] GameObject labelsPanel;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;

    [Header("Pause Tint")]
    [SerializeField] Image pauseTintOverlay;
    [SerializeField] Color darkPauseTint = new(0f, 0f, 0f, 0.6f);

    [Header("Scene")]
    [SerializeField] string mainMenuScene = "MainMenu";

    public event Action OnResumeRequested;
    public event Action OnRetryRequested;
    public event Action OnMainMenuRequested;

    public bool IsPaused => pausePanel != null && pausePanel.activeSelf;
    public bool IsGameOver => gameOverPanel != null && gameOverPanel.activeSelf;

    void Awake()
    {
        if (pauseTintOverlay != null)
            pauseTintOverlay.color = darkPauseTint;

        ShowGameplay();
    }

    public void ShowGameplay()
    {
        Time.timeScale = 1f;
        SetPanels(labels: true, pause: false, gameOver: false);
        SetTintActive(false);
    }

    public void TogglePause()
    {
        if (pausePanel == null || IsGameOver)
            return;

        if (IsPaused)
            RequestResume();
        else
            OpenPause();
    }

    public void OpenPause()
    {
        if (pausePanel == null || IsGameOver)
            return;

        if (labelsPanel != null && !labelsPanel.activeSelf)
            return;

        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        SetTintActive(true);
    }

    public void RequestResume()
    {
        if (!IsPaused)
            return;

        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        SetTintActive(false);
        OnResumeRequested?.Invoke();
    }

    public void ShowGameOver()
    {
        Time.timeScale = 1f;
        SetPanels(labels: false, pause: false, gameOver: true);
        SetTintActive(false);
    }

    public void RequestRetry()
    {
        ShowGameplay();
        OnRetryRequested?.Invoke();
    }

    public void RequestMainMenu()
    {
        Time.timeScale = 1f;
        SetPanels(labels: false, pause: false, gameOver: false);
        SetTintActive(false);
        OnMainMenuRequested?.Invoke();

        if (!string.IsNullOrWhiteSpace(mainMenuScene))
            SceneManager.LoadScene(mainMenuScene);
        else
            Debug.LogWarning("[UILevelManager] mainMenuScene is not set.", this);
    }

    void SetPanels(bool labels, bool pause, bool gameOver)
    {
        if (labelsPanel != null) labelsPanel.SetActive(labels);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }

    void SetTintActive(bool active)
    {
        if (pauseTintOverlay == null)
            return;

        pauseTintOverlay.color = darkPauseTint;
        pauseTintOverlay.gameObject.SetActive(active);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
