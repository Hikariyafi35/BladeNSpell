using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseGame : MonoBehaviour
{
    public GameObject pauseCanvas;
    private bool isPaused;

    private void Start()
    {
        if (pauseCanvas != null)
        {
            pauseCanvas.SetActive(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Do not allow ESC to toggle pause while level-up card selection is open
            var lvlMgr = FindFirstObjectByType<LevelupManager>();
            if (lvlMgr != null && lvlMgr.IsOpen) return;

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

    public void QuitGame()
    {
        isPaused = false;
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ResetTimeLocks();
        }
        else
        {
            Time.timeScale = 1f;
        }
        SceneManager.LoadScene("MainMenu");
    }
}
