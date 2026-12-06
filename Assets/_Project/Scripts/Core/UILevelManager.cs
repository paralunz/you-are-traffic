using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UILevelManager : MonoBehaviour
{
    [Header("Placeholder Test - Level Info")]
    [SerializeField] string testLevelValue = "1";
    [SerializeField, Min(0f)] float testTimeLeftSeconds = 120f;
    [SerializeField] int testScore = 0;
    [SerializeField] bool syncTestScoreFromManager = true;

    [Header("Level Panels")]
    [SerializeField] GameObject labelsPanel;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;

    [Header("HUD Texts")]
    [SerializeField] TMP_Text levelText;
    [SerializeField] TMP_Text timeLeftText;
    [SerializeField] TMP_Text scoreText;

    [Header("Game Over")]
    [SerializeField] TMP_Text gameOverScoreText;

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

    GameStateManager gameStateManager;
    ScoreManager scoreManager;
    bool isSyncingState;
    bool hasStarted;

    void Awake()
    {
        if (pauseTintOverlay != null)
            pauseTintOverlay.color = darkPauseTint;

        RefreshPlaceholderTexts();
        ShowGameplay();
    }

    void Start()
    {
        hasStarted = true;
        BindManagers();
        SyncScoreFromManager();
        RefreshPlaceholderTexts();
    }

    void OnEnable()
    {
        if (!hasStarted)
            return;

        BindManagers();
        SyncScoreFromManager();
        RefreshPlaceholderTexts();
    }

    void OnDisable()
    {
        UnbindManagers();
    }

    void Update()
    {
        if (gameStateManager == null)
            gameStateManager = GameStateManager.Instance;

        if (scoreManager == null)
            scoreManager = ScoreManager.Instance;

        bool isPlaying = gameStateManager != null
            ? gameStateManager.CurrentState == GameState.Playing
            : !IsPaused && !IsGameOver;

        if (isPlaying && testTimeLeftSeconds > 0f)
        {
            testTimeLeftSeconds = Mathf.Max(0f, testTimeLeftSeconds - Time.deltaTime);
            if (testTimeLeftSeconds <= 0f)
            {
                RefreshPlaceholderTexts();
                ShowGameOver();
                return;
            }
        }

        if (syncTestScoreFromManager && scoreManager != null)
            testScore = scoreManager.Score;

        RefreshPlaceholderTexts();
    }

    void BindManagers()
    {
        if (gameStateManager == null)
            gameStateManager = GameStateManager.Instance;

        if (scoreManager == null)
            scoreManager = ScoreManager.Instance;

        if (gameStateManager != null)
        {
            gameStateManager.OnStateChanged -= HandleGameStateChanged;
            gameStateManager.OnStateChanged += HandleGameStateChanged;
            ApplyStateUI(gameStateManager.CurrentState);
        }

        if (syncTestScoreFromManager && scoreManager != null)
        {
            scoreManager.OnScoreChanged -= HandleScoreManagerChanged;
            scoreManager.OnScoreChanged += HandleScoreManagerChanged;
        }
    }

    void UnbindManagers()
    {
        if (gameStateManager != null)
            gameStateManager.OnStateChanged -= HandleGameStateChanged;

        if (scoreManager != null)
            scoreManager.OnScoreChanged -= HandleScoreManagerChanged;
    }

    void SyncScoreFromManager()
    {
        if (scoreManager == null)
            scoreManager = ScoreManager.Instance;

        if (syncTestScoreFromManager && scoreManager != null)
            testScore = scoreManager.Score;
    }

    void HandleScoreManagerChanged(int newScore)
    {
        testScore = newScore;
        SetScore(scoreManager != null ? scoreManager.Score : newScore);
    }

    int GetCurrentScore()
    {
        return (syncTestScoreFromManager && scoreManager != null)
            ? scoreManager.Score
            : testScore;
    }

    public void RefreshPlaceholderTexts()
    {
        SetLevelLabel(testLevelValue);
        SetTimeLeft(testTimeLeftSeconds);
        SetScore(GetCurrentScore());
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
                Time.timeScale = 1f;
                SetPanels(labels: true, pause: false, gameOver: false);
                SetTintActive(false);
                break;

            case GameState.Paused:
                Time.timeScale = 0f;
                SetPanels(labels: true, pause: true, gameOver: false);
                SetTintActive(true);
                break;

            case GameState.GameOver:
                Time.timeScale = 0f;
                SetGameOverScore(GetCurrentScore());
                SetPanels(labels: false, pause: false, gameOver: true);
                SetTintActive(false);
                break;
        }
    }

    public void SetLevelLabel(string levelValue)
    {
        if (levelText == null)
            return;

        if (float.TryParse(levelValue, out float numericLevel))
        {
            levelText.SetText("Level\n{0}", numericLevel);
        }
        else
        {
            levelText.text = $"Level\n{levelValue}";
        }
    }

    public void SetLevelLabel(int levelId)
    {
        if (levelText != null)
            levelText.SetText("Level\n{0}", (float)levelId);
    }

    public void SetTimeLeft(float seconds)
    {
        if (timeLeftText == null)
            return;

        int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        int mins = wholeSeconds / 60;
        int secs = wholeSeconds % 60;

        if (secs < 10)
            timeLeftText.SetText("Time Left\n{0}:0{1}", (float)mins, (float)secs);
        else
            timeLeftText.SetText("Time Left\n{0}:{1}", (float)mins, (float)secs);
    }

    public void SetScore(int score)
    {
        if (scoreText != null)
            scoreText.SetText("Score\n{0}", (float)score);
    }

    public void SetGameOverScore(int score)
    {
        if (gameOverScoreText != null)
            gameOverScoreText.SetText("Score\n{0}", (float)score);
    }

    public void ShowGameplay()
    {
        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.StartPlaying();
        else
            GameStateManager.TryStartPlaying();
        isSyncingState = false;

        ApplyStateUI(GameState.Playing);
    }

    public void TogglePause()
    {
        if (IsGameOver)
            return;

        GameState current = gameStateManager != null
            ? gameStateManager.CurrentState
            : (GameStateManager.TryGetCurrentState(out GameState fetched) ? fetched : GameState.Playing);

        if (current == GameState.Playing)
            OpenPause();
        else if (current == GameState.Paused)
            RequestResume();
    }

    public void OpenPause()
    {
        if (pausePanel == null || IsGameOver)
            return;

        if (labelsPanel != null && !labelsPanel.activeSelf)
            return;

        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.PauseGame();
        else
            GameStateManager.TryPauseGame();
        isSyncingState = false;

        ApplyStateUI(GameState.Paused);
    }

    public void RequestResume()
    {
        if (!IsPaused)
            return;

        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.ResumeGame();
        else
            GameStateManager.TryResumeGame();
        isSyncingState = false;

        ApplyStateUI(GameState.Playing);
        OnResumeRequested?.Invoke();
    }

    public void ShowGameOver()
    {
        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.TriggerGameOver();
        else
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
        Time.timeScale = 1f;

        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.StartPlaying();
        else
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

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
