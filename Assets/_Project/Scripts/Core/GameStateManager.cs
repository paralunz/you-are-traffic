using System;
using UnityEngine;

public enum GameState
{
    Playing,
    Paused,
    GameOver
}

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Playing;
    public event Action<GameState> OnStateChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ApplyTimeScale(CurrentState);
    }

    private static bool TryGetInstance(out GameStateManager manager)
    {
        manager = Instance;
        if (manager != null)
            return true;

        Debug.LogWarning("[GameStateManager] No active GameStateManager instance found.");
        return false;
    }

    public static void TrySetState(GameState newState)
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.SetState(newState);
    }

    public static void TryStartPlaying()
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.StartPlaying();
    }

    public static void TryPauseGame()
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.PauseGame();
    }

    public static void TryResumeGame()
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.ResumeGame();
    }

    public static void TryTogglePause()
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.TogglePause();
    }

    public static void TryTriggerGameOver()
    {
        if (TryGetInstance(out GameStateManager manager))
            manager.TriggerGameOver();
    }

    public static bool TryGetCurrentState(out GameState state)
    {
        if (TryGetInstance(out GameStateManager manager))
        {
            state = manager.CurrentState;
            return true;
        }

        state = GameState.Playing;
        return false;
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;
        ApplyTimeScale(CurrentState);
        OnStateChanged?.Invoke(CurrentState);
    }

    public void StartPlaying() => SetState(GameState.Playing);

    public void PauseGame()
    {
        if (CurrentState == GameState.Playing)
            SetState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (CurrentState == GameState.Paused)
            SetState(GameState.Playing);
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.Playing)
            SetState(GameState.Paused);
        else if (CurrentState == GameState.Paused)
            SetState(GameState.Playing);
    }

    public void TriggerGameOver() => SetState(GameState.GameOver);

    private static void ApplyTimeScale(GameState state)
    {
        Time.timeScale = state == GameState.Playing ? 1f : 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }
}
