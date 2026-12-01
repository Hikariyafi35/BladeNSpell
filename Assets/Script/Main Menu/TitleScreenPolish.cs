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
        public Transform Transform;
        public SpriteRenderer Renderer;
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
    private Slider musicSlider;
    private Slider sfxSlider;
    private TMP_Text musicValueText;
    private TMP_Text sfxValueText;

    private readonly List<FloatingEmber> embers = new List<FloatingEmber>();
    private Sprite softCircleSprite;
    private MainMenu mainMenu;
    private bool isTransitioning;

    public bool IsSettingsOpen => settingsModal != null && settingsModal.activeSelf;

    private void Start()
    {
        Time.timeScale = 1f;
        mainMenu = GetComponent<MainMenu>() ?? FindFirstObjectByType<MainMenu>();
        mainCam = Camera.main;
        if (mainCam != null) camBasePos = mainCam.transform.position;

        CacheDioramaLayers();
        BuildSoftCircleSprite();
        SpawnTitleEmbers();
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

    private void SpawnTitleEmbers()
    {
        var root = new GameObject("TitleAtmosphereEmbers");
        root.transform.SetParent(transform, false);

        Color[] palette =
        {
            new Color(1.00f, 0.56f, 0.16f, 1f), // Flame Ember
            new Color(1.00f, 0.82f, 0.28f, 1f), // Golden Spark
            new Color(0.35f, 0.90f, 1.00f, 1f)  // Arcane Firefly
        };

        for (int i = 0; i < 34; i++)
        {
            var go = new GameObject($"TitleEmber_{i}");
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(
                camBasePos.x + Random.Range(-11f, 11f),
                camBasePos.y + Random.Range(-6.5f, 6.5f),
                0f
            );

            float scale = Random.Range(0.14f, 0.42f);
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = softCircleSprite;
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 30;

            Color c = palette[i % palette.Length];
            float alpha = Random.Range(0.32f, 0.78f);
            sr.color = new Color(c.r, c.g, c.b, alpha);

            embers.Add(new FloatingEmber
            {
                Transform = go.transform,
                Renderer = sr,
                Velocity = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(0.35f, 1.15f)),
                BaseAlpha = alpha,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                PulseSpeed = Random.Range(2.0f, 4.2f)
            });
        }
    }

    private void PolishExistingMenuCanvas()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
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

        // 2. Add UIButtonJuice to every menu button (Play, Leaderboard, Exit)
        Button[] buttons = mainCanvas.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            var juice = btn.GetComponent<UIButtonJuice>() ?? btn.gameObject.AddComponent<UIButtonJuice>();
            juice.CaptureBaseline();
        }
    }

    private void BuildOverlayAndSettingsUI()
    {
        var canvasGo = new GameObject("TitlePolishOverlayCanvas");
        canvasGo.transform.SetParent(transform, false);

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

        // 2. Top-Left Title Edition Tagline
        var editionGo = new GameObject("EditionBadge");
        editionGo.transform.SetParent(canvasGo.transform, false);
        var editionTxt = editionGo.AddComponent<TextMeshProUGUI>();
        editionTxt.text = "BLADENSPELL   •   ARCANE SURVIVORS EDITION";
        editionTxt.alignment = TextAlignmentOptions.Left;
        editionTxt.fontSize = 20f;
        editionTxt.fontStyle = FontStyles.Bold;
        editionTxt.characterSpacing = 4f;
        editionTxt.color = new Color(1f, 0.84f, 0.42f, 0.92f);
        editionTxt.raycastTarget = false;
        var edRect = editionTxt.rectTransform;
        edRect.anchorMin = new Vector2(0f, 1f);
        edRect.anchorMax = new Vector2(0f, 1f);
        edRect.pivot = new Vector2(0f, 1f);
        edRect.anchoredPosition = new Vector2(28f, -22f);
        edRect.sizeDelta = new Vector2(760f, 36f);

        // 3. Top-Right Settings Button (Music & SFX Volume)
        var settingsBtnGo = new GameObject("SettingsButton");
        settingsBtnGo.transform.SetParent(canvasGo.transform, false);
        var sBtnRect = settingsBtnGo.AddComponent<RectTransform>();
        sBtnRect.anchorMin = new Vector2(1f, 1f);
        sBtnRect.anchorMax = new Vector2(1f, 1f);
        sBtnRect.pivot = new Vector2(1f, 1f);
        sBtnRect.anchoredPosition = new Vector2(-28f, -18f);
        sBtnRect.sizeDelta = new Vector2(180f, 46f);

        var sBtnImg = settingsBtnGo.AddComponent<Image>();
        sBtnImg.color = new Color(0.08f, 0.10f, 0.18f, 0.86f);
        var sBtn = settingsBtnGo.AddComponent<Button>();
        sBtn.onClick.AddListener(ToggleSettingsModal);
        settingsBtnGo.AddComponent<UIButtonJuice>();

        var sBtnTxtGo = new GameObject("Label");
        sBtnTxtGo.transform.SetParent(settingsBtnGo.transform, false);
        var sBtnTxt = sBtnTxtGo.AddComponent<TextMeshProUGUI>();
        sBtnTxt.text = "SETTINGS";
        sBtnTxt.alignment = TextAlignmentOptions.Center;
        sBtnTxt.fontSize = 21f;
        sBtnTxt.fontStyle = FontStyles.Bold;
        sBtnTxt.characterSpacing = 3f;
        sBtnTxt.color = new Color(0.95f, 0.96f, 1f, 1f);
        sBtnTxt.raycastTarget = false;
        StretchFill(sBtnTxt.rectTransform);

        // 4. Pulsing Bottom Prompt ("PRESS ENTER OR CLICK PLAY")
        var promptGo = new GameObject("PromptText");
        promptGo.transform.SetParent(canvasGo.transform, false);
        promptText = promptGo.AddComponent<TextMeshProUGUI>();
        promptText.text = "PRESS  [ ENTER ]  OR  CLICK  PLAY  TO  BEGIN";
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.fontSize = 22f;
        promptText.fontStyle = FontStyles.Bold;
        promptText.characterSpacing = 4.5f;
        promptText.color = new Color(1f, 0.94f, 0.78f, 0.85f);
        promptText.raycastTarget = false;
        var pRect = promptText.rectTransform;
        pRect.anchorMin = new Vector2(0.5f, 0f);
        pRect.anchorMax = new Vector2(0.5f, 0f);
        pRect.pivot = new Vector2(0.5f, 0f);
        pRect.anchoredPosition = new Vector2(0f, 52f);
        pRect.sizeDelta = new Vector2(960f, 38f);

        // 5. Controls Footer Hint
        var ctrlGo = new GameObject("ControlsHint");
        ctrlGo.transform.SetParent(canvasGo.transform, false);
        var ctrlTxt = ctrlGo.AddComponent<TextMeshProUGUI>();
        ctrlTxt.text = "WASD: Move   •   LMB / Space: Blade Slash   •   RMB: Aim Arrow   •   F: Arcane Bomb   •   ESC: Pause";
        ctrlTxt.alignment = TextAlignmentOptions.Center;
        ctrlTxt.fontSize = 17f;
        ctrlTxt.color = new Color(0.78f, 0.84f, 0.94f, 0.78f);
        ctrlTxt.raycastTarget = false;
        var cRect = ctrlTxt.rectTransform;
        cRect.anchorMin = new Vector2(0.5f, 0f);
        cRect.anchorMax = new Vector2(0.5f, 0f);
        cRect.pivot = new Vector2(0.5f, 0f);
        cRect.anchoredPosition = new Vector2(0f, 16f);
        cRect.sizeDelta = new Vector2(1280f, 30f);

        // 6. Settings Modal (Hidden by default)
        BuildSettingsModal(canvasGo.transform);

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

        var panelGo = new GameObject("Panel");
        panelGo.transform.SetParent(settingsModal.transform, false);
        var panelRect = panelGo.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(640f, 410f);
        panelRect.anchoredPosition = Vector2.zero;

        var panelImg = panelGo.AddComponent<Image>();
        panelImg.color = new Color(0.09f, 0.11f, 0.19f, 0.96f);

        var titleGo = new GameObject("SettingsTitle");
        titleGo.transform.SetParent(panelGo.transform, false);
        var titleTxt = titleGo.AddComponent<TextMeshProUGUI>();
        titleTxt.text = "AUDIO SETTINGS";
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.fontSize = 34f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.characterSpacing = 4f;
        titleTxt.color = new Color(1f, 0.80f, 0.28f, 1f);
        var tRect = titleTxt.rectTransform;
        tRect.anchorMin = new Vector2(0.5f, 1f);
        tRect.anchorMax = new Vector2(0.5f, 1f);
        tRect.pivot = new Vector2(0.5f, 1f);
        tRect.anchoredPosition = new Vector2(0f, -26f);
        tRect.sizeDelta = new Vector2(540f, 52f);

        float initMusic = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : PlayerPrefs.GetFloat("MusicVolume", 0.75f);
        float initSfx = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : PlayerPrefs.GetFloat("SFXVolume", 0.9f);

        (musicSlider, musicValueText) = CreateVolumeRow(panelGo.transform, "MUSIC VOLUME", 46f, initMusic, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(val);
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        (sfxSlider, sfxValueText) = CreateVolumeRow(panelGo.transform, "SFX VOLUME", -42f, initSfx, val =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(val);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        });

        // Close button
        var closeGo = new GameObject("CloseSettingsButton");
        closeGo.transform.SetParent(panelGo.transform, false);
        var cRect = closeGo.AddComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0.5f, 0f);
        cRect.anchorMax = new Vector2(0.5f, 0f);
        cRect.pivot = new Vector2(0.5f, 0f);
        cRect.anchoredPosition = new Vector2(0f, 28f);
        cRect.sizeDelta = new Vector2(220f, 54f);

        var cImg = closeGo.AddComponent<Image>();
        cImg.color = new Color(0.86f, 0.56f, 0.16f, 1f);
        var cBtn = closeGo.AddComponent<Button>();
        cBtn.onClick.AddListener(ToggleSettingsModal);
        closeGo.AddComponent<UIButtonJuice>();

        var cTxtGo = new GameObject("Label");
        cTxtGo.transform.SetParent(closeGo.transform, false);
        var cTxt = cTxtGo.AddComponent<TextMeshProUGUI>();
        cTxt.text = "CLOSE";
        cTxt.alignment = TextAlignmentOptions.Center;
        cTxt.fontSize = 24f;
        cTxt.fontStyle = FontStyles.Bold;
        cTxt.color = new Color(0.06f, 0.06f, 0.10f, 1f);
        cTxt.raycastTarget = false;
        StretchFill(cTxt.rectTransform);

        settingsModal.SetActive(false);
    }

    private (Slider, TMP_Text) CreateVolumeRow(Transform parent, string label, float posY, float initialValue, UnityEngine.Events.UnityAction<float> onChanged)
    {
        var rowGo = new GameObject(label);
        rowGo.transform.SetParent(parent, false);
        var rowRect = rowGo.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = new Vector2(540f, 64f);
        rowRect.anchoredPosition = new Vector2(0f, posY);

        var lblGo = new GameObject("Label");
        lblGo.transform.SetParent(rowGo.transform, false);
        var lblTxt = lblGo.AddComponent<TextMeshProUGUI>();
        lblTxt.text = label;
        lblTxt.alignment = TextAlignmentOptions.Left;
        lblTxt.fontSize = 20f;
        lblTxt.fontStyle = FontStyles.Bold;
        lblTxt.color = new Color(0.92f, 0.94f, 1f, 1f);
        var lRect = lblTxt.rectTransform;
        lRect.anchorMin = new Vector2(0f, 0.55f);
        lRect.anchorMax = new Vector2(0.75f, 1f);
        lRect.offsetMin = Vector2.zero;
        lRect.offsetMax = Vector2.zero;

        var valGo = new GameObject("Percent");
        valGo.transform.SetParent(rowGo.transform, false);
        var valTxt = valGo.AddComponent<TextMeshProUGUI>();
        valTxt.text = $"{Mathf.RoundToInt(initialValue * 100f)}%";
        valTxt.alignment = TextAlignmentOptions.Right;
        valTxt.fontSize = 20f;
        valTxt.fontStyle = FontStyles.Bold;
        valTxt.color = new Color(1f, 0.84f, 0.36f, 1f);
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

        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(sliderGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.21f, 0.32f, 1f);
        StretchFill(bgImg.rectTransform);

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        StretchFill(fillArea.AddComponent<RectTransform>());

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(fillArea.transform, false);
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.30f, 0.88f, 1f, 1f);
        StretchFill(fillImg.rectTransform);

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderGo.transform, false);
        StretchFill(handleArea.AddComponent<RectTransform>());

        var handleGo = new GameObject("Handle");
        handleGo.transform.SetParent(handleArea.transform, false);
        var handleImg = handleGo.AddComponent<Image>();
        handleImg.color = new Color(1f, 0.84f, 0.36f, 1f);
        var hRect = handleImg.rectTransform;
        hRect.sizeDelta = new Vector2(22f, 30f);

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

    public void ToggleSettingsModal()
    {
        if (settingsModal == null) return;
        bool open = !settingsModal.activeSelf;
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

        // 4. Rising Title Embers & Arcane Fireflies
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < embers.Count; i++)
        {
            var e = embers[i];
            if (e.Transform == null) continue;

            Vector3 p = e.Transform.position;
            p.x += (e.Velocity.x + Mathf.Sin(t * 1.6f + e.Phase) * 0.22f) * dt;
            p.y += e.Velocity.y * dt;

            if (p.y > camBasePos.y + 6.8f)
            {
                p.y = camBasePos.y - 6.8f;
                p.x = camBasePos.x + Random.Range(-11f, 11f);
            }
            if (p.x > camBasePos.x + 11.5f) p.x = camBasePos.x - 11.5f;
            else if (p.x < camBasePos.x - 11.5f) p.x = camBasePos.x + 11.5f;

            e.Transform.position = p;

            if (e.Renderer != null)
            {
                Color c = e.Renderer.color;
                c.a = e.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(t * e.PulseSpeed + e.Phase));
                e.Renderer.color = c;
            }
        }

        // 5. Keyboard Shortcuts: ESC toggles Settings, Enter/Space starts game!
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
