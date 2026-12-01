using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelupManager : MonoBehaviour
{
    public GameObject levelUpCanvas;
    public Button[] skillButtons;
    public TMP_Text[] skillTexts;

    public bool IsOpen { get; private set; }

    private RoguelikeSkillManager skillManager;
    private readonly List<RoguelikeUpgradeData> currentChoices = new List<RoguelikeUpgradeData>();
    private int pendingLevelUps;
    private TMP_Text buildSummaryText;

    private void Start()
    {
        if (levelUpCanvas != null && !IsOpen)
        {
            levelUpCanvas.SetActive(false);
        }

        skillManager = FindFirstObjectByType<RoguelikeSkillManager>();
        CreateBuildSummaryHud();
    }

    private void CreateBuildSummaryHud()
    {
        var canvasGo = new GameObject("BuildSummaryCanvas");
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var textGo = new GameObject("BuildSummaryText");
        textGo.transform.SetParent(canvasGo.transform, false);
        buildSummaryText = textGo.AddComponent<TextMeshProUGUI>();
        buildSummaryText.alignment = TextAlignmentOptions.BottomLeft;
        buildSummaryText.fontSize = 19f;
        buildSummaryText.color = new Color(0.92f, 0.96f, 1f, 0.88f);
        buildSummaryText.raycastTarget = false;

        var rect = buildSummaryText.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(20f, 20f);
        rect.sizeDelta = new Vector2(600f, 190f);

        RefreshBuildSummary();
    }

    private void Update()
    {
        if (!IsOpen) return;

        // Keyboard quick-pick shortcuts (1 / 2 / 3)
        if (Input.GetKeyDown(KeyCode.Alpha1) && currentChoices.Count >= 1) SelectChoice(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) && currentChoices.Count >= 2) SelectChoice(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) && currentChoices.Count >= 3) SelectChoice(2);
    }

    public void ShowLevelUpCanvas()
    {
        if (skillManager == null)
        {
            skillManager = FindFirstObjectByType<RoguelikeSkillManager>();
        }
        if (skillManager == null || levelUpCanvas == null || skillButtons == null || skillButtons.Length == 0)
        {
            return;
        }

        if (IsOpen)
        {
            pendingLevelUps++;
            return;
        }

        OpenNextSelection();
    }

    private void OpenNextSelection()
    {
        int cardCount = Mathf.Min(3, skillButtons.Length);
        List<RoguelikeUpgradeData> picks = skillManager.GetRandomChoices(cardCount);
        if (picks.Count == 0)
        {
            ClosePanel();
            return;
        }

        currentChoices.Clear();
        currentChoices.AddRange(picks);

        IsOpen = true;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        levelUpCanvas.SetActive(true);

        // Ensure LevelUp Canvas renders cleanly above HUD overlays
        if (levelUpCanvas.TryGetComponent<Canvas>(out var lvlCanvas))
        {
            lvlCanvas.overrideSorting = true;
            lvlCanvas.sortingOrder = 140;
        }

        GameFeelManager.EnsureInstance().SetLevelUpPaused(true);

        for (int i = 0; i < skillButtons.Length; i++)
        {
            if (i < picks.Count)
            {
                RoguelikeUpgradeData choice = picks[i];
                int capturedIndex = i;

                skillButtons[i].gameObject.SetActive(true);
                skillButtons[i].interactable = true;
                skillButtons[i].onClick.RemoveAllListeners();
                skillButtons[i].onClick.AddListener(() => SelectChoice(capturedIndex));

                if (skillTexts != null && i < skillTexts.Length && skillTexts[i] != null)
                {
                    skillTexts[i].textWrappingMode = TextWrappingModes.Normal;
                    skillTexts[i].enableAutoSizing = true;
                    skillTexts[i].fontSizeMin = 14f;
                    skillTexts[i].fontSizeMax = 28f;

                    string hex = ColorUtility.ToHtmlStringRGB(choice.AccentColor);
                    string badge = choice.Level == 0
                        ? "<color=#FFD166>[NEW]</color>"
                        : $"<color=#64F07A>LV {choice.Level} -> {choice.Level + 1}</color>";

                    skillTexts[i].text =
                        $"<size=78%>[{i + 1}] {choice.Category}</size>  {badge}\n" +
                        $"<b><color=#{hex}><size=118%>{choice.Name}</size></color></b>\n" +
                        $"<size=84%>{choice.GetNextDescription()}</size>";
                }

                StartCoroutine(PopCardIn(skillButtons[i].transform, i * 0.055f));
            }
            else
            {
                skillButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator PopCardIn(Transform cardTransform, float delay)
    {
        if (cardTransform == null) yield break;
        Vector3 targetScale = Vector3.one;
        cardTransform.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        yield return Ease.Tween(0.24f, t =>
        {
            if (cardTransform != null)
            {
                cardTransform.localScale = targetScale * t;
            }
        }, Ease.OutBack, unscaled: true);
    }

    private void SelectChoice(int index)
    {
        if (!IsOpen || index < 0 || index >= currentChoices.Count) return;

        RoguelikeUpgradeData chosen = currentChoices[index];
        skillManager.ApplyUpgrade(chosen.Id);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 1.0f, 1.12f, 0.9f);
        }

        RefreshBuildSummary();

        if (pendingLevelUps > 0)
        {
            pendingLevelUps--;
            OpenNextSelection();
        }
        else
        {
            ClosePanel();
        }
    }

    private void ClosePanel()
    {
        IsOpen = false;
        currentChoices.Clear();
        if (levelUpCanvas != null)
        {
            levelUpCanvas.SetActive(false);
        }
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SetLevelUpPaused(false);
        }
    }

    private void RefreshBuildSummary()
    {
        if (buildSummaryText == null) return;
        if (skillManager == null) skillManager = FindFirstObjectByType<RoguelikeSkillManager>();
        if (skillManager == null) return;

        var owned = skillManager.GetAcquiredUpgrades();
        if (owned.Count == 0)
        {
            buildSummaryText.text = "";
            return;
        }

        StringBuilder sb = new StringBuilder();
        sb.Append("<b><color=#FFD166>BUILD</color></b>  <size=82%>[LMB/Space: Slash | RMB: Arrow | F: Bomb]</size>\n");
        for (int i = 0; i < owned.Count; i++)
        {
            string hex = ColorUtility.ToHtmlStringRGB(owned[i].AccentColor);
            sb.Append($"<color=#{hex}>{owned[i].Name}</color> Lv.{owned[i].Level}");
            if (i < owned.Count - 1) sb.Append("   •   ");
            if ((i + 1) % 3 == 0 && i < owned.Count - 1) sb.Append("\n");
        }
        buildSummaryText.text = sb.ToString();
    }
}
