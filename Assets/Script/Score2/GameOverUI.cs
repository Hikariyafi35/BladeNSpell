using TMPro;
using UnityEngine;

/// <summary>
/// Populates the Game Over screen with a live Run Summary (Score, Wave, Level, Kills, Time Survived)
/// whenever the deathCanvas becomes active.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text statsSummaryText;

    private Character cachedCharacter;

    public void BindTexts(TMP_Text scoreTxt, TMP_Text statsTxt)
    {
        finalScoreText = scoreTxt;
        statsSummaryText = statsTxt;
    }

    private void OnEnable()
    {
        RefreshSummary();
    }

    public void RefreshSummary()
    {
        int score = ScoreManager.Instance != null
            ? ScoreManager.Instance.TotalScore
            : PlayerPrefs.GetInt("CurrentScore", 0);

        int kills = GamaManager.Instance != null ? GamaManager.Instance.TotalKills : 0;
        float elapsed = GamaManager.Instance != null ? GamaManager.Instance.ElapsedRunTime : 0f;

        if (cachedCharacter == null)
        {
            cachedCharacter = FindFirstObjectByType<Character>();
        }
        int wave = cachedCharacter != null ? cachedCharacter.currentWave : 1;
        int level = cachedCharacter != null ? cachedCharacter.currentLevel : 1;

        int mins = Mathf.FloorToInt(elapsed / 60f);
        int secs = Mathf.FloorToInt(elapsed % 60f);

        if (finalScoreText != null)
        {
            finalScoreText.text = $"FINAL SCORE:  {score:N0}";
        }

        if (statsSummaryText != null)
        {
            statsSummaryText.text = $"WAVE {wave}   •   LEVEL {level}   •   KILLS {kills}   •   TIME {mins:00}:{secs:00}";
        }
    }
}
