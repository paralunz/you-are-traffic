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

    bool isSyncingState;

    void Awake()
    {
        if (pauseTintOverlay != null)
            pauseTintOverlay.color = darkPauseTint;

        ShowGameplay();
    }

    void OnEnable()
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnStateChanged += HandleGameStateChanged;
            ApplyStateUI(GameStateManager.Instance.CurrentState);
        }
    }

    void OnDisable()
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.OnStateChanged -= HandleGameStateChanged;
    }

    void HandleGameStateChanged(GameState newState)
    {
        if (isSyncingState)
            return;

        ApplyStateUI(newState);
    }

    void ApplyStateUI(GameState state)
    {
        switch (state)
        {
            case GameState.Playing:
                SetPanels(labels: true, pause: false, gameOver: false);
                SetTintActive(false);
                break;

            case GameState.Paused:
                SetPanels(labels: true, pause: true, gameOver: false);
                SetTintActive(true);
                break;

            case GameState.GameOver:
                SetPanels(labels: false, pause: false, gameOver: true);
                SetTintActive(false);
                break;
        }
    }

    public void ShowGameplay()
    {
        isSyncingState = true;
        GameStateManager.TryStartPlaying();
        isSyncingState = false;

        ApplyStateUI(GameState.Playing);
    }

    public void TogglePause()
    {
        if (IsGameOver)
            return;

        if (GameStateManager.TryGetCurrentState(out GameState current))
        {
            if (current == GameState.Playing)
                OpenPause();
            else if (current == GameState.Paused)
                RequestResume();
            return;
        }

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

        isSyncingState = true;
        GameStateManager.TryPauseGame();
        isSyncingState = false;

        ApplyStateUI(GameState.Paused);
    }

    public void RequestResume()
    {
        if (!IsPaused)
            return;

        isSyncingState = true;
        GameStateManager.TryResumeGame();
        isSyncingState = false;

        ApplyStateUI(GameState.Playing);
        OnResumeRequested?.Invoke();
    }

    public void ShowGameOver()
    {
        isSyncingState = true;
        GameStateManager.TryTriggerGameOver();
        isSyncingState = false;

        ApplyStateUI(GameState.GameOver);
    }

    public void RequestRetry()
    {
        ShowGameplay();
        OnRetryRequested?.Invoke();
    }

    public void RequestMainMenu()
    {
        isSyncingState = true;
        GameStateManager.TryStartPlaying();
        isSyncingState = false;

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
}
