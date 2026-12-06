using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }
    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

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

    static bool TryGetInstance(out ScoreManager manager, bool warnIfMissing = true)
    {
        manager = Instance;
        if (manager != null)
            return true;
        if (warnIfMissing)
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

    public static void SubscribeScoreChanged(Action<int> listener, bool invokeImmediately = false)
    {
        if (TryGetInstance(out ScoreManager manager))
        {
            manager.OnScoreChanged += listener;

            if (invokeImmediately)
            {
                listener?.Invoke(manager.Score);
            }
        }
    }

    public static void UnsubscribeScoreChanged(Action<int> listener)
    {
        if (TryGetInstance(out ScoreManager manager, false))
        {
            manager.OnScoreChanged -= listener;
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
        OnScoreChanged?.Invoke(Score);
    }
}
