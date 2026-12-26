using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    private int totalScore;
    private bool isDirty;
    [SerializeField] private TMP_Text scoreText;

    public int TotalScore => totalScore;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Reset score cleanly at the start of every new run so stale scores never leak into ClaimScore
        totalScore = 0;
        isDirty = false;
        PlayerPrefs.SetInt("CurrentScore", 0);
        UpdateScoreUI();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) FlushScoreToDisk();
    }

    private void OnDestroy()
    {
        FlushScoreToDisk();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void AddScore(int score)
    {
        if (score <= 0) return;
        totalScore += score;
        isDirty = true;
        UpdateScoreUI();
        // Update in-memory only; avoid calling PlayerPrefs.Save() on every enemy kill (prevents WebGL IndexedDB stutter)
        PlayerPrefs.SetInt("CurrentScore", totalScore);
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = totalScore.ToString("N0");
        }
    }

    public void SaveCurrentScore()
    {
        PlayerPrefs.SetInt("CurrentScore", totalScore);
        isDirty = true;
    }

    public void FlushScoreToDisk()
    {
        PlayerPrefs.SetInt("CurrentScore", totalScore);
        if (isDirty)
        {
            PlayerPrefs.Save();
            isDirty = false;
        }
    }

    public int GetCurrentScore()
    {
        return totalScore > 0 ? totalScore : PlayerPrefs.GetInt("CurrentScore", 0);
    }
}
