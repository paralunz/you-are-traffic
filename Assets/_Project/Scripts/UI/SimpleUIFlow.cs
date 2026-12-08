using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SimpleUIFlow : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject selectLevelPanel;
    public GameObject labelsPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    [Header("Level Loading")]
    public bool loadSceneOnStart = true;
    public string[] levelScenes = { "Level1", "Level2", "Level3" };

    [Header("HUD Reference (Optional Sandbox Preview)")]
    public HudDisplayController hudController;

    [Header("Level Selection")]
    public Image level1ButtonImage;
    public Image level2ButtonImage;
    public Image level3ButtonImage;
    public Color selectedLevelColor = new Color(1.00f, 0.835f, 0.235f, 1.00f);
    public Color unselectedLevelColor = new Color(1.00f, 1.00f, 1.00f, 1.00f);

    [Header("Pause Backdrop")]
    public CanvasGroup labelsCanvasGroup;
    [Range(0.1f, 1f)] public float pausedHudAlpha = 0.35f;

    private int selectedLevel = 1;

    private void Start()
    {
        Time.timeScale = 1f;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StartPlaying();

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.SetScoringActive(false);

        if (hudController == null)
            hudController = GetComponent<HudDisplayController>();

        SelectLevel(1);
        ShowMainMenu();
    }

    public void ShowMainMenu()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(mainMenu: true, selectLevel: false, labels: false, pause: false, gameOver: false);
    }

    public void ShowSelectLevel()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        UpdateLevelButtonHighlights();
        SetPanels(mainMenu: false, selectLevel: true, labels: false, pause: false, gameOver: false);
    }

    public void SelectLevel(int level)
    {
        int maxLevel = levelScenes != null && levelScenes.Length > 0 ? levelScenes.Length : 3;
        selectedLevel = Mathf.Clamp(level, 1, maxLevel);
        UpdateLevelButtonHighlights();
    }

    public void StartFirstLevel()
    {
        SelectLevel(1);
        StartGame();
    }

    public void StartSelectedLevel()
    {
        StartGame();
    }

    public void StartGame()
    {
        Time.timeScale = 1f;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.StartPlaying();

        if (loadSceneOnStart && TryLoadSelectedLevelScene())
            return;

        SetLabelsDimmed(false);
        if (hudController != null)
            hudController.ResetSession(selectedLevel);
        SetPanels(mainMenu: false, selectLevel: false, labels: true, pause: false, gameOver: false);
    }

    public void RetryCurrentLevel()
    {
        StartGame();
    }

    public void TogglePause()
    {
        if (pausePanel == null) return;
        if (gameOverPanel != null && gameOverPanel.activeSelf) return;
        if (labelsPanel != null && !labelsPanel.activeSelf) return;

        bool openingPause = !pausePanel.activeSelf;
        pausePanel.SetActive(openingPause);
        Time.timeScale = openingPause ? 0f : 1f;
        SetLabelsDimmed(openingPause);
    }

    public void ShowGameOver()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(mainMenu: false, selectLevel: false, labels: false, pause: false, gameOver: true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool TryLoadSelectedLevelScene()
    {
        if (levelScenes == null || levelScenes.Length == 0)
            return false;

        int index = Mathf.Clamp(selectedLevel - 1, 0, levelScenes.Length - 1);
        string sceneName = levelScenes[index];
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[SimpleUIFlow] Scene '{sceneName}' is not in Build Settings.", this);
            return false;
        }

        SceneManager.LoadScene(sceneName);
        return true;
    }

    private void UpdateLevelButtonHighlights()
    {
        if (level1ButtonImage != null)
            level1ButtonImage.color = selectedLevel == 1 ? selectedLevelColor : unselectedLevelColor;
        if (level2ButtonImage != null)
            level2ButtonImage.color = selectedLevel == 2 ? selectedLevelColor : unselectedLevelColor;
        if (level3ButtonImage != null)
            level3ButtonImage.color = selectedLevel == 3 ? selectedLevelColor : unselectedLevelColor;
    }

    private void SetLabelsDimmed(bool dimmed)
    {
        if (labelsCanvasGroup == null && labelsPanel != null)
            labelsCanvasGroup = labelsPanel.GetComponent<CanvasGroup>();

        if (labelsCanvasGroup == null) return;

        labelsCanvasGroup.alpha = dimmed ? pausedHudAlpha : 1f;
        labelsCanvasGroup.interactable = !dimmed;
        labelsCanvasGroup.blocksRaycasts = !dimmed;
    }

    private void SetPanels(bool mainMenu, bool selectLevel, bool labels, bool pause, bool gameOver)
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(mainMenu);
        if (selectLevelPanel != null) selectLevelPanel.SetActive(selectLevel);
        if (labelsPanel != null) labelsPanel.SetActive(labels);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
