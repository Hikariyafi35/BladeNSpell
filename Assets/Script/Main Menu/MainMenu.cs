using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    private TitleScreenPolish titlePolish;

    private void Awake()
    {
        Time.timeScale = 1f;

        // Auto-attach TitleScreenPolish when on the MainMenu scene so zero manual scene wiring is needed
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            titlePolish = GetComponent<TitleScreenPolish>();
            if (titlePolish == null) titlePolish = gameObject.AddComponent<TitleScreenPolish>();
        }
    }

    private void LoadWithTransition(string sceneName)
    {
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ResetTimeLocks();
        }
        Time.timeScale = 1f;
        if (titlePolish != null)
        {
            titlePolish.FadeAndLoadScene(sceneName);
        }
        else
        {
            SceneTransitionManager.LoadScene(sceneName);
        }
    }

    public void Menu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(0);
    }

    public void PlayGame(string InGame)
    {
        LoadWithTransition(InGame);
    }

    public void ExitMainMenu(string MainMenu)
    {
        LoadWithTransition(MainMenu);
    }

    public void Option(string option)
    {
        if (titlePolish != null)
        {
            titlePolish.ToggleSettingsModal();
            return;
        }
        LoadWithTransition(option);
    }

    public void Credit(string credit)
    {
        LoadWithTransition(credit);
    }

    public void Continue(string win)
    {
        LoadWithTransition(win);
    }

    public void ClaimScore(string ClaimScore)
    {
        LoadWithTransition(ClaimScore);
    }

    public void Leaderboard(string LeaderBoard)
    {
        LoadWithTransition(LeaderBoard);
    }

    public void Quit()
    {
        Debug.Log("QUIT");
        Application.Quit();
    }

    public void MainnMenu(string mainMenu)
    {
        LoadWithTransition(mainMenu);
    }
}
