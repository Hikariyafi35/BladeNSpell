using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseGame : MonoBehaviour
{
    public GameObject pauseCanvas;
    private bool isPaused;
    private LevelupManager cachedLevelUpManager;

    public bool IsPaused => isPaused;

    private void Start()
    {
        cachedLevelUpManager = FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
        if (pauseCanvas != null)
        {
            pauseCanvas.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        isPaused = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Do not allow ESC to toggle pause while level-up card selection or Game Over is active
            if (cachedLevelUpManager == null)
            {
                cachedLevelUpManager = FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
            }
            if (cachedLevelUpManager != null && cachedLevelUpManager.IsOpen) return;
            if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameOver) return;

            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Pause()
    {
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameOver) return;

        isPaused = true;
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SetPaused(true);
        }
        else
        {
            Time.timeScale = 0f;
        }

        if (pauseCanvas != null)
        {
            pauseCanvas.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SetPaused(false);
        }
        else
        {
            Time.timeScale = 1f;
        }

        if (pauseCanvas != null)
        {
            pauseCanvas.SetActive(false);
        }
    }

    public void RestartGame()
    {
        isPaused = false;
        SceneTransitionManager.LoadScene("InGame");
    }

    public void QuitGame()
    {
        isPaused = false;
        SceneTransitionManager.LoadScene("MainMenu");
    }
}
