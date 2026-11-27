using UnityEngine;

public class SimpleUIFlow : MonoBehaviour
{
    public GameObject mainMenuPanel;
    public GameObject labelsPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    public void ShowMainMenu()
    {
        SetPanels(mainMenu: true, labels: false, pause: false, gameOver: false);
    }

    public void StartGame()
    {
        SetPanels(mainMenu: false, labels: true, pause: false, gameOver: false);
    }

    public void TogglePause()
    {
        if (pausePanel == null) return;
        bool openingPause = !pausePanel.activeSelf;
        pausePanel.SetActive(openingPause);
    }

    public void ShowGameOver()
    {
        SetPanels(mainMenu: false, labels: false, pause: false, gameOver: true);
    }

    private void SetPanels(bool mainMenu, bool labels, bool pause, bool gameOver)
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(mainMenu);
        if (labelsPanel != null) labelsPanel.SetActive(labels);
        if (pausePanel != null) pausePanel.SetActive(pause);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
    }
}