using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Central hub for BladeNSpell game feel ("juice"):
/// - Single owner of Time.timeScale (Pause, LevelUp, GameOver, Hit-Stop never fight)
/// - Cinemachine 2.x Impulse screen shake
/// - Fullscreen flash overlay (level-up, damage, bomb, boss warning)
/// - Pooled floating damage / crit / heal / XP numbers
/// - Pooled 2D particle bursts & expanding telegraph/shockwave rings
/// - Level-up celebration banner + boss incoming banner
/// </summary>
public class GameFeelManager : MonoBehaviour
{
    public static GameFeelManager Instance { get; private set; }

    public static readonly Color PaletteArcaneCyan = new Color(0.30f, 0.91f, 1.00f, 1f);
    public static readonly Color PaletteEmberGold = new Color(1.00f, 0.72f, 0.19f, 1f);
    public static readonly Color PaletteCrimson = new Color(1.00f, 0.23f, 0.31f, 1f);
    public static readonly Color PaletteEmerald = new Color(0.39f, 0.94f, 0.48f, 1f);
    public static readonly Color PaletteVoidViolet = new Color(0.69f, 0.40f, 1.00f, 1f);

    [Header("Tunables")]
    [SerializeField] private float globalShakeMultiplier = 0.35f;
    [SerializeField] private float maxHitStopDuration = 0.08f;
    [SerializeField] private string vfxSortingLayer = "Player";
    [SerializeField] private int vfxSortingOrder = 40;
    [SerializeField] private string warningSortingLayer = "Warning";

    // TimeScale arbitration
    private bool isPaused;
    private bool isLevelUpPaused;
    private bool isGameOver;
    private bool isHitStopActive;
    private float hitStopEndUnscaledTime;
    private Coroutine hitStopRoutine;

    // Cinemachine 2.x Impulse
    private CinemachineImpulseSource impulseSource;

    // Overlay UI (auto-built)
    private Canvas overlayCanvas;
    private Image flashOverlay;
    private TMP_Text bannerText;
    private RectTransform bannerRect;
    private CanvasGroup bannerGroup;
    private Coroutine flashRoutine;
    private Coroutine bannerRoutine;

    // Pooled floating popups
    private readonly Queue<FloatingPopup> popupPool = new Queue<FloatingPopup>();
    private Transform popupContainer;

    // Pooled particle emitters
    private readonly Queue<ParticleSystem> burstPool = new Queue<ParticleSystem>();
    private Transform vfxContainer;
    private Material particleMaterial;
    private Sprite softCircleSprite;
    private Sprite ringSprite;

    public bool IsGameplayFrozen => isPaused || isLevelUpPaused || isGameOver;
    public bool IsPaused => isPaused;
    public bool IsLevelUpPaused => isLevelUpPaused;
    public bool IsGameOver => isGameOver;

    public static GameFeelManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var existing = FindFirstObjectByType<GameFeelManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("GameFeelManager");
        Instance = go.AddComponent<GameFeelManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;

        SetupImpulse();
        SetupSharedVisualAssets();
        SetupOverlayUI();
        SetupPools();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    #region TimeScale Arbitration

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        ApplyTimeScale();
    }

    public void SetLevelUpPaused(bool paused)
    {
        isLevelUpPaused = paused;
        ApplyTimeScale();
    }

    public void SetGameOver(bool gameOver)
    {
        isGameOver = gameOver;
        ApplyTimeScale();
    }

    public void ResetTimeLocks()
    {
        isPaused = false;
        isLevelUpPaused = false;
        isGameOver = false;
        isHitStopActive = false;
        if (hitStopRoutine != null)
        {
            StopCoroutine(hitStopRoutine);
            hitStopRoutine = null;
        }
        Time.timeScale = 1f;
    }

    public void TriggerHitStop(float duration = 0.045f, float timeScale = 0.05f)
    {
        if (IsGameplayFrozen) return;

        duration = Mathf.Clamp(duration, 0.01f, maxHitStopDuration);
        float targetEnd = Time.unscaledTime + duration;
        if (isHitStopActive && targetEnd <= hitStopEndUnscaledTime)
        {
            return;
        }

        hitStopEndUnscaledTime = targetEnd;
        if (hitStopRoutine != null)
        {
            StopCoroutine(hitStopRoutine);
        }
        hitStopRoutine = StartCoroutine(HitStopCoroutine(timeScale));
    }

    private IEnumerator HitStopCoroutine(float scale)
    {
        isHitStopActive = true;
        ApplyTimeScale(scale);

        while (Time.unscaledTime < hitStopEndUnscaledTime)
        {
            if (IsGameplayFrozen)
            {
                isHitStopActive = false;
                ApplyTimeScale();
                hitStopRoutine = null;
                yield break;
            }
            yield return null;
        }

        isHitStopActive = false;
        ApplyTimeScale();
        hitStopRoutine = null;
    }

    private void ApplyTimeScale(float hitStopScale = 0.05f)
    {
        if (isPaused || isLevelUpPaused)
        {
            Time.timeScale = 0f;
        }
        else if (isGameOver)
        {
            Time.timeScale = 0.2f;
        }
        else if (isHitStopActive)
        {
            Time.timeScale = hitStopScale;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    #endregion

    #region Camera Shake (Cinemachine 2.x Impulse)

    private void SetupImpulse()
    {
        impulseSource = GetComponent<CinemachineImpulseSource>();
        if (impulseSource == null)
        {
            impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();
        }

        impulseSource.m_ImpulseDefinition = new CinemachineImpulseDefinition
        {
            m_ImpulseChannel = 1,
            m_ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
            m_ImpulseDuration = 0.18f,
            m_ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
            m_DissipationDistance = 100f,
            m_DissipationRate = 0.25f,
            m_PropagationSpeed = 343f
        };

        var vcam = FindFirstObjectByType<CinemachineVirtualCamera>();
        if (vcam != null)
        {
            var listener = vcam.GetComponent<CinemachineImpulseListener>();
            if (listener == null)
            {
                listener = vcam.gameObject.AddComponent<CinemachineImpulseListener>();
            }
            listener.m_ChannelMask = 1;
            listener.m_Gain = 1f;
            listener.m_Use2DDistance = true;
        }
    }

    public void Shake(float intensity = 0.25f, float duration = 0.18f)
    {
        if (impulseSource == null) return;
        impulseSource.m_ImpulseDefinition.m_ImpulseDuration = Mathf.Clamp(duration, 0.08f, 0.5f);
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
        impulseSource.GenerateImpulseWithVelocity(new Vector3(dir.x, dir.y, 0f) * (intensity * globalShakeMultiplier));
    }

    #endregion

    #region Screen Flash & Banners

    private void SetupOverlayUI()
    {
        var canvasGo = new GameObject("GameFeelOverlayCanvas");
        canvasGo.transform.SetParent(transform, false);

        overlayCanvas = canvasGo.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 150;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Fullscreen flash
        var flashGo = new GameObject("ScreenFlash");
        flashGo.transform.SetParent(canvasGo.transform, false);
        flashOverlay = flashGo.AddComponent<Image>();
        flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        flashOverlay.raycastTarget = false;
        var flashRect = flashOverlay.rectTransform;
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;

        // Milestone / Boss Banner
        var bannerGo = new GameObject("MilestoneBanner");
        bannerGo.transform.SetParent(canvasGo.transform, false);
        bannerRect = bannerGo.AddComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 0.78f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.78f);
        bannerRect.sizeDelta = new Vector2(960f, 120f);
        bannerRect.anchoredPosition = Vector2.zero;

        bannerGroup = bannerGo.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.interactable = false;
        bannerGroup.blocksRaycasts = false;

        var theme = MedievalUITheme.Load();
        var bgImg = bannerGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bgImg, theme != null ? theme.ribbonBanner : null, Color.white, 0.28f);
        bgImg.raycastTarget = false;

        var textGo = new GameObject("BannerText");
        textGo.transform.SetParent(bannerGo.transform, false);
        bannerText = textGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(bannerText, bold: true);
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.fontSize = 34f;
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 20f;
        bannerText.fontSizeMax = 34f;
        bannerText.color = PaletteEmberGold;
        bannerText.raycastTarget = false;
        var textRect = bannerText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(48f, 10f);
        textRect.offsetMax = new Vector2(-48f, -10f);

        bannerGo.SetActive(false);
    }

    public void ScreenFlash(Color color, float peakAlpha = 0.45f, float duration = 0.18f)
    {
        if (flashOverlay == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(ScreenFlashCoroutine(color, peakAlpha, duration));
    }

    private IEnumerator ScreenFlashCoroutine(Color color, float peakAlpha, float duration)
    {
        flashOverlay.color = new Color(color.r, color.g, color.b, peakAlpha);
        yield return Ease.Tween(duration, t =>
        {
            flashOverlay.color = new Color(color.r, color.g, color.b, Mathf.Lerp(peakAlpha, 0f, t));
        }, Ease.OutCubic, unscaled: true);
        flashOverlay.color = new Color(color.r, color.g, color.b, 0f);
        flashRoutine = null;
    }

    public void ShowBanner(string message, Color color, float holdSeconds = 1.4f)
    {
        if (bannerText == null || bannerRect == null) return;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerCoroutine(message, color, holdSeconds));
    }

    private IEnumerator BannerCoroutine(string message, Color color, float holdSeconds)
    {
        bannerRect.gameObject.SetActive(true);
        bannerText.text = message;
        bannerText.color = color;
        bannerGroup.alpha = 1f;
        bannerRect.localScale = Vector3.zero;

        yield return Ease.Tween(0.32f, t =>
        {
            bannerRect.localScale = Vector3.one * t;
        }, Ease.OutBack, unscaled: true);

        yield return new WaitForSecondsRealtime(holdSeconds);

        yield return Ease.Tween(0.22f, t =>
        {
            bannerRect.localScale = Vector3.one * (1f - t);
            bannerGroup.alpha = 1f - t;
        }, Ease.OutCubic, unscaled: true);

        bannerRect.gameObject.SetActive(false);
        bannerRoutine = null;
    }

    public void PlayLevelUpMoment(Vector3 playerPos, int level)
    {
        ScreenFlash(PaletteEmberGold, 0.42f, 0.14f);
        Shake(0.32f, 0.22f);
        SpawnBurst(playerPos, PaletteEmberGold, 28, speedMin: 2.2f, speedMax: 5.5f, size: 0.24f, lifetime: 0.85f);
        SpawnBurst(playerPos, PaletteArcaneCyan, 16, speedMin: 1.8f, speedMax: 4.5f, size: 0.2f, lifetime: 0.75f);
        SpawnShockwaveRing(playerPos, PaletteEmberGold, 0.4f, 4.2f, 0.4f);
        ShowBanner($"LEVEL {level}!", PaletteEmberGold, 1.15f);
    }

    public void PlayBossWarning(string bossName)
    {
        ScreenFlash(PaletteCrimson, 0.35f, 0.35f);
        Shake(0.45f, 0.35f);
        ShowBanner($"BOSS APPROACHING: {bossName.ToUpper()}", PaletteCrimson, 2.0f);
    }

    #endregion

    #region Floating Damage & Feedback Numbers (Pooled)

    private class FloatingPopup
    {
        public GameObject Root;
        public TextMeshPro Text;
        public Transform Transform;
    }

    private void SetupPools()
    {
        var popupRoot = new GameObject("PopupPool");
        popupRoot.transform.SetParent(transform, false);
        popupContainer = popupRoot.transform;

        var vfxRoot = new GameObject("VFXPool");
        vfxRoot.transform.SetParent(transform, false);
        vfxContainer = vfxRoot.transform;

        for (int i = 0; i < 24; i++)
        {
            popupPool.Enqueue(CreatePopup());
        }
        for (int i = 0; i < 16; i++)
        {
            burstPool.Enqueue(CreateBurstSystem());
        }
    }

    private FloatingPopup CreatePopup()
    {
        var go = new GameObject("DamagePopup");
        go.transform.SetParent(popupContainer, false);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 4.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(15, 15, 25, 230);

        var meshRenderer = tmp.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.sortingLayerName = vfxSortingLayer;
            meshRenderer.sortingOrder = vfxSortingOrder + 10;
        }

        go.SetActive(false);
        return new FloatingPopup { Root = go, Text = tmp, Transform = go.transform };
    }

    public void SpawnDamageNumber(Vector3 worldPos, float amount, bool isCrit = false, bool isPlayerDamage = false)
    {
        int display = Mathf.Max(1, Mathf.RoundToInt(amount));
        Color col = isPlayerDamage
            ? PaletteCrimson
            : (isCrit ? PaletteEmberGold : Color.white);

        string label = isCrit ? $"{display}!" : display.ToString();
        float scale = isCrit ? 1.38f : (isPlayerDamage ? 1.15f : 0.95f);
        SpawnPopup(worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0.35f, 0f), label, col, scale, 0.62f);
    }

    public void SpawnHealNumber(Vector3 worldPos, int amount)
    {
        SpawnPopup(worldPos + new Vector3(0f, 0.45f, 0f), $"+{amount}", PaletteEmerald, 1.05f, 0.7f);
    }

    public void SpawnXpText(Vector3 worldPos, int amount)
    {
        SpawnPopup(worldPos + new Vector3(Random.Range(-0.2f, 0.2f), 0.35f, 0f), $"+{amount} XP", PaletteArcaneCyan, 0.8f, 0.55f);
    }

    public void SpawnPopup(Vector3 worldPos, string text, Color color, float targetScale = 1f, float duration = 0.65f)
    {
        FloatingPopup popup = popupPool.Count > 0 ? popupPool.Dequeue() : CreatePopup();
        popup.Root.SetActive(true);
        popup.Transform.position = worldPos;
        popup.Transform.localScale = Vector3.zero;
        popup.Text.text = text;
        popup.Text.color = color;
        StartCoroutine(AnimatePopup(popup, worldPos, color, targetScale, duration));
    }

    private IEnumerator AnimatePopup(FloatingPopup popup, Vector3 startPos, Color startColor, float targetScale, float duration)
    {
        float driftX = Random.Range(-0.3f, 0.3f);
        float riseY = 0.9f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float popT = Mathf.Clamp01(t / 0.25f);
            float scale = Ease.OutBack(popT) * targetScale;
            if (t > 0.7f)
            {
                scale *= Mathf.Lerp(1f, 0.65f, (t - 0.7f) / 0.3f);
            }

            popup.Transform.localScale = Vector3.one * scale;
            popup.Transform.position = startPos + new Vector3(driftX * t, Ease.OutCubic(t) * riseY, 0f);

            float alpha = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
            popup.Text.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }

        popup.Root.SetActive(false);
        popupPool.Enqueue(popup);
    }

    #endregion

    #region Pooled 2D Particle VFX & Shockwave / Telegraph Rings

    private void SetupSharedVisualAssets()
    {
        Shader spriteShader = Shader.Find("Sprites/Default");
        particleMaterial = new Material(spriteShader);

        // Soft glowing circle texture (32x32)
        Texture2D circleTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        circleTex.filterMode = FilterMode.Bilinear;
        circleTex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = (x - 15.5f) / 15.5f;
                float dy = (y - 15.5f) / 15.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha;
                circleTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        circleTex.Apply();
        softCircleSprite = Sprite.Create(circleTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);

        // Crisp hollow ring texture (64x64) for shockwaves & boss telegraphs
        Texture2D ringTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        ringTex.filterMode = FilterMode.Bilinear;
        ringTex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 31.5f;
                float dy = (y - 31.5f) / 31.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = 1f - Mathf.Abs(dist - 0.86f) / 0.14f;
                float innerFill = dist < 0.86f ? 0.12f : 0f;
                float alpha = Mathf.Clamp01(Mathf.Max(ring, innerFill));
                ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        ringTex.Apply();
        ringSprite = Sprite.Create(ringTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32f);
    }

    public Sprite GetSoftCircleSprite() => softCircleSprite;
    public Sprite GetRingSprite() => ringSprite;

    private ParticleSystem CreateBurstSystem()
    {
        var go = new GameObject("PooledBurstVFX");
        go.transform.SetParent(vfxContainer, false);

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = particleMaterial;
        renderer.sortingLayerName = vfxSortingLayer;
        renderer.sortingOrder = vfxSortingOrder;

        go.SetActive(false);
        return ps;
    }

    public void SpawnBurst(Vector3 pos, Color color, int count = 10, float speedMin = 1.5f, float speedMax = 4f, float size = 0.2f, float lifetime = 0.45f)
    {
        ParticleSystem ps = burstPool.Count > 0 ? burstPool.Dequeue() : CreateBurstSystem();
        ps.gameObject.SetActive(true);
        ps.transform.position = pos;

        var main = ps.main;
        main.startColor = color;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.65f, size);
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Emit(count);
        StartCoroutine(ReturnBurstAfter(ps, lifetime + 0.15f));
    }

    private IEnumerator ReturnBurstAfter(ParticleSystem ps, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
            burstPool.Enqueue(ps);
        }
    }

    public void SpawnHitBurst(Vector3 pos, bool isCrit = false)
    {
        Color c = isCrit ? PaletteEmberGold : Color.white;
        SpawnBurst(pos, c, isCrit ? 12 : 6, 1.5f, isCrit ? 5f : 3.2f, isCrit ? 0.24f : 0.16f, 0.3f);
    }

    public void SpawnDeathBurst(Vector3 pos, Color tint, bool isBoss = false)
    {
        int count = isBoss ? 38 : 14;
        float maxSpeed = isBoss ? 6.5f : 3.8f;
        float size = isBoss ? 0.35f : 0.22f;
        SpawnBurst(pos, tint, count, 1.4f, maxSpeed, size, isBoss ? 0.85f : 0.48f);
        if (isBoss)
        {
            SpawnShockwaveRing(pos, PaletteEmberGold, 0.5f, 6.5f, 0.5f);
            ScreenFlash(PaletteEmberGold, 0.5f, 0.28f);
            Shake(0.65f, 0.4f);
            TriggerHitStop(0.075f, 0.04f);
        }
    }

    public void SpawnPickupBurst(Vector3 pos, Color tint)
    {
        SpawnBurst(pos, tint, 8, 1.2f, 2.8f, 0.14f, 0.35f);
    }

    public void SpawnFootstepPuff(Vector3 pos)
    {
        SpawnBurst(pos, new Color(0.85f, 0.90f, 0.78f, 0.55f), 3, 0.3f, 0.9f, 0.13f, 0.28f);
    }

    public void SpawnShockwaveRing(Vector3 pos, Color color, float startRadius, float endRadius, float duration, bool useWarningLayer = false)
    {
        StartCoroutine(ShockwaveRingCoroutine(pos, color, startRadius, endRadius, duration, useWarningLayer));
    }

    private IEnumerator ShockwaveRingCoroutine(Vector3 pos, Color color, float startRadius, float endRadius, float duration, bool useWarningLayer)
    {
        var go = new GameObject("ShockwaveRing");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ringSprite;
        sr.sortingLayerName = useWarningLayer ? warningSortingLayer : vfxSortingLayer;
        sr.sortingOrder = useWarningLayer ? 5 : vfxSortingOrder + 2;
        sr.color = color;

        yield return Ease.Tween(duration, t =>
        {
            if (go == null) return;
            float r = Mathf.Lerp(startRadius, endRadius, t);
            go.transform.localScale = Vector3.one * r;
            sr.color = new Color(color.r, color.g, color.b, Mathf.Lerp(color.a, 0f, t));
        }, Ease.OutCubic, unscaled: false);

        if (go != null) Destroy(go);
    }

    /// <summary>
    /// Spawns a clear ground telegraph circle that fills up over duration, then destroys itself.
    /// Ideal for fair boss slams, meteors, void strikes, and teleports.
    /// </summary>
    public GameObject SpawnTelegraphCircle(Vector3 pos, float radius, float duration, Color color)
    {
        var root = new GameObject("TelegraphCircle");
        root.transform.position = pos;

        var outerSr = root.AddComponent<SpriteRenderer>();
        outerSr.sprite = ringSprite;
        outerSr.color = new Color(color.r, color.g, color.b, 0.85f);
        outerSr.sortingLayerName = warningSortingLayer;
        outerSr.sortingOrder = 10;
        root.transform.localScale = Vector3.one * (radius * 2f);

        var inner = new GameObject("Fill");
        inner.transform.SetParent(root.transform, false);
        var innerSr = inner.AddComponent<SpriteRenderer>();
        innerSr.sprite = softCircleSprite;
        innerSr.color = new Color(color.r, color.g, color.b, 0.35f);
        innerSr.sortingLayerName = warningSortingLayer;
        innerSr.sortingOrder = 9;
        inner.transform.localScale = Vector3.zero;

        StartCoroutine(AnimateTelegraph(root, inner.transform, outerSr, duration, color));
        return root;
    }

    private IEnumerator AnimateTelegraph(GameObject root, Transform inner, SpriteRenderer outerSr, float duration, Color color)
    {
        float elapsed = 0f;
        while (elapsed < duration && root != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (inner != null)
            {
                inner.localScale = Vector3.one * (t * 0.95f);
            }
            if (outerSr != null)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(elapsed * 22f);
                outerSr.color = new Color(color.r, color.g, color.b, pulse);
            }
            yield return null;
        }

        if (root != null)
        {
            Destroy(root);
        }
    }

    public void PopTransformScale(Transform target, float multiplier = 1.2f, float duration = 0.14f)
    {
        if (target == null) return;
        StartCoroutine(PopScaleCoroutine(target, multiplier, duration));
    }

    private IEnumerator PopScaleCoroutine(Transform target, float multiplier, float duration)
    {
        Vector3 baseline = target.localScale;
        float half = duration * 0.45f;

        yield return Ease.Tween(half, t =>
        {
            if (target == null) return;
            target.localScale = Vector3.Lerp(baseline, baseline * multiplier, t);
        }, Ease.OutBack, unscaled: true);

        yield return Ease.Tween(duration - half, t =>
        {
            if (target == null) return;
            target.localScale = Vector3.Lerp(baseline * multiplier, baseline, t);
        }, Ease.OutCubic, unscaled: true);

        if (target != null)
        {
            target.localScale = baseline;
        }
    }

    #endregion
}
