using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UILevelManager : MonoBehaviour
{
    [Header("Level Info")]
    [FormerlySerializedAs("testLevelValue")]
    [SerializeField] string levelLabel = "1";
    [FormerlySerializedAs("testTimeLeftSeconds")]
    [SerializeField, Min(0f)] float levelDurationSeconds = 120f;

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
    [SerializeField] TMP_Text gameOverMessageText;
    [SerializeField] string negativeScoreMessage = "You have failed as a traffic enforcer";
    [SerializeField] string nonNegativeScoreMessage = "Congrats for doing your job right!";

    [Header("Pause Tint")]
    [SerializeField] Image pauseTintOverlay;
    [SerializeField] Color darkPauseTint = new(0.063f, 0.106f, 0.176f, 0.72f);

    [Header("Scene")]
    [SerializeField] string mainMenuScene = "MainMenu";

    public event Action OnResumeRequested;
    public event Action OnRetryRequested;
    public event Action OnMainMenuRequested;

    public bool IsPaused => pausePanel != null && pausePanel.activeSelf;
    public bool IsGameOver => gameOverPanel != null && gameOverPanel.activeSelf;

    GameStateManager gameStateManager;
    ScoreManager scoreManager;
    float remainingSeconds;
    int lastDisplayedSeconds = -1;
    int lastDisplayedScore = int.MinValue;
    int lastDisplayedGameOverScore = int.MinValue;
    bool isSyncingState;
    bool hasStarted;

    void Awake()
    {
        remainingSeconds = Mathf.Max(0f, levelDurationSeconds);

        if (pauseTintOverlay != null)
            pauseTintOverlay.color = darkPauseTint;

        SetLevelLabel(levelLabel);
        SetTimeLeft(remainingSeconds, force: true);
        SetScore(0, force: true);
        ApplyStateUI(GameState.Playing);
    }

    void Start()
    {
        hasStarted = true;
        BindManagers();

        if (scoreManager != null)
            scoreManager.SetScoringActive(true);

        ShowGameplay();
        SyncScoreFromManager(force: true);
    }

    void OnEnable()
    {
        if (!hasStarted)
            return;

        BindManagers();
        SyncScoreFromManager(force: true);
    }

    void OnDisable()
    {
        UnbindManagers();
    }

    void Update()
    {
        if (gameStateManager == null)
            TryBindGameStateManager();

        if (scoreManager == null)
            TryBindScoreManager();

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !IsGameOver)
        {
            TogglePause();
            return;
        }

        bool isPlaying = gameStateManager != null
            ? gameStateManager.CurrentState == GameState.Playing
            : !IsPaused && !IsGameOver;

        if (!isPlaying || remainingSeconds <= 0f)
            return;

        remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
        SetTimeLeft(remainingSeconds);

        if (remainingSeconds <= 0f)
            ShowGameOver();
    }

    void BindManagers()
    {
        TryBindGameStateManager();
        TryBindScoreManager();
    }

    void TryBindGameStateManager()
    {
        if (gameStateManager != null)
            return;

        gameStateManager = GameStateManager.Instance;
        if (gameStateManager == null)
            return;

        gameStateManager.OnStateChanged -= HandleGameStateChanged;
        gameStateManager.OnStateChanged += HandleGameStateChanged;
    }

    void TryBindScoreManager()
    {
        if (scoreManager != null)
            return;

        scoreManager = ScoreManager.Instance;
        if (scoreManager == null)
            return;

        scoreManager.OnScoreChanged -= HandleScoreManagerChanged;
        scoreManager.OnScoreChanged += HandleScoreManagerChanged;
        SyncScoreFromManager(force: true);
    }

    void UnbindManagers()
    {
        if (gameStateManager != null)
        {
            gameStateManager.OnStateChanged -= HandleGameStateChanged;
            gameStateManager = null;
        }

        if (scoreManager != null)
        {
            scoreManager.OnScoreChanged -= HandleScoreManagerChanged;
            scoreManager = null;
        }
    }

    void SyncScoreFromManager(bool force = false)
    {
        int score = GetCurrentScore();
        SetScore(score, force);

        if (IsGameOver)
            SetGameOverScore(score, force);
    }

    void HandleScoreManagerChanged(int newScore)
    {
        SetScore(newScore);

        if (IsGameOver)
            SetGameOverScore(newScore);
    }

    int GetCurrentScore()
    {
        if (scoreManager == null)
            scoreManager = ScoreManager.Instance;

        return scoreManager != null ? scoreManager.Score : 0;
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
                SetPanels(labels: false, pause: false, gameOver: true);
                SetTintActive(false);
                SetGameOverScore(GetCurrentScore(), force: true);
                break;
        }
    }

    public void SetLevelLabel(string value)
    {
        levelLabel = value;
        if (levelText == null)
            return;

        if (int.TryParse(value, out int numericLevel))
            levelText.SetText("Level\n{0}", (float)numericLevel);
        else
            levelText.text = $"Level\n{value}";
    }

    public void SetLevelLabel(int levelId)
    {
        levelLabel = levelId.ToString();
        if (levelText != null)
            levelText.SetText("Level\n{0}", (float)levelId);
    }

    public void SetTimeLeft(float seconds, bool force = false)
    {
        if (timeLeftText == null)
            return;

        int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (!force && wholeSeconds == lastDisplayedSeconds)
            return;

        lastDisplayedSeconds = wholeSeconds;
        int mins = wholeSeconds / 60;
        int secs = wholeSeconds % 60;

        if (secs < 10)
            timeLeftText.SetText("Time Left\n{0}:0{1}", (float)mins, (float)secs);
        else
            timeLeftText.SetText("Time Left\n{0}:{1}", (float)mins, (float)secs);
    }

    public void SetScore(int score, bool force = false)
    {
        if (scoreText == null)
            return;

        if (!force && score == lastDisplayedScore)
            return;

        lastDisplayedScore = score;
        scoreText.SetText("Score\n{0}", (float)score);
    }

    public void SetGameOverScore(int score, bool force = false)
    {
        if (!force && score == lastDisplayedGameOverScore)
            return;

        lastDisplayedGameOverScore = score;

        if (gameOverScoreText == null && gameOverPanel != null)
        {
            Transform scoreTransform = gameOverPanel.transform.Find("FinalScore");
            if (scoreTransform != null)
                gameOverScoreText = scoreTransform.GetComponent<TMP_Text>();
        }

        if (gameOverScoreText != null)
            gameOverScoreText.text = $"Final Score\n{score}";

        UpdateGameOverMessage(score);
    }

    void UpdateGameOverMessage(int score)
    {
        if (gameOverMessageText == null && gameOverPanel != null)
        {
            Transform messageTransform = gameOverPanel.transform.Find("ResultMessage");
            if (messageTransform != null)
                gameOverMessageText = messageTransform.GetComponent<TMP_Text>();
        }

        if (gameOverMessageText == null)
            return;

        gameOverMessageText.text = score < 0 ? negativeScoreMessage : nonNegativeScoreMessage;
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
            : (IsPaused ? GameState.Paused : GameState.Playing);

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
        Time.timeScale = 1f;

        isSyncingState = true;
        if (gameStateManager != null)
            gameStateManager.StartPlaying();
        else
            GameStateManager.TryStartPlaying();
        isSyncingState = false;

        if (scoreManager != null)
            scoreManager.ResetScore();
        else
            ScoreManager.TryResetScore();

        OnRetryRequested?.Invoke();

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else
            SceneManager.LoadScene(activeScene.name);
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

        if (scoreManager != null)
            scoreManager.SetScoringActive(false);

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
        if (pauseTintOverlay.gameObject != pausePanel)
            pauseTintOverlay.gameObject.SetActive(active);
    }

    void OnDestroy()
    {
        UnbindManagers();
        Time.timeScale = 1f;
    }
}
