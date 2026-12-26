using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClaimScore : MonoBehaviour
{
    [SerializeField] private TMP_Text currentScoreText;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private TMP_Text errorMessageText;
    [SerializeField] private GameObject leaderboardPrefab;

    private int cachedScore;
    private bool isSubmitting;
    private Button confirmButton;

    private void Start()
    {
        Time.timeScale = 1f;
        cachedScore = PlayerPrefs.GetInt("CurrentScore", 0);

        if (currentScoreText != null)
        {
            currentScoreText.text = cachedScore.ToString("N0");
        }

        if (errorMessageText != null)
        {
            errorMessageText.text = string.Empty;
        }

        var confirmGo = GameObject.Find("Confirm");
        if (confirmGo != null) confirmButton = confirmGo.GetComponent<Button>();

        if (nameInputField != null)
        {
            nameInputField.characterLimit = 3;
            nameInputField.onValueChanged.AddListener(OnNameChanged);
            nameInputField.onSubmit.AddListener(_ => OnConfirm());
            nameInputField.ActivateInputField();
        }
    }

    private void OnDestroy()
    {
        if (nameInputField != null)
        {
            nameInputField.onValueChanged.RemoveListener(OnNameChanged);
        }
    }

    private void OnNameChanged(string raw)
    {
        if (nameInputField == null) return;
        string upper = raw.ToUpperInvariant().Replace(" ", string.Empty);
        if (upper != raw)
        {
            nameInputField.SetTextWithoutNotify(upper);
        }
        if (errorMessageText != null && upper.Length == 3)
        {
            errorMessageText.text = string.Empty;
        }
    }

    public void OnConfirm()
    {
        if (isSubmitting) return;

        if (nameInputField == null)
        {
            Debug.LogError("[ClaimScore] Name input field is not assigned!");
            return;
        }

        string playerName = nameInputField.text.Trim().ToUpperInvariant();
        if (playerName.Length == 3)
        {
            StartCoroutine(SubmitAndProceedCoroutine(playerName, cachedScore));
        }
        else
        {
            if (errorMessageText != null)
            {
                errorMessageText.color = new Color(0.92f, 0.24f, 0.30f, 1f);
                errorMessageText.text = "Enter exactly 3 letters!";
            }
        }
    }

    private IEnumerator SubmitAndProceedCoroutine(string playerName, int score)
    {
        isSubmitting = true;
        if (confirmButton != null) confirmButton.interactable = false;
        if (nameInputField != null) nameInputField.interactable = false;

        if (errorMessageText != null)
        {
            errorMessageText.color = new Color(0.96f, 0.78f, 0.30f, 1f);
            errorMessageText.text = "SUBMITTING TO GLOBAL HALL OF FAME...";
        }

        yield return LeaderboardManager2.SubmitEntryLiveCoroutine(playerName, score);

        SceneTransitionManager.LoadScene("Leaderboard");
    }

    public void OnExit()
    {
        if (isSubmitting) return;
        SceneTransitionManager.LoadScene("MainMenu");
    }
}