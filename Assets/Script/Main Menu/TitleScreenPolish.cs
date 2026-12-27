using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Polishes the MainMenu Title Screen while preserving the existing 2D diorama & BladeNSpell logo:
/// - Smooth dark-navy fade-in & cross-fade scene transition
/// - Living 2D diorama parallax (gentle idle drift + subtle mouse parallax on camera & background layers)
/// - Ambient rising ember sparks & arcane fireflies matching the flaming BladeNSpell logo
/// - Floating title logo with entrance pop + golden backdrop aura + tagline + pulsing "PRESS ENTER" prompt
/// - Staggered entrance + hover/click UIButtonJuice on Play, Leaderboard, Exit buttons
/// - Medieval Settings modal (Music & SFX volume sliders persisted to PlayerPrefs) + Controls footer strip
/// </summary>
public class TitleScreenPolish : MonoBehaviour
{
    private class FloatingEmber
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Velocity;
        public float BaseAlpha;
        public float Phase;
        public float PulseSpeed;
    }

    private Camera mainCam;
    private Vector3 camBasePos;
    private Transform bgLayer;
    private Vector3 bgBasePos;
    private Transform bgEnvLayer;
    private Vector3 bgEnvBasePos;

    private RectTransform logoRect;
    private Vector2 logoBaseAnchoredPos;
    private Vector3 logoBaseScale;
    private bool logoReady;

    private TMP_Text promptText;
    private Image fadeOverlay;
    private GameObject settingsModal;
    private GameObject controlChoiceModal;
    private RectTransform controlChoicePanelRect;
    private Slider musicSlider;
    private Slider sfxSlider;
    private TMP_Text musicValueText;
    private TMP_Text sfxValueText;
    private MedievalToggleSwitch homeTouchSwitch;
    private MedievalToggleSwitch modalTouchSwitch;
    private TMP_Text modalTouchStateText;

    private readonly List<FloatingEmber> embers = new List<FloatingEmber>();
    private readonly List<UIButtonJuice> mainMenuButtonJuices = new List<UIButtonJuice>();
    private readonly List<UIButtonJuice> topBarButtonJuices = new List<UIButtonJuice>();
    private Sprite softCircleSprite;
    private MainMenu mainMenu;
    private bool isTransitioning;

    public bool IsSettingsOpen => settingsModal != null && settingsModal.activeSelf;
    public bool IsControlChoiceOpen => controlChoiceModal != null && controlChoiceModal.activeSelf;

    private void Start()
    {
        Time.timeScale = 1f;
        mainMenu = GetComponent<MainMenu>() ?? FindFirstObjectByType<MainMenu>();
        mainCam = Camera.main;
        if (mainCam != null) camBasePos = mainCam.transform.position;

        CacheDioramaLayers();
        BuildSoftCircleSprite();
        PolishExistingMenuCanvas();
        BuildOverlayAndSettingsUI();

        StartCoroutine(PlayEntranceSequence());
    }

    private void CacheDioramaLayers()
    {
        var bgGo = GameObject.Find("BG");
        if (bgGo != null)
        {
            bgLayer = bgGo.transform;
            bgBasePos = bgLayer.position;
        }

        var bgEnvGo = GameObject.Find("bg Environment");
        if (bgEnvGo != null)
        {
            bgEnvLayer = bgEnvGo.transform;
            bgEnvBasePos = bgEnvLayer.position;
        }
    }

    private void BuildSoftCircleSprite()
    {
        Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = (x - 15.5f) / 15.5f;
                float dy = (y - 15.5f) / 15.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        softCircleSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
    }

    private void SpawnTitleEmbers(Transform uiParent)
    {
        var root = new GameObject("TitleAtmosphereEmbers");
        root.transform.SetParent(uiParent, false);
        var rootRect = root.AddComponent<RectTransform>();
        StretchFill(rootRect);

        Color[] palette =
        {
            new Color(1.00f, 0.56f, 0.16f, 1f), // Flame Ember
            new Color(1.00f, 0.82f, 0.28f, 1f), // Golden Spark
            new Color(0.35f, 0.90f, 1.00f, 1f)  // Arcane Firefly
        };

        embers.Clear();
        for (int i = 0; i < 34; i++)
        {
            var go = new GameObject($"TitleEmber_{i}");
            go.transform.SetParent(root.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));

            float size = Random.Range(8f, 22f);
            rect.sizeDelta = new Vector2(size, size);

            var img = go.AddComponent<Image>();
            img.sprite = softCircleSprite;
            img.raycastTarget = false;

            Color c = palette[i % palette.Length];
            float alpha = Random.Range(0.28f, 0.72f);
            img.color = new Color(c.r, c.g, c.b, alpha);

            embers.Add(new FloatingEmber
            {
                Rect = rect,
                Image = img,
                Velocity = new Vector2(Random.Range(-28f, 28f), Random.Range(24f, 76f)),
                BaseAlpha = alpha,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                PulseSpeed = Random.Range(2.0f, 4.2f)
            });
        }
    }

    private void PolishExistingMenuCanvas()
    {
        // IMPORTANT: Always find the MainMenu scene's own Canvas (NOT DontDestroyOnLoad SceneTransitionCanvas!)
        Canvas mainCanvas = null;
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        for (int i = 0; i < allCanvases.Length; i++)
        {
            var c = allCanvases[i];
            if (c == null || c.gameObject.scene != gameObject.scene) continue;
            if (c.GetComponentsInChildren<Button>(true).Length > 0)
            {
                mainCanvas = c;
                break;
            }
        }
        if (mainCanvas == null) return;

        // 1. Find the Title Logo Image (named "Image" or holding BladeNSpell sprite)
        Image[] images = mainCanvas.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            var img = images[i];
            if (img.GetComponent<Button>() != null) continue;
            bool isLogo = img.name == "Image" ||
                          (img.sprite != null && img.sprite.name.ToLowerInvariant().Contains("blade"));
            if (isLogo)
            {
                logoRect = img.rectTransform;
                logoBaseAnchoredPos = logoRect.anchoredPosition;
                logoBaseScale = logoRect.localScale;
                if (logoBaseScale == Vector3.zero) logoBaseScale = Vector3.one;
                break;
            }
        }

        // 2. Add rich DOTween-style UIButtonJuice to every menu button (Play, Leaderboard, Exit)
        mainMenuButtonJuices.Clear();
        Button[] buttons = mainCanvas.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            string low = btn.name.ToLowerInvariant();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (low.Contains("exit") || low.Contains("quit"))
            {
                btn.gameObject.SetActive(false);
                continue;
            }
#endif
            var juice = btn.GetComponent<UIButtonJuice>();
            if (juice == null) juice = btn.gameObject.AddComponent<UIButtonJuice>();
            bool isPrimary = low.Contains("play");
            juice.ConfigureHomeStyle(primaryCta: isPrimary, hoverSlideOffset: new Vector2(-14f, 2f));
            juice.CaptureBaseline();
            mainMenuButtonJuices.Add(juice);
        }
    }

    private GameObject overlayCanvasGo;

    private void OnDestroy()
    {
        if (overlayCanvasGo != null)
        {
            Destroy(overlayCanvasGo);
        }
    }

    private void BuildOverlayAndSettingsUI()
    {
        var canvasGo = new GameObject("TitlePolishOverlayCanvas");
        overlayCanvasGo = canvasGo;
        // Keep Overlay Canvas at scene root (Main Camera is parented under MainMenu Canvas, which collapses nested Overlay Canvas rects!)
        canvasGo.transform.SetParent(null, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // 1. Subtle cinematic dark-navy bottom & top gradient scrims (frames diorama without hiding it)
        CreateEdgeScrim(canvasGo.transform, "BottomScrim", new Vector2(0f, 0f), new Vector2(1f, 0.14f), new Color(0.03f, 0.04f, 0.08f, 0.62f));
        CreateEdgeScrim(canvasGo.transform, "TopScrim", new Vector2(0f, 0.90f), new Vector2(1f, 1f), new Color(0.03f, 0.04f, 0.08f, 0.45f));

        // 1b. Living rising embers & arcane fireflies rendered in UI space so they shine cleanly over the diorama!
        SpawnTitleEmbers(canvasGo.transform);

        // 2. Top-Left Title Edition Tagline
        var editionGo = new GameObject("EditionBadge");
        editionGo.transform.SetParent(canvasGo.transform, false);
        var editionTxt = editionGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(editionTxt, bold: true);
        editionTxt.text = "BLADENSPELL   •   ARCANE SURVIVORS EDITION";
        editionTxt.alignment = TextAlignmentOptions.Left;
        editionTxt.fontSize = 18f;
        editionTxt.characterSpacing = 3f;
        editionTxt.color = new Color(1f, 0.90f, 0.60f, 0.95f);
        editionTxt.raycastTarget = false;
        var edRect = editionTxt.rectTransform;
        edRect.anchorMin = new Vector2(0f, 1f);
        edRect.anchorMax = new Vector2(0f, 1f);
        edRect.pivot = new Vector2(0f, 1f);
        edRect.anchoredPosition = new Vector2(28f, -22f);
        edRect.sizeDelta = new Vector2(760f, 36f);

        var theme = MedievalUITheme.Load();

        // 3. Top-Right Quick Touch Joystick Pixel-Art Toggle Switch (Mediavel.png!)
        var touchPillGo = new GameObject("HomeTouchTogglePanel");
        touchPillGo.transform.SetParent(canvasGo.transform, false);
        var tBtnRect = touchPillGo.AddComponent<RectTransform>();
        tBtnRect.anchorMin = new Vector2(1f, 1f);
        tBtnRect.anchorMax = new Vector2(1f, 1f);
        tBtnRect.pivot = new Vector2(1f, 1f);
        tBtnRect.anchoredPosition = new Vector2(-224f, -16f);
        tBtnRect.sizeDelta = new Vector2(238f, 52f);

        var tBtnImg = touchPillGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(tBtnImg, theme != null ? theme.buttonWoodDark : null, new Color(0.84f, 0.76f, 0.68f, 1f), 0.35f);
        tBtnImg.raycastTarget = true;

        var tLblGo = new GameObject("Label");
        tLblGo.transform.SetParent(touchPillGo.transform, false);
        var tLbl = tLblGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(tLbl, bold: true);
        tLbl.text = "JOYSTICK";
        tLbl.alignment = TextAlignmentOptions.Left;
        tLbl.fontSize = 15f;
        tLbl.characterSpacing = 1f;
        tLbl.color = new Color(1f, 0.94f, 0.80f, 1f);
        tLbl.raycastTarget = false;
        var tLblRt = tLbl.rectTransform;
        tLblRt.anchorMin = new Vector2(0f, 0f);
        tLblRt.anchorMax = new Vector2(0.58f, 1f);
        tLblRt.offsetMin = new Vector2(18f, 0f);
        tLblRt.offsetMax = Vector2.zero;

        homeTouchSwitch = MedievalToggleSwitch.Create(touchPillGo.transform, "HomeJoystickToggle", new Vector2(72f, 34f));
        var hswRt = homeTouchSwitch.GetComponent<RectTransform>();
        hswRt.anchorMin = new Vector2(1f, 0.5f);
        hswRt.anchorMax = new Vector2(1f, 0.5f);
        hswRt.pivot = new Vector2(1f, 0.5f);
        hswRt.anchoredPosition = new Vector2(-16f, 0f);
        homeTouchSwitch.OnValueChanged += OnTouchToggleChanged;

        // Clicking anywhere on the wooden badge also flips the toggle for effortless UX!
        var badgeClickBtn = touchPillGo.AddComponent<Button>();
        badgeClickBtn.transition = Selectable.Transition.None;
        var badgeJuice = touchPillGo.AddComponent<UIButtonJuice>();
        badgeJuice.ConfigureHomeStyle(primaryCta: false, hoverSlideOffset: new Vector2(0f, -4f));
        badgeJuice.CaptureBaseline();
        topBarButtonJuices.Add(badgeJuice);
        badgeClickBtn.onClick.AddListener(() =>
        {
            bool next = !MobileControlsHUD.IsTouchEnabled();
            OnTouchToggleChanged(next);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("button click", next ? 1.04f : 0.90f, next ? 1.12f : 0.98f, 0.85f);
            }
        });

        // 3b. Top-Right Settings Button (authentic Mediavel.png wood button!)
        var settingsBtnGo = new GameObject("SettingsButton");
        settingsBtnGo.transform.SetParent(canvasGo.transform, false);
        var sBtnRect = settingsBtnGo.AddComponent<RectTransform>();
        sBtnRect.anchorMin = new Vector2(1f, 1f);
        sBtnRect.anchorMax = new Vector2(1f, 1f);
        sBtnRect.pivot = new Vector2(1f, 1f);
        sBtnRect.anchoredPosition = new Vector2(-24f, -16f);
        sBtnRect.sizeDelta = new Vector2(188f, 52f);

        var sBtnImg = settingsBtnGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(sBtnImg, theme != null ? theme.buttonWoodWarm : null, new Color(0.86f, 0.78f, 0.70f, 1f), 0.35f);
        var sBtn = settingsBtnGo.AddComponent<Button>();
        sBtn.onClick.AddListener(ToggleSettingsModal);
        var sJuice = settingsBtnGo.AddComponent<UIButtonJuice>();
        sJuice.ConfigureHomeStyle(primaryCta: false, hoverSlideOffset: new Vector2(0f, -4f));
        sJuice.CaptureBaseline();
        topBarButtonJuices.Add(sJuice);

        var sBtnTxtGo = new GameObject("Label");
        sBtnTxtGo.transform.SetParent(settingsBtnGo.transform, false);
        var sBtnTxt = sBtnTxtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(sBtnTxt, bold: true);
        sBtnTxt.text = "SETTINGS";
        sBtnTxt.alignment = TextAlignmentOptions.Center;
        sBtnTxt.fontSize = 17f;
        sBtnTxt.characterSpacing = 1.5f;
        sBtnTxt.color = new Color(1f, 0.96f, 0.86f, 1f);
        sBtnTxt.raycastTarget = false;
        StretchFill(sBtnTxt.rectTransform);

        // 4. Pulsing Bottom Prompt ("PRESS ENTER OR CLICK PLAY")
        var promptGo = new GameObject("PromptText");
        promptGo.transform.SetParent(canvasGo.transform, false);
        promptText = promptGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(promptText, bold: true);
        promptText.text = "PRESS  [ ENTER ]  OR  CLICK  PLAY  TO  BEGIN";
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.fontSize = 19f;
        promptText.characterSpacing = 3.5f;
        promptText.color = new Color(1f, 0.94f, 0.78f, 0.90f);
        promptText.raycastTarget = false;
        var pRect = promptText.rectTransform;
        pRect.anchorMin = new Vector2(0.5f, 0f);
        pRect.anchorMax = new Vector2(0.5f, 0f);
        pRect.pivot = new Vector2(0.5f, 0f);
        pRect.anchoredPosition = new Vector2(0f, 50f);
        pRect.sizeDelta = new Vector2(960f, 34f);

        // 5. Controls Footer Hint
        var ctrlGo = new GameObject("ControlsHint");
        ctrlGo.transform.SetParent(canvasGo.transform, false);
        var ctrlTxt = ctrlGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(ctrlTxt, bold: false);
        ctrlTxt.text = "WASD: Move   •   LMB / Space: Blade Slash   •   RMB: Aim Arrow   •   Hit Chests for Items   •   ESC: Pause";
        ctrlTxt.alignment = TextAlignmentOptions.Center;
        ctrlTxt.fontSize = 15f;
        ctrlTxt.enableAutoSizing = true;
        ctrlTxt.fontSizeMin = 11f;
        ctrlTxt.fontSizeMax = 15f;
        ctrlTxt.textWrappingMode = TextWrappingModes.NoWrap;
        ctrlTxt.color = new Color(0.92f, 0.90f, 0.84f, 0.86f);
        ctrlTxt.raycastTarget = false;
        var cRect = ctrlTxt.rectTransform;
        cRect.anchorMin = new Vector2(0.08f, 0f);
        cRect.anchorMax = new Vector2(0.92f, 0f);
        cRect.pivot = new Vector2(0.5f, 0f);
        cRect.offsetMin = new Vector2(0f, 14f);
        cRect.offsetMax = new Vector2(0f, 42f);

        // 6. Settings Modal (Hidden by default)
        BuildSettingsModal(canvasGo.transform);

        // 6b. First-Launch Control Mode Choice Alert (Keyboard & Mouse vs Touch Joystick)
        BuildControlChoiceModal(canvasGo.transform);

        // 7. Fullscreen Cross-Fade Overlay (starts opaque dark-navy and fades in cleanly!)
        var fadeGo = new GameObject("SceneFadeOverlay");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        fadeOverlay = fadeGo.AddComponent<Image>();
        fadeOverlay.color = new Color(0.03f, 0.04f, 0.08f, 1f);
        fadeOverlay.raycastTarget = false;
        StretchFill(fadeOverlay.rectTransform);
    }

    private void BuildSettingsModal(Transform parent)
    {
        settingsModal = new GameObject("SettingsModal");
        settingsModal.transform.SetParent(parent, false);
        StretchFill(settingsModal.AddComponent<RectTransform>());

        var dim = settingsModal.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.07f, 0.78f);

        var theme = MedievalUITheme.Load();
        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(settingsModal.transform, false);
        var panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(680f, 520f);
        panelRect.anchoredPosition = Vector2.zero;

        var panelImg = panelGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(panelImg, theme != null ? theme.modalBoardRivets : null, Color.white, 0.22f);

        // Dark Wood Header Ribbon behind title (high-contrast gold on dark wood, zero bright-on-bright!)
        var headerRibbon = new GameObject("HeaderRibbon");
        headerRibbon.transform.SetParent(panelGo.transform, false);
        var hrRt = headerRibbon.AddComponent<RectTransform>();
        hrRt.anchorMin = new Vector2(0.5f, 1f);
        hrRt.anchorMax = new Vector2(0.5f, 1f);
        hrRt.pivot = new Vector2(0.5f, 1f);
        hrRt.anchoredPosition = new Vector2(0f, -44f);
        hrRt.sizeDelta = new Vector2(360f, 58f);
        var hrImg = headerRibbon.AddComponent<Image>();
        MedievalUITheme.ApplySliced(hrImg, theme != null ? theme.ribbonBanner : null, Color.white, 0.36f);
        hrImg.raycastTarget = false;

        var titleGo = new GameObject("SettingsTitle");
        titleGo.transform.SetParent(headerRibbon.transform, false);
        var titleTxt = titleGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(titleTxt, bold: true);
        titleTxt.text = "SETTINGS";
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontSize = 27f;
        titleTxt.characterSpacing = 2.5f;
        titleTxt.color = new Color(1f, 0.90f, 0.56f, 1f);
        StretchFill(titleTxt.rectTransform);

        // Clean Dark-Stained Wooden Inset Tray behind all settings rows (100% readable ivory/gold on dark wood!)
        var trayGo = new GameObject("SettingsInsetTray");
        trayGo.transform.SetParent(panelGo.transform, false);
        var trayRt = trayGo.AddComponent<RectTransform>();
        trayRt.anchorMin = new Vector2(0.5f, 0.5f);
        trayRt.anchorMax = new Vector2(0.5f, 0.5f);
        trayRt.anchoredPosition = new Vector2(0f, -2f);
        trayRt.sizeDelta = new Vector2(586f, 256f);
        var trayImg = trayGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(trayImg, theme != null ? theme.wideWoodBox : null, new Color(0.32f, 0.21f, 0.15f, 0.96f), 0.30f);
        trayImg.raycastTarget = false;

        float initMusic = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : PlayerPrefs.GetFloat("MusicVolume", 0.75f);
        float initSfx = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : PlayerPrefs.GetFloat("SFXVolume", 0.9f);

        (musicSlider, musicValueText) = CreateVolumeRow(trayGo.transform, "MUSIC VOLUME", 78f, initMusic, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(val);
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        (sfxSlider, sfxValueText) = CreateVolumeRow(trayGo.transform, "SFX VOLUME", 2f, initSfx, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(val);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        // Touch Joystick Toggle Switch Row inside Dark-Stained Wooden Inset Tray
        var modalTouchRow = new GameObject("ModalTouchToggleRow");
        modalTouchRow.transform.SetParent(trayGo.transform, false);
        var mtRect = modalTouchRow.AddComponent<RectTransform>();
        mtRect.anchorMin = new Vector2(0.5f, 0.5f);
        mtRect.anchorMax = new Vector2(0.5f, 0.5f);
        mtRect.sizeDelta = new Vector2(520f, 48f);
        mtRect.anchoredPosition = new Vector2(0f, -74f);

        var mtLblGo = new GameObject("Label");
        mtLblGo.transform.SetParent(modalTouchRow.transform, false);
        var mtLbl = mtLblGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(mtLbl, bold: true);
        mtLbl.text = "MOBILE JOYSTICK";
        mtLbl.alignment = TextAlignmentOptions.Left;
        mtLbl.fontSize = 19f;
        mtLbl.color = new Color(1.00f, 0.96f, 0.88f, 1f);
        mtLbl.raycastTarget = false;
        var mtlRt = mtLbl.rectTransform;
        mtlRt.anchorMin = new Vector2(0f, 0f);
        mtlRt.anchorMax = new Vector2(0.58f, 1f);
        mtlRt.offsetMin = Vector2.zero;
        mtlRt.offsetMax = Vector2.zero;

        var mtStateGo = new GameObject("StateLabel");
        mtStateGo.transform.SetParent(modalTouchRow.transform, false);
        modalTouchStateText = mtStateGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(modalTouchStateText, bold: true);
        modalTouchStateText.alignment = TextAlignmentOptions.Right;
        modalTouchStateText.fontSize = 19f;
        modalTouchStateText.color = new Color(1.00f, 0.88f, 0.48f, 1f);
        modalTouchStateText.raycastTarget = false;
        var mtsRt = modalTouchStateText.rectTransform;
        mtsRt.anchorMin = new Vector2(0.84f, 0f);
        mtsRt.anchorMax = new Vector2(1f, 1f);
        mtsRt.offsetMin = Vector2.zero;
        mtsRt.offsetMax = Vector2.zero;

        modalTouchSwitch = MedievalToggleSwitch.Create(modalTouchRow.transform, "ModalJoystickToggle", new Vector2(82f, 38f), modalTouchStateText);
        var mswRt = modalTouchSwitch.GetComponent<RectTransform>();
        mswRt.anchorMin = new Vector2(0.82f, 0.5f);
        mswRt.anchorMax = new Vector2(0.82f, 0.5f);
        mswRt.pivot = new Vector2(1f, 0.5f);
        mswRt.anchoredPosition = Vector2.zero;
        modalTouchSwitch.OnValueChanged += OnTouchToggleChanged;

        RefreshTouchToggles(instant: true);

        // Close button (Mediavel.png wood button)
        var closeGo = new GameObject("CloseSettingsButton");
        closeGo.transform.SetParent(panelGo.transform, false);
        var cRect = closeGo.AddComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0.5f, 0f);
        cRect.anchorMax = new Vector2(0.5f, 0f);
        cRect.pivot = new Vector2(0.5f, 0f);
        cRect.anchoredPosition = new Vector2(0f, 44f);
        cRect.sizeDelta = new Vector2(220f, 54f);

        var cImg = closeGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(cImg, theme != null ? theme.buttonWoodWarm : null, new Color(0.84f, 0.76f, 0.68f, 1f), 0.30f);
        var cBtn = closeGo.AddComponent<Button>();
        cBtn.onClick.AddListener(ToggleSettingsModal);
        closeGo.AddComponent<UIButtonJuice>();

        var cTxtGo = new GameObject("Label");
        cTxtGo.transform.SetParent(closeGo.transform, false);
        var cTxt = cTxtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(cTxt, bold: true);
        cTxt.text = "CLOSE";
        cTxt.alignment = TextAlignmentOptions.Center;
        cTxt.fontSize = 20f;
        cTxt.color = new Color(1f, 0.96f, 0.86f, 1f);
        cTxt.raycastTarget = false;
        StretchFill(cTxt.rectTransform);

        settingsModal.SetActive(false);
    }

    private void BuildControlChoiceModal(Transform parent)
    {
        controlChoiceModal = new GameObject("ControlChoiceModal");
        controlChoiceModal.transform.SetParent(parent, false);
        StretchFill(controlChoiceModal.AddComponent<RectTransform>());

        var dim = controlChoiceModal.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.07f, 0.80f);
        dim.raycastTarget = true;

        var theme = MedievalUITheme.Load();
        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(controlChoiceModal.transform, false);
        controlChoicePanelRect = panelGo.AddComponent<RectTransform>();
        controlChoicePanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        controlChoicePanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        controlChoicePanelRect.sizeDelta = new Vector2(780f, 440f);
        controlChoicePanelRect.anchoredPosition = Vector2.zero;

        var panelImg = panelGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(panelImg, theme != null ? theme.modalBoardRivets : null, Color.white, 0.22f);

        // Header Ribbon
        var headerRibbon = new GameObject("HeaderRibbon");
        headerRibbon.transform.SetParent(panelGo.transform, false);
        var hrRt = headerRibbon.AddComponent<RectTransform>();
        hrRt.anchorMin = new Vector2(0.5f, 1f);
        hrRt.anchorMax = new Vector2(0.5f, 1f);
        hrRt.pivot = new Vector2(0.5f, 1f);
        hrRt.anchoredPosition = new Vector2(0f, -40f);
        hrRt.sizeDelta = new Vector2(460f, 58f);
        var hrImg = headerRibbon.AddComponent<Image>();
        MedievalUITheme.ApplySliced(hrImg, theme != null ? theme.ribbonBanner : null, Color.white, 0.36f);
        hrImg.raycastTarget = false;

        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(headerRibbon.transform, false);
        var titleTxt = titleGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(titleTxt, bold: true);
        titleTxt.text = "CHOOSE CONTROLS";
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontSize = 26f;
        titleTxt.characterSpacing = 2.2f;
        titleTxt.color = new Color(1f, 0.90f, 0.56f, 1f);
        StretchFill(titleTxt.rectTransform);

        // Dark-Stained Wooden Inset Tray with crystal-clear instructions
        var trayGo = new GameObject("InfoTray");
        trayGo.transform.SetParent(panelGo.transform, false);
        var trayRt = trayGo.AddComponent<RectTransform>();
        trayRt.anchorMin = new Vector2(0.5f, 0.5f);
        trayRt.anchorMax = new Vector2(0.5f, 0.5f);
        trayRt.anchoredPosition = new Vector2(0f, 22f);
        trayRt.sizeDelta = new Vector2(680f, 146f);
        var trayImg = trayGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(trayImg, theme != null ? theme.wideWoodBox : null, new Color(0.30f, 0.19f, 0.14f, 0.97f), 0.30f);
        trayImg.raycastTarget = false;

        var qGo = new GameObject("Question");
        qGo.transform.SetParent(trayGo.transform, false);
        var qTxt = qGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(qTxt, bold: true);
        qTxt.text = "USE ON-SCREEN VIRTUAL JOYSTICK?";
        qTxt.alignment = TextAlignmentOptions.Center;
        qTxt.fontSize = 23f;
        qTxt.color = new Color(1f, 0.93f, 0.64f, 1f);
        qTxt.raycastTarget = false;
        var qRt = qTxt.rectTransform;
        qRt.anchorMin = new Vector2(0.05f, 0.54f);
        qRt.anchorMax = new Vector2(0.95f, 0.92f);
        qRt.offsetMin = Vector2.zero;
        qRt.offsetMax = Vector2.zero;

        var hintGo = new GameObject("Hint");
        hintGo.transform.SetParent(trayGo.transform, false);
        var hintTxt = hintGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(hintTxt, bold: false);
        hintTxt.text = "Turn OFF for a clean Keyboard & Mouse screen, or ON for Mobile / Touch.\nYou can toggle JOYSTICK anytime from the Home screen or Pause Menu.";
        hintTxt.alignment = TextAlignmentOptions.Center;
        hintTxt.fontSize = 17f;
        hintTxt.enableAutoSizing = true;
        hintTxt.fontSizeMin = 13f;
        hintTxt.fontSizeMax = 17f;
        hintTxt.color = new Color(0.98f, 0.95f, 0.88f, 0.96f);
        hintTxt.raycastTarget = false;
        var hRt = hintTxt.rectTransform;
        hRt.anchorMin = new Vector2(0.05f, 0.08f);
        hRt.anchorMax = new Vector2(0.95f, 0.56f);
        hRt.offsetMin = Vector2.zero;
        hRt.offsetMax = Vector2.zero;

        // Horizontal Button Row (LayoutGroup-safe with UIButtonJuice!)
        var btnRowGo = new GameObject("ChoiceButtonsRow");
        btnRowGo.transform.SetParent(panelGo.transform, false);
        var rowRt = btnRowGo.AddComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0.5f, 0f);
        rowRt.anchorMax = new Vector2(0.5f, 0f);
        rowRt.pivot = new Vector2(0.5f, 0f);
        rowRt.anchoredPosition = new Vector2(0f, 54f);
        rowRt.sizeDelta = new Vector2(680f, 88f);

        var hlg = btnRowGo.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 28f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        CreateControlChoiceButton(
            btnRowGo.transform,
            "KeyboardMouseBtn",
            "KEYBOARD & MOUSE",
            "Joystick OFF  •  [ Press 1 ]",
            theme != null ? theme.buttonWoodWarm : null,
            new Color(0.92f, 0.86f, 0.78f, 1f),
            () => SelectInitialControlMode(useJoystick: false)
        );

        CreateControlChoiceButton(
            btnRowGo.transform,
            "TouchJoystickBtn",
            "TOUCH / JOYSTICK",
            "Joystick ON  •  [ Press 2 ]",
            theme != null ? theme.buttonWoodDark : null,
            new Color(0.86f, 0.92f, 0.98f, 1f),
            () => SelectInitialControlMode(useJoystick: true)
        );

        controlChoiceModal.SetActive(false);
    }

    private void CreateControlChoiceButton(
        Transform parent, string name, string mainTitle, string subLabel,
        Sprite sprite, Color tint, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var img = go.AddComponent<Image>();
        MedievalUITheme.ApplySliced(img, sprite, tint, 0.30f);

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        go.AddComponent<UIButtonJuice>();

        var titleGo = new GameObject("MainTitle");
        titleGo.transform.SetParent(go.transform, false);
        var tTxt = titleGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(tTxt, bold: true);
        tTxt.text = mainTitle;
        tTxt.alignment = TextAlignmentOptions.Center;
        tTxt.fontSize = 21f;
        tTxt.color = new Color(1f, 0.96f, 0.84f, 1f);
        tTxt.raycastTarget = false;
        var tRt = tTxt.rectTransform;
        tRt.anchorMin = new Vector2(0.04f, 0.44f);
        tRt.anchorMax = new Vector2(0.96f, 0.90f);
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;

        var subGo = new GameObject("SubLabel");
        subGo.transform.SetParent(go.transform, false);
        var sTxt = subGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(sTxt, bold: false);
        sTxt.text = subLabel;
        sTxt.alignment = TextAlignmentOptions.Center;
        sTxt.fontSize = 14f;
        sTxt.color = new Color(1f, 0.88f, 0.56f, 0.95f);
        sTxt.raycastTarget = false;
        var sRt = sTxt.rectTransform;
        sRt.anchorMin = new Vector2(0.04f, 0.10f);
        sRt.anchorMax = new Vector2(0.96f, 0.44f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;
    }

    public void ShowControlChoiceModal()
    {
        if (controlChoiceModal == null) return;
        controlChoiceModal.SetActive(true);
        if (controlChoicePanelRect != null)
        {
            StartCoroutine(PopInControlChoiceCoroutine());
        }
    }

    private IEnumerator PopInControlChoiceCoroutine()
    {
        if (controlChoicePanelRect == null) yield break;
        controlChoicePanelRect.localScale = Vector3.one * 0.82f;
        yield return Ease.Tween(0.28f, t =>
        {
            if (controlChoicePanelRect != null)
                controlChoicePanelRect.localScale = Vector3.LerpUnclamped(Vector3.one * 0.82f, Vector3.one, t);
        }, Ease.OutBack, unscaled: true);
        if (controlChoicePanelRect != null) controlChoicePanelRect.localScale = Vector3.one;
    }

    private void SelectInitialControlMode(bool useJoystick)
    {
        MobileControlsHUD.SetTouchEnabled(useJoystick);
        RefreshTouchToggles(instant: false);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", useJoystick ? 1.04f : 0.94f, useJoystick ? 1.12f : 1.02f, 0.9f);
        }
        if (controlChoiceModal != null)
        {
            controlChoiceModal.SetActive(false);
        }
    }

    private (Slider, TMP_Text) CreateVolumeRow(Transform parent, string label, float posY, float initialValue, UnityEngine.Events.UnityAction<float> onChanged)
    {
        var rowGo = new GameObject(label);
        rowGo.transform.SetParent(parent, false);
        var rowRect = rowGo.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = new Vector2(520f, 62f);
        rowRect.anchoredPosition = new Vector2(0f, posY);

        // Crisp warm ivory & gold text inside the dark-stained wooden inset tray (razor-sharp legibility!)
        var lblGo = new GameObject("Label");
        lblGo.transform.SetParent(rowGo.transform, false);
        var lblTxt = lblGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(lblTxt, bold: true);
        lblTxt.text = label;
        lblTxt.alignment = TextAlignmentOptions.Left;
        lblTxt.fontSize = 19f;
        lblTxt.color = new Color(1.00f, 0.96f, 0.88f, 1f);
        var lRect = lblTxt.rectTransform;
        lRect.anchorMin = new Vector2(0f, 0.54f);
        lRect.anchorMax = new Vector2(0.75f, 1f);
        lRect.offsetMin = Vector2.zero;
        lRect.offsetMax = Vector2.zero;

        var valGo = new GameObject("Percent");
        valGo.transform.SetParent(rowGo.transform, false);
        var valTxt = valGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(valTxt, bold: true);
        valTxt.text = $"{Mathf.RoundToInt(initialValue * 100f)}%";
        valTxt.alignment = TextAlignmentOptions.Right;
        valTxt.fontSize = 19f;
        valTxt.color = new Color(1.00f, 0.88f, 0.48f, 1f);
        var vRect = valTxt.rectTransform;
        vRect.anchorMin = new Vector2(0.75f, 0.55f);
        vRect.anchorMax = new Vector2(1f, 1f);
        vRect.offsetMin = Vector2.zero;
        vRect.offsetMax = Vector2.zero;

        // Slider
        var sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(rowGo.transform, false);
        var sRect = sliderGo.AddComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0f, 0.05f);
        sRect.anchorMax = new Vector2(1f, 0.45f);
        sRect.offsetMin = Vector2.zero;
        sRect.offsetMax = Vector2.zero;

        var theme = MedievalUITheme.Load();
        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(sliderGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bgImg, theme != null ? theme.barFrame : null, Color.white, 0.45f);
        StretchFill(bgImg.rectTransform);

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        StretchFill(faRt);
        faRt.offsetMin = new Vector2(6f, 5f);
        faRt.offsetMax = new Vector2(-6f, -5f);

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(fillArea.transform, false);
        var fillImg = fillGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(fillImg, theme != null ? theme.barFillGold : null, Color.white, 0.45f);
        StretchFill(fillImg.rectTransform);

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderGo.transform, false);
        StretchFill(handleArea.AddComponent<RectTransform>());

        var handleGo = new GameObject("Handle");
        handleGo.transform.SetParent(handleArea.transform, false);
        var handleImg = handleGo.AddComponent<Image>();
        if (theme != null && theme.sliderKnob != null)
        {
            handleImg.sprite = theme.sliderKnob;
            handleImg.preserveAspect = true;
            handleImg.color = Color.white;
        }
        else
        {
            handleImg.color = new Color(1f, 0.84f, 0.36f, 1f);
        }
        var hRect = handleImg.rectTransform;
        hRect.sizeDelta = new Vector2(32f, 32f);

        var slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = fillImg.rectTransform;
        slider.handleRect = hRect;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialValue;
        slider.onValueChanged.AddListener(onChanged);

        return (slider, valTxt);
    }

    private void OnTouchToggleChanged(bool enabled)
    {
        MobileControlsHUD.SetTouchEnabled(enabled);
        RefreshTouchToggles(instant: false);
    }

    private void RefreshTouchToggles(bool instant)
    {
        bool on = MobileControlsHUD.IsTouchEnabled();
        if (homeTouchSwitch != null) homeTouchSwitch.SetState(on, notify: false, instant: instant);
        if (modalTouchSwitch != null) modalTouchSwitch.SetState(on, notify: false, instant: instant);
        if (modalTouchStateText != null) modalTouchStateText.text = on ? "ON" : "OFF";
    }

    public void ToggleSettingsModal()
    {
        if (settingsModal == null) return;
        bool open = !settingsModal.activeSelf;
        if (open) RefreshTouchToggles(instant: true);
        settingsModal.SetActive(open);
    }

    private IEnumerator PlayEntranceSequence()
    {
        // Fade in from dark navy
        if (fadeOverlay != null)
        {
            yield return Ease.Tween(0.45f, t =>
            {
                fadeOverlay.color = new Color(0.03f, 0.04f, 0.08f, 1f - t);
            }, Ease.OutCubic, unscaled: true);
            fadeOverlay.color = new Color(0.03f, 0.04f, 0.08f, 0f);
        }

        // Staggered DOTween-style slide-in + OutBack pop on Home buttons!
        for (int i = 0; i < mainMenuButtonJuices.Count; i++)
        {
            if (mainMenuButtonJuices[i] != null)
            {
                mainMenuButtonJuices[i].PlayEntranceSlide(new Vector2(260f, 0f), delay: 0.08f + i * 0.09f, duration: 0.44f);
            }
        }
        for (int i = 0; i < topBarButtonJuices.Count; i++)
        {
            if (topBarButtonJuices[i] != null)
            {
                topBarButtonJuices[i].PlayEntranceSlide(new Vector2(0f, 70f), delay: 0.16f + i * 0.08f, duration: 0.38f);
            }
        }

        // Logo pop-in
        if (logoRect != null)
        {
            logoRect.localScale = Vector3.zero;
            yield return Ease.Tween(0.42f, t =>
            {
                if (logoRect != null) logoRect.localScale = logoBaseScale * t;
            }, Ease.OutBack, unscaled: true);
            if (logoRect != null) logoRect.localScale = logoBaseScale;
            logoReady = true;
        }

        // First-launch Control Mode Alert so players immediately choose Keyboard & Mouse vs Touch Joystick
        if (!MobileControlsHUD.HasShownControlPrompt())
        {
            ShowControlChoiceModal();
        }
    }

    public void FadeAndLoadScene(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(FadeOutAndLoad(sceneName));
    }

    private IEnumerator FadeOutAndLoad(string sceneName)
    {
        isTransitioning = true;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 0.96f, 1.05f, 0.9f);
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.raycastTarget = true;
            yield return Ease.Tween(0.32f, t =>
            {
                fadeOverlay.color = new Color(0.03f, 0.04f, 0.08f, t);
            }, Ease.OutCubic, unscaled: true);
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // 1. Living 2D Diorama Parallax (gentle idle sway + smooth mouse parallax)
        if (mainCam != null)
        {
            Vector2 normMouse = Vector2.zero;
            if (Screen.width > 0 && Screen.height > 0)
            {
                normMouse.x = Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f);
                normMouse.y = Mathf.Clamp((Input.mousePosition.y / Screen.height - 0.5f) * 2f, -1f, 1f);
            }

            Vector3 idleSway = new Vector3(Mathf.Sin(t * 0.45f) * 0.28f, Mathf.Cos(t * 0.35f) * 0.14f, 0f);
            Vector3 mouseOffset = new Vector3(normMouse.x * 0.45f, normMouse.y * 0.25f, 0f);
            Vector3 desiredCam = camBasePos + idleSway + mouseOffset;
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, desiredCam, Time.unscaledDeltaTime * 3.5f);

            Vector3 camDelta = mainCam.transform.position - camBasePos;
            if (bgLayer != null) bgLayer.position = bgBasePos + new Vector3(camDelta.x * 0.55f, camDelta.y * 0.45f, 0f);
            if (bgEnvLayer != null) bgEnvLayer.position = bgEnvBasePos + new Vector3(camDelta.x * 0.30f, camDelta.y * 0.22f, 0f);
        }

        // 2. Gentle Logo Breathing Float
        if (logoReady && logoRect != null)
        {
            float bobY = Mathf.Sin(t * 1.9f) * 8f;
            float breath = 1f + Mathf.Sin(t * 1.35f) * 0.022f;
            logoRect.anchoredPosition = logoBaseAnchoredPos + new Vector2(0f, bobY);
            logoRect.localScale = logoBaseScale * breath;
        }

        // 3. Pulsing Prompt Text (game-shell.md: 0.45 <-> 1.0 over ~1.6s unscaled)
        if (promptText != null)
        {
            float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * 3.9f));
            Color c = promptText.color;
            c.a = pulse;
            promptText.color = c;
        }

        // 4. Rising Title Embers & Arcane Fireflies (UI Overlay space)
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < embers.Count; i++)
        {
            var e = embers[i];
            if (e.Rect == null) continue;

            Vector2 p = e.Rect.anchoredPosition;
            p.x += (e.Velocity.x + Mathf.Sin(t * 1.6f + e.Phase) * 18f) * dt;
            p.y += e.Velocity.y * dt;

            if (p.y > 580f)
            {
                p.y = -580f;
                p.x = Random.Range(-960f, 960f);
            }
            if (p.x > 1020f) p.x = -1020f;
            else if (p.x < -1020f) p.x = 1020f;

            e.Rect.anchoredPosition = p;

            if (e.Image != null)
            {
                Color c = e.Image.color;
                c.a = e.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(t * e.PulseSpeed + e.Phase));
                e.Image.color = c;
            }
        }

        // 5. Keyboard Shortcuts: First-launch Control Choice (1/2), ESC toggles Settings, Enter/Space starts game!
        if (IsControlChoiceOpen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                SelectInitialControlMode(useJoystick: false);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                SelectInitialControlMode(useJoystick: true);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && IsSettingsOpen)
        {
            ToggleSettingsModal();
            return;
        }

        if (!isTransitioning && !IsSettingsOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
        {
            if (mainMenu != null)
            {
                mainMenu.PlayGame("InGame");
            }
            else
            {
                FadeAndLoadScene("InGame");
            }
        }
    }

    private static void CreateEdgeScrim(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        var rect = img.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchFill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
