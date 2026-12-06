using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }
    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

    [Header("Score Tick")]
    [SerializeField] int tickScore = 75;
    [SerializeField, Min(0.01f)] float tickInterval = 1f;

    float tickTimer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void OnEnable()
    {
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
        ResetScore();
    }

    void Update()
    {
        if (tickScore == 0)
            return;

        tickTimer += Time.deltaTime;
        while (tickTimer >= tickInterval)
        {
            tickTimer -= tickInterval;
            AddScore(tickScore);
        }
    }

    public static void TryAddScore(int points)
    {
        if (Instance != null)
        {
            Instance.AddScore(points);
        }
        else
        {
            Debug.LogWarning("[ScoreManager] No active ScoreManager instance found in the scene.");
        }
    }

    public static void TryResetScore()
    {
        if (Instance != null)
        {
            Instance.ResetScore();
        }
        else
        {
            Debug.LogWarning("[ScoreManager] No active ScoreManager instance found in the scene.");
        }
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

    public void ResetScore()
    {
        Score = 0;
        tickTimer = 0f;
        OnScoreChanged?.Invoke(Score);
    }
}
