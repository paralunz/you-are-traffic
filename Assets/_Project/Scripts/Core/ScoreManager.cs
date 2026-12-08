using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }
    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

    [Header("Score Tick")]
    [SerializeField] int tickScore = 50;
    [SerializeField, Min(0.01f)] float tickInterval = 5f;

    [Header("Penalties")]
    [SerializeField, Min(0)] int collisionPenalty = 100;
    [SerializeField, Min(0)] int unhappyNonCrashPenalty = 25;

    public int TickScore => tickScore;
    public float TickInterval => tickInterval;
    public int CollisionPenalty => collisionPenalty;
    public int UnhappyNonCrashPenalty => unhappyNonCrashPenalty;
    public bool IsScoringActive => isScoringActive;

    float tickTimer;
    bool isScoringActive = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void OnEnable()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isScoringActive = true;
        ResetScore();
    }

    void Update()
    {
        if (!isScoringActive || tickScore == 0)
            return;

        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            return;

        tickTimer += Time.deltaTime;
        while (tickTimer >= tickInterval)
        {
            tickTimer -= tickInterval;
            AddScore(tickScore);
        }
    }

    static bool TryGetInstance(out ScoreManager manager)
    {
        manager = Instance;
        if (manager != null)
            return true;

        Debug.LogWarning("[ScoreManager] No active ScoreManager instance found in the scene.");
        return false;
    }

    public static void TryAddScore(int points)
    {
        if (TryGetInstance(out ScoreManager manager))
            manager.AddScore(points);
    }

    public static void TryResetScore()
    {
        if (TryGetInstance(out ScoreManager manager))
            manager.ResetScore();
    }

    public static void TryRecordCarCollision()
    {
        if (TryGetInstance(out ScoreManager manager))
            manager.RecordCarCollision();
    }

    public static void TryRecordUnhappyNonCrash()
    {
        if (TryGetInstance(out ScoreManager manager))
            manager.RecordUnhappyNonCrash();
    }

    public static bool TryGetScore(out int score)
    {
        if (TryGetInstance(out ScoreManager manager))
        {
            score = manager.Score;
            return true;
        }

        score = 0;
        return false;
    }

    public void SetScoringActive(bool active)
    {
        isScoringActive = active;
        if (!active)
            tickTimer = 0f;
    }

    public void AddScore(int points)
    {
        if (points == 0)
        {
            return;
        }

        Score += points;
        OnScoreChanged?.Invoke(Score);
    }

    public void RecordCarCollision()
    {
        if (collisionPenalty > 0)
            AddScore(-collisionPenalty);
    }

    public void RecordUnhappyNonCrash()
    {
        if (unhappyNonCrashPenalty > 0)
            AddScore(-unhappyNonCrashPenalty);
    }

    public void ResetScore()
    {
        Score = 0;
        tickTimer = 0f;
        OnScoreChanged?.Invoke(Score);
    }
}
