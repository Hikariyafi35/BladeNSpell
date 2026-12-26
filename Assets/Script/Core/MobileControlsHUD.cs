using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Full Multi-Touch Mobile & WebGL Touch Controls HUD for BladeNSpell:
/// - Left Virtual Joystick (multi-touch safe, clamped ring + smooth thumbstick)
/// - Right Action Cluster:
///   1. SLASH (Hold to continuous blade slash)
///   2. ARROW (Tap = smart auto-aim arrow; Hold & Drag = 360° manual aim preview + fire on release)
///   3. BOMB (Triggers Arcane Nova with live cooldown ring)
/// - Top-Right PAUSE (||) button (mobile devices have no ESC key)
/// Auto-activates on mobile platforms & touchscreens (including mobile browsers on itch.io WebGL),
/// and can be manually toggled (AUTO / ON / OFF) from the Pause Menu!
/// </summary>
public class MobileControlsHUD : MonoBehaviour
{
    public const string PrefsModeKey = "TouchControlsMode"; // 0 = AUTO, 1 = ON, 2 = OFF

    public static MobileControlsHUD Instance { get; private set; }

    public static Vector2 MoveInput { get; private set; }
    public static bool IsSlashHeld { get; private set; }
    public static bool IsArrowAiming { get; private set; }
    public static Vector2 ArrowAimDirection { get; private set; } = Vector2.right;
    public static bool IsAnyTouchControlActive => Instance != null && Instance.activeTouchWidgets > 0;

    private static bool pendingArrowFire;
    private static Vector2 pendingArrowFireDir;
    private static bool pendingArrowAutoAim;

    private GameObject canvasGo;
    private GameObject controlsRootGo;
    private Image bombCooldownFill;
    private TMP_Text bombCdText;
    private Sprite circleSprite;
    private Sprite ringSprite;

    private Bomb cachedBomb;
    private PauseGame cachedPause;
    private int activeTouchWidgets;
    private bool detectedTouchThisSession;
    private bool controlsVisible;

    public static bool ConsumeArrowFireRequest(out Vector2 direction, out bool useAutoAim)
    {
        if (pendingArrowFire)
        {
            pendingArrowFire = false;
            direction = pendingArrowFireDir;
            useAutoAim = pendingArrowAutoAim;
            return true;
        }
        direction = Vector2.right;
        useAutoAim = false;
        return false;
    }

    public static int GetMode()
    {
        return PlayerPrefs.GetInt(PrefsModeKey, 0);
    }

    /// <summary>
    /// Returns whether Touch Joystick controls are currently enabled (clean ON / OFF state for toggle switches).
    /// When no explicit choice has been saved yet (0), defaults to ON on touch/mobile devices and OFF on desktop.
    /// </summary>
    public static bool IsTouchEnabled()
    {
        int m = GetMode();
        if (m == 1) return true;
        if (m == 2) return false;
        return Application.isMobilePlatform || Input.touchSupported;
    }

    public static void SetTouchEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(PrefsModeKey, enabled ? 1 : 2);
        PlayerPrefs.Save();
        if (Instance != null)
        {
            Instance.RefreshVisibility(force: true);
        }
    }

    public static void ToggleTouchEnabled()
    {
        SetTouchEnabled(!IsTouchEnabled());
    }

    public static string GetModeLabel()
    {
        return IsTouchEnabled() ? "ON" : "OFF";
    }

    public static void CycleMode()
    {
        ToggleTouchEnabled();
    }

    public static void SetVisibleOverrideForTesting(bool visible)
    {
        if (Instance != null && Instance.controlsRootGo != null)
        {
            Instance.controlsVisible = visible;
            Instance.controlsRootGo.SetActive(visible);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResetAllInputs();
    }

    private void Start()
    {
        cachedBomb = FindFirstObjectByType<Bomb>();
        cachedPause = FindFirstObjectByType<PauseGame>();

        if (Application.isMobilePlatform || Input.touchSupported)
        {
            detectedTouchThisSession = true;
        }

        BuildProceduralSprites();
        BuildMobileCanvas();
        RefreshVisibility(force: true);
    }

    private void OnDestroy()
    {
        ResetAllInputs();
        if (canvasGo != null) Destroy(canvasGo);
        if (Instance == this) Instance = null;
    }

    public static void ResetAllInputs()
    {
        MoveInput = Vector2.zero;
        IsSlashHeld = false;
        IsArrowAiming = false;
        pendingArrowFire = false;
        if (Instance != null) Instance.activeTouchWidgets = 0;
    }

    private void Update()
    {
        if (!detectedTouchThisSession && Input.touchCount > 0)
        {
            detectedTouchThisSession = true;
        }

        RefreshVisibility(force: false);

        if (controlsVisible && bombCooldownFill != null)
        {
            if (cachedBomb == null) cachedBomb = FindFirstObjectByType<Bomb>();
            if (cachedBomb != null)
            {
                float norm = cachedBomb.CooldownNormalized;
                bombCooldownFill.fillAmount = norm;
                bool ready = norm >= 0.999f;
                if (bombCdText != null)
                {
                    bombCdText.text = ready ? "BOMB" : $"{Mathf.CeilToInt(cachedBomb.RemainingCooldown)}s";
                    bombCdText.color = ready ? new Color(1f, 0.92f, 0.62f, 1f) : new Color(0.76f, 0.78f, 0.84f, 0.9f);
                }
            }
        }
    }

    private void RefreshVisibility(bool force)
    {
        if (controlsRootGo == null) return;

        bool frozen = GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen;
        int mode = GetMode();
        bool wantByMode = mode == 1 || (mode == 0 && detectedTouchThisSession);
        bool shouldShow = wantByMode && !frozen;

        if (force || shouldShow != controlsVisible)
        {
            controlsVisible = shouldShow;
            controlsRootGo.SetActive(shouldShow);
            if (!shouldShow)
            {
                ResetAllInputs();
            }
        }
    }

    private void BuildProceduralSprites()
    {
        // Crisp 128x128 soft-edged circle for buttons & joystick knob
        const int sz = 128;
        var cTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        cTex.filterMode = FilterMode.Bilinear;
        cTex.wrapMode = TextureWrapMode.Clamp;

        var rTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        rTex.filterMode = FilterMode.Bilinear;
        rTex.wrapMode = TextureWrapMode.Clamp;

        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                float fillA = Mathf.Clamp01((1f - d) * 18f);
                cTex.SetPixel(x, y, new Color(1f, 1f, 1f, fillA));

                // Ring: translucent dark interior + crisp outer rim
                float outerA = Mathf.Clamp01((1f - d) * 18f);
                float rimMask = Mathf.Clamp01((d - 0.87f) * 20f);
                float ringA = outerA * Mathf.Lerp(0.32f, 0.95f, rimMask);
                Color ringCol = Color.Lerp(new Color(0.06f, 0.08f, 0.14f, ringA), new Color(0.95f, 0.78f, 0.32f, ringA), rimMask);
                rTex.SetPixel(x, y, ringCol);
            }
        }
        cTex.Apply();
        rTex.Apply();

        circleSprite = Sprite.Create(cTex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        ringSprite = Sprite.Create(rTex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
    }

    private void BuildMobileCanvas()
    {
        canvasGo = new GameObject("MobileControlsCanvas");
        canvasGo.transform.SetParent(null, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        controlsRootGo = new GameObject("TouchControlsRoot");
        controlsRootGo.transform.SetParent(canvasGo.transform, false);
        var rootRt = controlsRootGo.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var lib = SpellVisualLibrary.EnsureInstance();

        // 1. Left Virtual Joystick (placed cleanly above the Bottom-Left Active Skill HUD Bar!)
        BuildVirtualJoystick(controlsRootGo.transform);

        // 2. Right Primary SLASH Button
        Sprite bladeIcon = lib != null ? lib.GetIconForUpgrade(RoguelikeUpgradeId.BladeMastery) : null;
        BuildSlashButton(controlsRootGo.transform, bladeIcon);

        // 3. Right ARROW (Tap Auto-Aim / Drag 360° Aim) Button
        Sprite arrowIcon = lib != null ? lib.GetIconForUpgrade(RoguelikeUpgradeId.MagicArrowVolley) : null;
        BuildArrowAimButton(controlsRootGo.transform, arrowIcon);

        // 4. Top-Right Mobile PAUSE (||) Button (left of the Score Pill so zero overlap)
        // Note: Bomb is now a world pickup item (like Potions & Magnet), so no manual Bomb button needed!
        BuildPauseButton(controlsRootGo.transform);
    }

    private void BuildVirtualJoystick(Transform parent)
    {
        var theme = MedievalUITheme.Load();
        var joyGo = new GameObject("VirtualJoystick");
        joyGo.transform.SetParent(parent, false);
        var rt = joyGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(168f, 268f);
        rt.sizeDelta = new Vector2(224f, 224f);

        var ringImg = joyGo.AddComponent<Image>();
        ringImg.sprite = (theme != null && theme.circleWoodLarge != null) ? theme.circleWoodLarge : ringSprite;
        ringImg.preserveAspect = true;
        ringImg.color = new Color(1f, 1f, 1f, 0.72f);

        var handleGo = new GameObject("Knob");
        handleGo.transform.SetParent(joyGo.transform, false);
        var hRt = handleGo.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0.5f, 0.5f);
        hRt.anchorMax = new Vector2(0.5f, 0.5f);
        hRt.sizeDelta = new Vector2(96f, 96f);
        hRt.anchoredPosition = Vector2.zero;

        var hImg = handleGo.AddComponent<Image>();
        hImg.sprite = (theme != null && theme.circleWoodSmall != null) ? theme.circleWoodSmall : circleSprite;
        hImg.preserveAspect = true;
        hImg.color = new Color(1f, 0.96f, 0.88f, 0.95f);
        hImg.raycastTarget = false;

        var widget = joyGo.AddComponent<VirtualJoystickWidget>();
        widget.Init(this, rt, hRt, 76f);
    }

    private void BuildSlashButton(Transform parent, Sprite iconSprite)
    {
        var go = CreateActionCircle(
            parent, "SlashTouchBtn",
            anchor: new Vector2(1f, 0f),
            anchoredPos: new Vector2(-188f, 224f),
            diameter: 148f,
            fillColor: new Color(1f, 0.86f, 0.82f, 0.92f),
            borderColor: Color.white,
            iconSprite: iconSprite,
            labelText: "SLASH",
            out _
        );
        var widget = go.AddComponent<SlashButtonWidget>();
        widget.Init(this);
    }

    private void BuildArrowAimButton(Transform parent, Sprite iconSprite)
    {
        var theme = MedievalUITheme.Load();
        var go = CreateActionCircle(
            parent, "ArrowTouchBtn",
            anchor: new Vector2(1f, 0f),
            anchoredPos: new Vector2(-346f, 152f),
            diameter: 122f,
            fillColor: new Color(0.84f, 0.96f, 1f, 0.92f),
            borderColor: Color.white,
            iconSprite: iconSprite,
            labelText: "ARROW",
            out _
        );

        // Mini wooden aim knob visual that moves when dragging to aim
        var knobGo = new GameObject("AimKnob");
        knobGo.transform.SetParent(go.transform, false);
        var kRt = knobGo.AddComponent<RectTransform>();
        kRt.anchorMin = new Vector2(0.5f, 0.5f);
        kRt.anchorMax = new Vector2(0.5f, 0.5f);
        kRt.sizeDelta = new Vector2(36f, 36f);
        var kImg = knobGo.AddComponent<Image>();
        kImg.sprite = (theme != null && theme.circleWoodSmall != null) ? theme.circleWoodSmall : circleSprite;
        kImg.preserveAspect = true;
        kImg.color = Color.white;
        kImg.raycastTarget = false;
        knobGo.SetActive(false);

        var widget = go.AddComponent<ArrowAimButtonWidget>();
        widget.Init(this, go.GetComponent<RectTransform>(), kRt);
    }

    private void BuildBombButton(Transform parent)
    {
        var go = CreateActionCircle(
            parent, "BombTouchBtn",
            anchor: new Vector2(1f, 0f),
            anchoredPos: new Vector2(-110f, 382f),
            diameter: 108f,
            fillColor: new Color(1f, 0.94f, 0.80f, 0.92f),
            borderColor: Color.white,
            iconSprite: null,
            labelText: "BOMB",
            out TMP_Text lbl
        );
        bombCdText = lbl;

        // Subtle Radial Cooldown Overlay inside wooden medallion
        var fillGo = new GameObject("CooldownFill");
        fillGo.transform.SetParent(go.transform, false);
        fillGo.transform.SetSiblingIndex(0);
        var fRt = fillGo.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = new Vector2(10f, 10f);
        fRt.offsetMax = new Vector2(-10f, -10f);
        bombCooldownFill = fillGo.AddComponent<Image>();
        bombCooldownFill.sprite = circleSprite;
        bombCooldownFill.type = Image.Type.Filled;
        bombCooldownFill.fillMethod = Image.FillMethod.Radial360;
        bombCooldownFill.fillOrigin = (int)Image.Origin360.Top;
        bombCooldownFill.color = new Color(0.24f, 0.76f, 0.96f, 0.35f);
        bombCooldownFill.raycastTarget = false;

        var iconTxtGo = new GameObject("BombGlyph");
        iconTxtGo.transform.SetParent(go.transform, false);
        var it = iconTxtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(it, bold: true);
        it.text = "F";
        it.alignment = TextAlignmentOptions.Center;
        it.fontSize = 28f;
        it.color = new Color(1f, 0.92f, 0.65f, 1f);
        it.raycastTarget = false;
        var irt = it.rectTransform;
        irt.anchorMin = new Vector2(0f, 0.34f);
        irt.anchorMax = new Vector2(1f, 0.88f);
        irt.offsetMin = Vector2.zero;
        irt.offsetMax = Vector2.zero;

        var widget = go.AddComponent<BombButtonWidget>();
        widget.Init(this);
    }

    private void BuildPauseButton(Transform parent)
    {
        var theme = MedievalUITheme.Load();
        var go = new GameObject("MobilePauseBtn");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-334f, -14f);
        rt.sizeDelta = new Vector2(54f, 52f);

        var bg = go.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bg, theme != null ? theme.squareSlotFrame : null, Color.white, 0.45f);

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(OnPauseButtonPressed);

        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(txt, bold: true);
        txt.text = "||";
        txt.alignment = TextAlignmentOptions.Center;
        txt.fontSize = 20f;
        txt.color = new Color(1f, 0.94f, 0.78f, 1f);
        txt.raycastTarget = false;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
    }

    private GameObject CreateActionCircle(
        Transform parent, string name, Vector2 anchor, Vector2 anchoredPos,
        float diameter, Color fillColor, Color borderColor, Sprite iconSprite, string labelText, out TMP_Text outLabel)
    {
        var theme = MedievalUITheme.Load();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(diameter, diameter);

        var bg = go.AddComponent<Image>();
        bg.sprite = (theme != null && theme.circleWoodLarge != null) ? theme.circleWoodLarge : circleSprite;
        bg.preserveAspect = true;
        bg.color = fillColor;

        if (iconSprite != null)
        {
            var iGo = new GameObject("Icon");
            iGo.transform.SetParent(go.transform, false);
            var iImg = iGo.AddComponent<Image>();
            iImg.sprite = iconSprite;
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;
            var irt = iImg.rectTransform;
            irt.anchorMin = new Vector2(0.22f, 0.30f);
            irt.anchorMax = new Vector2(0.78f, 0.82f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
        }

        var lGo = new GameObject("Label");
        lGo.transform.SetParent(go.transform, false);
        outLabel = lGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(outLabel, bold: true);
        outLabel.text = labelText;
        outLabel.alignment = TextAlignmentOptions.Center;
        outLabel.fontSize = 14f;
        outLabel.color = new Color(1f, 0.96f, 0.86f, 1f);
        outLabel.raycastTarget = false;
        var lrt = outLabel.rectTransform;
        lrt.anchorMin = new Vector2(0.10f, 0.10f);
        lrt.anchorMax = new Vector2(0.90f, 0.30f);
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        return go;
    }

    internal void RegisterTouchDelta(int delta)
    {
        activeTouchWidgets = Mathf.Max(0, activeTouchWidgets + delta);
    }

    internal void SetMoveInput(Vector2 v) => MoveInput = v;
    internal void SetSlashHeld(bool held) => IsSlashHeld = held;

    internal void SetArrowAim(bool aiming, Vector2 dir)
    {
        IsArrowAiming = aiming;
        if (dir.sqrMagnitude > 0.01f) ArrowAimDirection = dir.normalized;
    }

    internal void QueueArrowFire(Vector2 dir, bool autoAim)
    {
        pendingArrowFire = true;
        pendingArrowFireDir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
        pendingArrowAutoAim = autoAim;
    }

    internal void TriggerBombPress()
    {
        if (cachedBomb == null) cachedBomb = FindFirstObjectByType<Bomb>();
        if (cachedBomb != null)
        {
            cachedBomb.TryTriggerUlt();
        }
    }

    private void OnPauseButtonPressed()
    {
        if (cachedPause == null) cachedPause = FindFirstObjectByType<PauseGame>();
        if (cachedPause != null)
        {
            if (cachedPause.IsPaused) cachedPause.ResumeGame();
            else cachedPause.Pause();
        }
    }

    // ================= Touch Widget Components =================

    private class VirtualJoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private MobileControlsHUD owner;
        private RectTransform baseRect;
        private RectTransform knobRect;
        private float maxRadius;
        private int activePointer = int.MinValue;

        public void Init(MobileControlsHUD hud, RectTransform baseRt, RectTransform knobRt, float radius)
        {
            owner = hud;
            baseRect = baseRt;
            knobRect = knobRt;
            maxRadius = radius;
        }

        private void OnDisable()
        {
            ReleasePointer();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer != int.MinValue) return;
            activePointer = eventData.pointerId;
            owner?.RegisterTouchDelta(1);
            UpdateDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            UpdateDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            ReleasePointer();
        }

        private void UpdateDrag(PointerEventData eventData)
        {
            if (baseRect == null || knobRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPt, maxRadius);
                knobRect.anchoredPosition = clamped;
                Vector2 normalized = clamped / maxRadius;
                owner?.SetMoveInput(normalized.magnitude < 0.12f ? Vector2.zero : normalized);
            }
        }

        private void ReleasePointer()
        {
            if (activePointer != int.MinValue)
            {
                activePointer = int.MinValue;
                owner?.RegisterTouchDelta(-1);
            }
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
            owner?.SetMoveInput(Vector2.zero);
        }
    }

    private class SlashButtonWidget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private MobileControlsHUD owner;
        private int activePointer = int.MinValue;

        public void Init(MobileControlsHUD hud) => owner = hud;

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer != int.MinValue) return;
            activePointer = eventData.pointerId;
            transform.localScale = Vector3.one * 0.92f;
            owner?.RegisterTouchDelta(1);
            owner?.SetSlashHeld(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release();
        }

        private void Release()
        {
            if (activePointer != int.MinValue)
            {
                activePointer = int.MinValue;
                owner?.RegisterTouchDelta(-1);
            }
            transform.localScale = Vector3.one;
            owner?.SetSlashHeld(false);
        }
    }

    private class ArrowAimButtonWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private MobileControlsHUD owner;
        private RectTransform baseRect;
        private RectTransform knobRect;
        private int activePointer = int.MinValue;
        private bool dragged;
        private Vector2 aimDir = Vector2.right;

        public void Init(MobileControlsHUD hud, RectTransform baseRt, RectTransform knobRt)
        {
            owner = hud;
            baseRect = baseRt;
            knobRect = knobRt;
        }

        private void OnDisable() => Release(fire: false);

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointer != int.MinValue) return;
            activePointer = eventData.pointerId;
            dragged = false;
            transform.localScale = Vector3.one * 0.94f;
            owner?.RegisterTouchDelta(1);
            owner?.SetArrowAim(true, aimDir);
            if (knobRect != null)
            {
                knobRect.gameObject.SetActive(true);
                knobRect.anchoredPosition = Vector2.zero;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer || baseRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPt, 52f);
                if (knobRect != null) knobRect.anchoredPosition = clamped;
                if (localPt.magnitude >= 14f)
                {
                    dragged = true;
                    aimDir = localPt.normalized;
                    owner?.SetArrowAim(true, aimDir);
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer) return;
            Release(fire: true);
        }

        private void Release(bool fire)
        {
            if (activePointer != int.MinValue)
            {
                activePointer = int.MinValue;
                owner?.RegisterTouchDelta(-1);
            }
            transform.localScale = Vector3.one;
            if (knobRect != null)
            {
                knobRect.anchoredPosition = Vector2.zero;
                knobRect.gameObject.SetActive(false);
            }
            owner?.SetArrowAim(false, aimDir);
            if (fire)
            {
                owner?.QueueArrowFire(aimDir, autoAim: !dragged);
            }
        }
    }

    private class BombButtonWidget : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private MobileControlsHUD owner;
        public void Init(MobileControlsHUD hud) => owner = hud;

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.localScale = Vector3.one * 0.90f;
            owner?.RegisterTouchDelta(1);
            owner?.TriggerBombPress();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
            owner?.RegisterTouchDelta(-1);
        }
    }
}
