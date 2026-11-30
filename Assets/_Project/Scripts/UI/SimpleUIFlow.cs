using UnityEngine;

public class SimpleUIFlow : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject labelsPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    [Header("Pause Backdrop")]
    public CanvasGroup labelsCanvasGroup;
    [Range(0.1f, 1f)] public float pausedHudAlpha = 0.35f;

    private void Start()
    {
        ShowMainMenu();
    }

    public void ShowMainMenu()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(mainMenu: true, labels: false, pause: false, gameOver: false);
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SetLabelsDimmed(false);
        SetPanels(mainMenu: false, labels: true, pause: false, gameOver: false);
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
        SetPanels(mainMenu: false, labels: false, pause: false, gameOver: true);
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

    private void SetPanels(bool mainMenu, bool labels, bool pause, bool gameOver)
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(mainMenu);
        if (labelsPanel != null) labelsPanel.SetActive(labels);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}