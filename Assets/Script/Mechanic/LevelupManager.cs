using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelupManager : MonoBehaviour
{
    public GameObject levelUpCanvas;
    public Button[] skillButtons;
    public TMP_Text[] skillTexts;

    [Header("Anti-Misclick Input Guard")]
    [SerializeField] private float inputUnlockDelay = 0.45f;

    public bool IsOpen { get; private set; }

    private RoguelikeSkillManager skillManager;
    private readonly List<RoguelikeUpgradeData> currentChoices = new List<RoguelikeUpgradeData>();
    private int pendingLevelUps;
    private bool canAcceptSelection;
    private Coroutine unlockRoutine;
    private TMP_Text buildSummaryText;

    // Large, readable Medieval Card UI (built automatically at 1920x1080 reference resolution)
    private GameObject bigCardCanvasGo;
    private readonly List<CardSlotUI> cardSlots = new List<CardSlotUI>();
    private TMP_Text headerTitleText;

    private class CardSlotUI
    {
        public GameObject Root;
        public Button Button;
        public Image FrameImage;
        public Image IconImage;
        public TMP_Text CategoryBadgeText;
        public TMP_Text TitleText;
        public TMP_Text DescriptionText;
        public TMP_Text KeyHintText;
    }

    private void Start()
    {
        if (levelUpCanvas != null && !IsOpen)
        {
            levelUpCanvas.SetActive(false);
        }

        skillManager = FindFirstObjectByType<RoguelikeSkillManager>();
        BuildLargeCardOverlay();
        CreateBuildSummaryHud();
    }

    private void BuildLargeCardOverlay()
    {
        if (bigCardCanvasGo != null) return;

        bigCardCanvasGo = new GameObject("BigLevelUpCardCanvas");
        bigCardCanvasGo.transform.SetParent(transform, false);

        var canvas = bigCardCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 160;

        var scaler = bigCardCanvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        bigCardCanvasGo.AddComponent<GraphicRaycaster>();

        // Dark translucent backdrop
        var backdropGo = new GameObject("Backdrop");
        backdropGo.transform.SetParent(bigCardCanvasGo.transform, false);
        var bgImg = backdropGo.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.04f, 0.09f, 0.82f);
        var bgRect = bgImg.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Title Banner at Top
        var titleGo = new GameObject("HeaderTitle");
        titleGo.transform.SetParent(bigCardCanvasGo.transform, false);
        headerTitleText = titleGo.AddComponent<TextMeshProUGUI>();
        headerTitleText.text = "LEVEL UP!  CHOOSE YOUR SPELL OR UPGRADE";
        headerTitleText.alignment = TextAlignmentOptions.Center;
        headerTitleText.fontSize = 46f;
        headerTitleText.fontStyle = FontStyles.Bold;
        headerTitleText.color = GameFeelManager.PaletteEmberGold;
        var titleRect = headerTitleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 0.87f);
        titleRect.anchorMax = new Vector2(0.5f, 0.87f);
        titleRect.sizeDelta = new Vector2(1400f, 90f);
        titleRect.anchoredPosition = Vector2.zero;

        // Horizontal Row for 3 Large Cards
        var rowGo = new GameObject("CardRow");
        rowGo.transform.SetParent(bigCardCanvasGo.transform, false);
        var rowRect = rowGo.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.46f);
        rowRect.anchorMax = new Vector2(0.5f, 0.46f);
        rowRect.sizeDelta = new Vector2(1460f, 580f);
        rowRect.anchoredPosition = Vector2.zero;

        var layout = rowGo.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 52f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        cardSlots.Clear();
        for (int i = 0; i < 3; i++)
        {
            cardSlots.Add(CreateSingleCardSlot(rowGo.transform, i));
        }

        bigCardCanvasGo.SetActive(false);
    }

    private CardSlotUI CreateSingleCardSlot(Transform parent, int index)
    {
        var cardGo = new GameObject($"UpgradeCard_{index + 1}");
        cardGo.transform.SetParent(parent, false);
        var cardRect = cardGo.AddComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(440f, 560f);

        var frameImg = cardGo.AddComponent<Image>();
        Sprite cardSprite = SpellVisualLibrary.Instance != null ? SpellVisualLibrary.Instance.medievalCardFrame : null;
        if (cardSprite != null)
        {
            frameImg.sprite = cardSprite;
            frameImg.color = Color.white;
        }
        else
        {
            frameImg.color = new Color(0.18f, 0.13f, 0.09f, 0.96f);
        }

        var btn = cardGo.AddComponent<Button>();
        // Disable UI Navigation so Spacebar (Blade Slash) NEVER accidentally submits a card!
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.05f, 0.92f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.disabledColor = new Color(0.72f, 0.72f, 0.76f, 0.92f);
        btn.colors = colors;

        // Inner dark parchment panel for ultra-crisp text contrast over wooden card texture
        var innerGo = new GameObject("InnerPanel");
        innerGo.transform.SetParent(cardGo.transform, false);
        var innerImg = innerGo.AddComponent<Image>();
        innerImg.color = new Color(0.06f, 0.05f, 0.08f, 0.72f);
        innerImg.raycastTarget = false;
        var innerRect = innerImg.rectTransform;
        innerRect.anchorMin = new Vector2(0.09f, 0.08f);
        innerRect.anchorMax = new Vector2(0.91f, 0.80f);
        innerRect.offsetMin = Vector2.zero;
        innerRect.offsetMax = Vector2.zero;

        // Top Badge (Category + Level)
        var badgeGo = new GameObject("BadgeText");
        badgeGo.transform.SetParent(innerGo.transform, false);
        var badgeTxt = badgeGo.AddComponent<TextMeshProUGUI>();
        badgeTxt.alignment = TextAlignmentOptions.Center;
        badgeTxt.fontSize = 23f;
        badgeTxt.fontStyle = FontStyles.Bold;
        badgeTxt.raycastTarget = false;
        var badgeRect = badgeTxt.rectTransform;
        badgeRect.anchorMin = new Vector2(0.05f, 0.84f);
        badgeRect.anchorMax = new Vector2(0.95f, 0.97f);
        badgeRect.offsetMin = Vector2.zero;
        badgeRect.offsetMax = Vector2.zero;

        // Skill Icon Frame + Icon
        var iconBgGo = new GameObject("IconFrame");
        iconBgGo.transform.SetParent(innerGo.transform, false);
        var iconBgImg = iconBgGo.AddComponent<Image>();
        iconBgImg.color = new Color(0.03f, 0.04f, 0.08f, 0.85f);
        iconBgImg.raycastTarget = false;
        var iconBgRect = iconBgImg.rectTransform;
        iconBgRect.anchorMin = new Vector2(0.5f, 0.65f);
        iconBgRect.anchorMax = new Vector2(0.5f, 0.65f);
        iconBgRect.sizeDelta = new Vector2(118f, 118f);
        iconBgRect.anchoredPosition = Vector2.zero;

        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(iconBgGo.transform, false);
        var iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        var iconRect = iconImg.rectTransform;
        iconRect.anchorMin = new Vector2(0.1f, 0.1f);
        iconRect.anchorMax = new Vector2(0.9f, 0.9f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        // Title
        var titleGo = new GameObject("TitleText");
        titleGo.transform.SetParent(innerGo.transform, false);
        var titleTxt = titleGo.AddComponent<TextMeshProUGUI>();
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontSize = 31f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.textWrappingMode = TextWrappingModes.Normal;
        titleTxt.raycastTarget = false;
        var titleRect = titleTxt.rectTransform;
        titleRect.anchorMin = new Vector2(0.05f, 0.37f);
        titleRect.anchorMax = new Vector2(0.95f, 0.50f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        // Description
        var descGo = new GameObject("DescText");
        descGo.transform.SetParent(innerGo.transform, false);
        var descTxt = descGo.AddComponent<TextMeshProUGUI>();
        descTxt.alignment = TextAlignmentOptions.Top;
        descTxt.fontSize = 23f;
        descTxt.color = new Color(0.93f, 0.95f, 1f, 1f);
        descTxt.textWrappingMode = TextWrappingModes.Normal;
        descTxt.raycastTarget = false;
        var descRect = descTxt.rectTransform;
        descRect.anchorMin = new Vector2(0.07f, 0.13f);
        descRect.anchorMax = new Vector2(0.93f, 0.36f);
        descRect.offsetMin = Vector2.zero;
        descRect.offsetMax = Vector2.zero;

        // Bottom Key Hint
        var hintGo = new GameObject("KeyHint");
        hintGo.transform.SetParent(innerGo.transform, false);
        var hintTxt = hintGo.AddComponent<TextMeshProUGUI>();
        hintTxt.alignment = TextAlignmentOptions.Center;
        hintTxt.fontSize = 20f;
        hintTxt.fontStyle = FontStyles.Bold;
        hintTxt.color = new Color(1f, 0.85f, 0.42f, 0.95f);
        hintTxt.text = $"[ PRESS {index + 1} OR CLICK ]";
        hintTxt.raycastTarget = false;
        var hintRect = hintTxt.rectTransform;
        hintRect.anchorMin = new Vector2(0.05f, 0.02f);
        hintRect.anchorMax = new Vector2(0.95f, 0.11f);
        hintRect.offsetMin = Vector2.zero;
        hintRect.offsetMax = Vector2.zero;

        return new CardSlotUI
        {
            Root = cardGo,
            Button = btn,
            FrameImage = frameImg,
            IconImage = iconImg,
            CategoryBadgeText = badgeTxt,
            TitleText = titleTxt,
            DescriptionText = descTxt,
            KeyHintText = hintTxt
        };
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
        buildSummaryText.color = new Color(0.92f, 0.96f, 1f, 0.9f);
        buildSummaryText.raycastTarget = false;

        var rect = buildSummaryText.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(20f, 18f);
        rect.sizeDelta = new Vector2(760f, 190f);

        RefreshBuildSummary();
    }

    private void Update()
    {
        if (!IsOpen || !canAcceptSelection) return;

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
        if (skillManager == null) return;

        if (bigCardCanvasGo == null) BuildLargeCardOverlay();

        if (IsOpen)
        {
            pendingLevelUps++;
            return;
        }

        OpenNextSelection();
    }

    private void OpenNextSelection()
    {
        List<RoguelikeUpgradeData> picks = skillManager.GetRandomChoices(3);
        if (picks.Count == 0)
        {
            ClosePanel();
            return;
        }

        currentChoices.Clear();
        currentChoices.AddRange(picks);

        IsOpen = true;
        canAcceptSelection = false;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (levelUpCanvas != null) levelUpCanvas.SetActive(false); // Hide tiny legacy cards
        bigCardCanvasGo.SetActive(true);

        // Clear any focused UI element so held Spacebar/Enter cannot trigger a button click
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        GameFeelManager.EnsureInstance().SetLevelUpPaused(true);

        var lib = SpellVisualLibrary.EnsureInstance();
        Sprite cardFrame = lib != null ? lib.medievalCardFrame : null;

        for (int i = 0; i < cardSlots.Count; i++)
        {
            var slot = cardSlots[i];
            if (i < picks.Count)
            {
                RoguelikeUpgradeData choice = picks[i];
                int capturedIndex = i;

                slot.Root.SetActive(true);
                // Keep non-interactable briefly so ongoing attack clicks don't misclick a card!
                slot.Button.interactable = false;
                slot.Button.onClick.RemoveAllListeners();
                slot.Button.onClick.AddListener(() => SelectChoice(capturedIndex));
                slot.KeyHintText.text = "...";
                slot.KeyHintText.color = new Color(0.65f, 0.68f, 0.75f, 0.7f);

                if (cardFrame != null)
                {
                    slot.FrameImage.sprite = cardFrame;
                    slot.FrameImage.color = Color.white;
                }

                Sprite icon = lib != null ? lib.GetIconForUpgrade(choice.Id) : null;
                if (icon != null)
                {
                    slot.IconImage.enabled = true;
                    slot.IconImage.sprite = icon;
                    slot.IconImage.color = Color.white;
                }
                else
                {
                    slot.IconImage.enabled = true;
                    slot.IconImage.sprite = GameFeelManager.EnsureInstance().GetSoftCircleSprite();
                    slot.IconImage.color = choice.AccentColor;
                }

                string badge = choice.Level == 0
                    ? "<color=#FFD166>[ NEW ]</color>"
                    : $"<color=#64F07A>LV {choice.Level}  ->  LV {choice.Level + 1}</color>";

                slot.CategoryBadgeText.text = $"{choice.Category}   •   {badge}";
                slot.TitleText.text = choice.Name;
                slot.TitleText.color = choice.AccentColor;
                slot.DescriptionText.text = choice.GetNextDescription();

                StartCoroutine(PopCardIn(slot.Root.transform, i * 0.06f));
            }
            else
            {
                slot.Root.SetActive(false);
            }
        }

        if (unlockRoutine != null) StopCoroutine(unlockRoutine);
        unlockRoutine = StartCoroutine(UnlockSelectionAfterGuard());
    }

    private IEnumerator UnlockSelectionAfterGuard()
    {
        // Layer 1: Brief unscaled delay while cards pop in
        yield return new WaitForSecondsRealtime(inputUnlockDelay);

        // Layer 2: Wait until player releases LMB & Spacebar (attack buttons) so held attack never misclicks!
        while (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space))
        {
            yield return null;
        }
        // One extra frame buffer after release
        yield return null;

        if (!IsOpen)
        {
            unlockRoutine = null;
            yield break;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        canAcceptSelection = true;
        for (int i = 0; i < cardSlots.Count && i < currentChoices.Count; i++)
        {
            cardSlots[i].Button.interactable = true;
            cardSlots[i].KeyHintText.text = $"[ PRESS {i + 1} OR CLICK ]";
            cardSlots[i].KeyHintText.color = new Color(1f, 0.85f, 0.42f, 0.95f);
        }
        unlockRoutine = null;
    }

    private IEnumerator PopCardIn(Transform cardTransform, float delay)
    {
        if (cardTransform == null) yield break;
        cardTransform.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        yield return Ease.Tween(0.26f, t =>
        {
            if (cardTransform != null)
            {
                cardTransform.localScale = Vector3.one * t;
            }
        }, Ease.OutBack, unscaled: true);
    }

    private void SelectChoice(int index)
    {
        if (!IsOpen || !canAcceptSelection || index < 0 || index >= currentChoices.Count) return;
        canAcceptSelection = false;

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
        canAcceptSelection = false;
        if (unlockRoutine != null)
        {
            StopCoroutine(unlockRoutine);
            unlockRoutine = null;
        }
        currentChoices.Clear();
        if (bigCardCanvasGo != null) bigCardCanvasGo.SetActive(false);
        if (levelUpCanvas != null) levelUpCanvas.SetActive(false);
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
