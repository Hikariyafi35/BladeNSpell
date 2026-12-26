using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GamaManager : MonoBehaviour
{
    public static GamaManager Instance { get; private set; }

    [Header("Core References")]
    public Transform player;
    public float moveSpeed = 8f;
    public float followHeightOffset = 2f;
    public GameObject golemPrefab;
    public GameObject expBarCanvas;
    public GameObject golemHealthBarCanvas;
    public Image healthBar;
    public TMP_Text bossNameText;
    public TMP_Text bossSubStatusText;

    [Header("Polish Settings")]
    [SerializeField] private bool enableInfiniteMap = true;
    [SerializeField] private bool enableParallaxAtmosphere = true;
    [SerializeField] private bool replaceLegacyOrbSpawners = true;
    [SerializeField] private float bossSpawnDistance = 9.5f;

    // Multi-boss support (handles both single bosses AND Evil Creature Red & Blue Duo Boss!)
    private readonly List<GameObject> activeBossObjects = new List<GameObject>();
    private readonly List<IBoss> activeBossScripts = new List<IBoss>();
    private float displayedBossFill = 1f;

    // Boss wave-clear gate: pause enemy spawning -> wait until remaining enemies are cleared -> spawn boss -> resume on boss death
    private GameObject pendingBossPrefab;
    private bool isWaitingForWaveClear;

    public bool IsBossActive
    {
        get
        {
            PruneDeadBossReferences();
            return activeBossScripts.Count > 0;
        }
    }

    public bool IsBossEncounterInProgress => isWaitingForWaveClear || IsBossActive;

    public float ElapsedRunTime { get; private set; }
    public int TotalKills { get; private set; }

    private EnemySpawner[] cachedSpawners;
    public IReadOnlyList<GameObject> ActiveBossObjects => activeBossObjects;
    private GameObject survivalHudCanvasGo;
    private TMP_Text survivalHudText;
    private Character playerCharacter;
    private Bomb playerBomb;
    private Image playerHpFillImg;
    private Image playerManaFillImg;
    private Image playerExpMiniFillImg;
    private TMP_Text playerHpValueText;
    private TMP_Text playerLvBadgeText;
    private float displayedPlayerHp = 1f;
    private float displayedPlayerMana = 1f;
    private float displayedPlayerExpMini = 0f;
    private int lastHudHp = -1;
    private int lastHudMaxHp = -1;
    private int lastHudLevel = -1;
    private int lastHudSecond = -1;
    private int lastHudKills = -1;
    private int lastHudSubValue = -1;
    private int lastHudMode = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        PoolManager.EnsureInstance();
        GameFeelManager.EnsureInstance();
        SpellVisualLibrary.EnsureInstance();
    }

    private void OnDestroy()
    {
        if (survivalHudCanvasGo != null)
        {
            Destroy(survivalHudCanvasGo);
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (player == null)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        if (player != null)
        {
            playerCharacter = player.GetComponent<Character>();
        }

        if (enableInfiniteMap)
        {
            var mapCtrl = FindFirstObjectByType<InfiniteMapController>();
            if (mapCtrl == null)
            {
                mapCtrl = gameObject.AddComponent<InfiniteMapController>();
            }
            mapCtrl.Initialize(player);
        }

        if (enableParallaxAtmosphere)
        {
            var parallax = FindFirstObjectByType<ParallaxAtmosphereLayer>();
            if (parallax == null)
            {
                var pGo = new GameObject("ParallaxAtmosphere");
                parallax = pGo.AddComponent<ParallaxAtmosphereLayer>();
            }
            parallax.Initialize();
        }

        if (replaceLegacyOrbSpawners)
        {
            DisableLegacyNoisySpawners();
        }

        var skillMgr = FindFirstObjectByType<RoguelikeSkillManager>();
        if (skillMgr == null && player != null)
        {
            player.gameObject.AddComponent<RoguelikeSkillManager>();
        }

        cachedSpawners = FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None);
        CreateSurvivalHud();
        if (FindFirstObjectByType<OffscreenIndicatorHUD>() == null)
        {
            gameObject.AddComponent<OffscreenIndicatorHUD>();
        }
        if (FindFirstObjectByType<MobileControlsHUD>() == null)
        {
            gameObject.AddComponent<MobileControlsHUD>();
        }
        if (FindFirstObjectByType<ChestSpawner>() == null)
        {
            gameObject.AddComponent<ChestSpawner>();
        }
        ToggleExpBar(true);
    }

    private void DisableLegacyNoisySpawners()
    {
        foreach (var orb in FindObjectsByType<OrbSpawner>(FindObjectsSortMode.None))
            orb.gameObject.SetActive(false);

        foreach (var bm in FindObjectsByType<BuffManager>(FindObjectsSortMode.None))
            bm.gameObject.SetActive(false);

        foreach (var bl in FindObjectsByType<BuffLighting>(FindObjectsSortMode.None))
            bl.gameObject.SetActive(false);

        foreach (var rps in FindObjectsByType<RandomPosSpawn>(FindObjectsSortMode.None))
            rps.gameObject.SetActive(false);
    }

    private void CreateSurvivalHud()
    {
        var canvasGo = new GameObject("SurvivalHudCanvas");
        survivalHudCanvasGo = canvasGo;
        canvasGo.transform.SetParent(null, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 1. Authentic Mediavel.png Hero Portrait + 3-Bar Wooden Player Status Frame (Mediavel_72: 80x27 -> 4x scale = 320x108!)
        var theme = MedievalUITheme.Load();
        playerBomb = FindFirstObjectByType<Bomb>();

        var statusFrameGo = new GameObject("PlayerStatusFrame");
        statusFrameGo.transform.SetParent(canvasGo.transform, false);
        var sfRt = statusFrameGo.AddComponent<RectTransform>();
        sfRt.anchorMin = new Vector2(0f, 1f);
        sfRt.anchorMax = new Vector2(0f, 1f);
        sfRt.pivot = new Vector2(0f, 1f);
        sfRt.anchoredPosition = new Vector2(18f, -14f);
        sfRt.sizeDelta = new Vector2(320f, 108f);

        var sfImg = statusFrameGo.AddComponent<Image>();
        if (theme != null && theme.playerHudFrame != null)
        {
            sfImg.sprite = theme.playerHudFrame;
            sfImg.type = Image.Type.Simple;
            sfImg.preserveAspect = false;
            sfImg.color = Color.white;
        }
        else
        {
            sfImg.color = new Color(0.24f, 0.14f, 0.08f, 0.95f);
        }
        sfImg.raycastTarget = false;

        // Left Portrait Square (Mediavel_72 interior: x 4%..31%, y 8%..89%)
        var portraitMaskGo = new GameObject("PortraitMask");
        portraitMaskGo.transform.SetParent(statusFrameGo.transform, false);
        var pmRt = portraitMaskGo.AddComponent<RectTransform>();
        pmRt.anchorMin = new Vector2(0.045f, 0.10f);
        pmRt.anchorMax = new Vector2(0.315f, 0.88f);
        pmRt.offsetMin = Vector2.zero;
        pmRt.offsetMax = Vector2.zero;
        portraitMaskGo.AddComponent<RectMask2D>();

        var portraitGo = new GameObject("HeroPortrait");
        portraitGo.transform.SetParent(portraitMaskGo.transform, false);
        var portraitImg = portraitGo.AddComponent<Image>();
        Sprite heroSp = (theme != null && theme.playerPortrait != null) ? theme.playerPortrait : null;
        if (heroSp == null && player != null && player.TryGetComponent<SpriteRenderer>(out var psr))
        {
            heroSp = psr.sprite;
        }
        if (heroSp != null)
        {
            portraitImg.sprite = heroSp;
            portraitImg.preserveAspect = true;
            portraitImg.color = Color.white;
        }
        portraitImg.raycastTarget = false;
        // Soldier sprites sit inside padded 100x100 frames; scale cleanly so the knight fills the wooden portrait square!
        var pRt = portraitImg.rectTransform;
        pRt.anchorMin = new Vector2(0.5f, 0.5f);
        pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.pivot = new Vector2(0.5f, 0.5f);
        pRt.anchoredPosition = new Vector2(0f, -2f);
        pRt.sizeDelta = new Vector2(220f, 220f);

        // Bar 1 (Top Long Slot: Player HP — Red)
        var hpGo = new GameObject("PlayerHPFill");
        hpGo.transform.SetParent(statusFrameGo.transform, false);
        var hpRt = hpGo.AddComponent<RectTransform>();
        hpRt.anchorMin = new Vector2(0.345f, 0.705f);
        hpRt.anchorMax = new Vector2(0.972f, 0.875f);
        hpRt.offsetMin = Vector2.zero;
        hpRt.offsetMax = Vector2.zero;
        playerHpFillImg = hpGo.AddComponent<Image>();
        if (theme != null && theme.barFillRed != null) playerHpFillImg.sprite = theme.barFillRed;
        playerHpFillImg.type = Image.Type.Filled;
        playerHpFillImg.fillMethod = Image.FillMethod.Horizontal;
        playerHpFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        playerHpFillImg.color = Color.white;
        playerHpFillImg.raycastTarget = false;

        var hpTxtGo = new GameObject("HPText");
        hpTxtGo.transform.SetParent(hpGo.transform, false);
        playerHpValueText = hpTxtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(playerHpValueText, bold: true);
        playerHpValueText.text = "40 / 40";
        playerHpValueText.alignment = TextAlignmentOptions.Center;
        playerHpValueText.fontSize = 13f;
        playerHpValueText.enableAutoSizing = true;
        playerHpValueText.fontSizeMin = 9f;
        playerHpValueText.fontSizeMax = 13f;
        playerHpValueText.textWrappingMode = TextWrappingModes.NoWrap;
        playerHpValueText.color = new Color(1f, 0.97f, 0.90f, 1f);
        playerHpValueText.raycastTarget = false;
        var hptRt = playerHpValueText.rectTransform;
        hptRt.anchorMin = Vector2.zero;
        hptRt.anchorMax = Vector2.one;
        hptRt.offsetMin = new Vector2(4f, 0f);
        hptRt.offsetMax = new Vector2(-4f, 0f);
        var hpSh = hpTxtGo.AddComponent<Shadow>();
        hpSh.effectColor = new Color(0.08f, 0.03f, 0.01f, 0.95f);
        hpSh.effectDistance = new Vector2(1.2f, -1.2f);

        // Bar 2 (Middle Long Slot: Arcane Mana / Bomb Charge — Cyan-Blue)
        var manaGo = new GameObject("PlayerManaFill");
        manaGo.transform.SetParent(statusFrameGo.transform, false);
        var mRt = manaGo.AddComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0.345f, 0.435f);
        mRt.anchorMax = new Vector2(0.972f, 0.615f);
        mRt.offsetMin = Vector2.zero;
        mRt.offsetMax = Vector2.zero;
        playerManaFillImg = manaGo.AddComponent<Image>();
        if (theme != null && theme.barFillGreen != null) playerManaFillImg.sprite = theme.barFillGreen;
        playerManaFillImg.type = Image.Type.Filled;
        playerManaFillImg.fillMethod = Image.FillMethod.Horizontal;
        playerManaFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        playerManaFillImg.color = new Color(0.28f, 0.80f, 1.00f, 1f);
        playerManaFillImg.raycastTarget = false;

        // Bar 3 (Bottom Shorter Slot: Level / EXP Progress — Warm Gold)
        var expMiniGo = new GameObject("PlayerExpMiniFill");
        expMiniGo.transform.SetParent(statusFrameGo.transform, false);
        var eRt = expMiniGo.AddComponent<RectTransform>();
        eRt.anchorMin = new Vector2(0.345f, 0.115f);
        eRt.anchorMax = new Vector2(0.812f, 0.345f);
        eRt.offsetMin = Vector2.zero;
        eRt.offsetMax = Vector2.zero;
        playerExpMiniFillImg = expMiniGo.AddComponent<Image>();
        if (theme != null && theme.barFillGold != null) playerExpMiniFillImg.sprite = theme.barFillGold;
        playerExpMiniFillImg.type = Image.Type.Filled;
        playerExpMiniFillImg.fillMethod = Image.FillMethod.Horizontal;
        playerExpMiniFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        playerExpMiniFillImg.color = Color.white;
        playerExpMiniFillImg.fillAmount = 0f;
        playerExpMiniFillImg.raycastTarget = false;

        var lvTxtGo = new GameObject("LevelText");
        lvTxtGo.transform.SetParent(expMiniGo.transform, false);
        playerLvBadgeText = lvTxtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(playerLvBadgeText, bold: true);
        playerLvBadgeText.text = "LV 1";
        playerLvBadgeText.alignment = TextAlignmentOptions.Center;
        playerLvBadgeText.fontSize = 13f;
        playerLvBadgeText.enableAutoSizing = true;
        playerLvBadgeText.fontSizeMin = 9f;
        playerLvBadgeText.fontSizeMax = 13f;
        playerLvBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
        playerLvBadgeText.color = new Color(1f, 0.96f, 0.84f, 1f);
        playerLvBadgeText.raycastTarget = false;
        var lvtRt = playerLvBadgeText.rectTransform;
        lvtRt.anchorMin = Vector2.zero;
        lvtRt.anchorMax = Vector2.one;
        lvtRt.offsetMin = new Vector2(4f, 0f);
        lvtRt.offsetMax = new Vector2(-4f, 0f);
        var lvSh = lvTxtGo.AddComponent<Shadow>();
        lvSh.effectColor = new Color(0.08f, 0.03f, 0.01f, 0.95f);
        lvSh.effectDistance = new Vector2(1.2f, -1.2f);

        // 2. Survival Ribbon cleanly stacked right underneath PlayerStatusFrame
        var pillGo = new GameObject("TopLeftHudPill");
        pillGo.transform.SetParent(canvasGo.transform, false);
        var rect = pillGo.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(18f, -126f);
        rect.sizeDelta = new Vector2(320f, 40f);

        var bg = pillGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bg, theme != null ? theme.ribbonBanner : null, Color.white, 0.42f);
        bg.raycastTarget = false;

        var textGo = new GameObject("HudText");
        textGo.transform.SetParent(pillGo.transform, false);
        survivalHudText = textGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(survivalHudText, bold: true);
        survivalHudText.alignment = TextAlignmentOptions.Center;
        survivalHudText.fontSize = 15f;
        survivalHudText.enableAutoSizing = true;
        survivalHudText.fontSizeMin = 10f;
        survivalHudText.fontSizeMax = 15f;
        survivalHudText.textWrappingMode = TextWrappingModes.NoWrap;
        survivalHudText.color = new Color(1f, 0.94f, 0.82f, 1f);
        survivalHudText.raycastTarget = false;

        var textRect = survivalHudText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(28f, 4f);
        textRect.offsetMax = new Vector2(-28f, -4f);
    }

    private void Update()
    {
        if (GameFeelManager.Instance == null || !GameFeelManager.Instance.IsGameplayFrozen)
        {
            ElapsedRunTime += Time.deltaTime;
        }

        if (player != null)
        {
            Vector3 targetPosition = new Vector3(player.position.x, player.position.y + followHeightOffset, player.position.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        }

        if (isWaitingForWaveClear && pendingBossPrefab != null)
        {
            if (EnemySpawner.GetAliveRegularEnemyCount() <= 0)
            {
                GameObject toSummon = pendingBossPrefab;
                pendingBossPrefab = null;
                isWaitingForWaveClear = false;
                SummonBoss(toSummon);
            }
        }
        else if (activeBossScripts.Count > 0)
        {
            PruneDeadBossReferences();
            if (activeBossScripts.Count > 0)
            {
                UpdateHealthBar();
            }
            else
            {
                CompleteBossEncounter();
            }
        }

        UpdateSurvivalHud();
        UpdatePlayerStatusHud();
    }

    private void UpdatePlayerStatusHud()
    {
        if (playerCharacter == null && player != null)
        {
            playerCharacter = player.GetComponent<Character>();
        }
        if (playerBomb == null)
        {
            playerBomb = FindFirstObjectByType<Bomb>();
        }

        if (playerCharacter != null)
        {
            int curHp = Mathf.Max(0, playerCharacter.currentHealth);
            int maxHp = Mathf.Max(1, playerCharacter.maxHealth);
            float targetHp = Mathf.Clamp01((float)curHp / maxHp);
            displayedPlayerHp = Mathf.Lerp(displayedPlayerHp, targetHp, Time.unscaledDeltaTime * 12f);
            if (playerHpFillImg != null) playerHpFillImg.fillAmount = displayedPlayerHp;

            if (curHp != lastHudHp || maxHp != lastHudMaxHp)
            {
                lastHudHp = curHp;
                lastHudMaxHp = maxHp;
                if (playerHpValueText != null) playerHpValueText.text = $"{curHp} / {maxHp}";
            }

            float targetExp = playerCharacter.maxExp > 0 ? Mathf.Clamp01((float)playerCharacter.currentExp / playerCharacter.maxExp) : 0f;
            displayedPlayerExpMini = Mathf.Lerp(displayedPlayerExpMini, targetExp, Time.unscaledDeltaTime * 10f);
            if (playerExpMiniFillImg != null) playerExpMiniFillImg.fillAmount = displayedPlayerExpMini;

            if (playerCharacter.currentLevel != lastHudLevel)
            {
                lastHudLevel = playerCharacter.currentLevel;
                if (playerLvBadgeText != null) playerLvBadgeText.text = $"LV {playerCharacter.currentLevel}";
            }
            if (playerManaFillImg != null)
            {
                float targetShield = playerCharacter.maxShield > 0
                    ? Mathf.Clamp01((float)playerCharacter.currentShield / playerCharacter.maxShield)
                    : 0f;
                displayedPlayerMana = Mathf.Lerp(displayedPlayerMana, targetShield, Time.unscaledDeltaTime * 12f);
                playerManaFillImg.fillAmount = displayedPlayerMana;
                playerManaFillImg.color = new Color(0.32f, 0.84f, 1.00f, 1f);
            }
        }
    }

    private void UpdateSurvivalHud()
    {
        if (survivalHudText == null) return;

        int totalSeconds = Mathf.FloorToInt(ElapsedRunTime);
        int mode;
        int subValue;
        if (isWaitingForWaveClear)
        {
            mode = 1;
            subValue = EnemySpawner.GetAliveRegularEnemyCount();
        }
        else if (IsBossActive)
        {
            mode = 2;
            subValue = activeBossScripts.Count;
        }
        else
        {
            mode = 0;
            subValue = playerCharacter != null ? playerCharacter.GetNextBossLevel() : 5;
        }

        // Only rebuild string & TMP mesh when displayed values actually change (zero per-frame GC!)
        if (totalSeconds == lastHudSecond && TotalKills == lastHudKills && mode == lastHudMode && subValue == lastHudSubValue)
        {
            return;
        }
        lastHudSecond = totalSeconds;
        lastHudKills = TotalKills;
        lastHudMode = mode;
        lastHudSubValue = subValue;

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        if (mode == 1)
        {
            survivalHudText.text = $"{minutes:00}:{seconds:00}   |   CLEAR FOES: {subValue}";
        }
        else if (mode == 2)
        {
            survivalHudText.text = $"{minutes:00}:{seconds:00}   |   KILLS {TotalKills}   |   BOSS FIGHT!";
        }
        else
        {
            survivalHudText.text = $"{minutes:00}:{seconds:00}   |   KILLS {TotalKills}   |   BOSS LV {subValue}";
        }
    }

    public void RegisterKill(int scoreReward)
    {
        TotalKills++;
        if (ScoreManager.Instance != null && scoreReward > 0)
        {
            ScoreManager.Instance.AddScore(scoreReward);
        }
    }

    public void QueueBossAfterWaveClear(GameObject bossPrefab)
    {
        if (bossPrefab == null || IsBossEncounterInProgress) return;

        SetAllSpawnersPaused(true);

        if (EnemySpawner.GetAliveRegularEnemyCount() <= 0)
        {
            SummonBoss(bossPrefab);
            return;
        }

        pendingBossPrefab = bossPrefab;
        isWaitingForWaveClear = true;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ShowBanner("BOSS INCOMING! CLEAR REMAINING FOES!", GameFeelManager.PaletteEmberGold, 1.8f);
        }
    }

    private void SetAllSpawnersPaused(bool paused)
    {
        if (cachedSpawners == null || cachedSpawners.Length == 0)
        {
            cachedSpawners = FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None);
        }
        for (int i = 0; i < cachedSpawners.Length; i++)
        {
            if (cachedSpawners[i] != null) cachedSpawners[i].SetSpawningPaused(paused);
        }
    }

    public void SummonBoss(GameObject bossPrefab)
    {
        if (IsBossActive || bossPrefab == null) return;

        SetAllSpawnersPaused(true);

        Vector3 spawnPos = ComputeFairBossSpawnPosition(Vector2.zero);
        GameObject mainBoss = SpawnSingleBossInstance(bossPrefab, spawnPos);
        if (mainBoss == null) return;

        string displayName = bossNameText != null && !string.IsNullOrEmpty(bossNameText.text)
            ? bossNameText.text
            : bossPrefab.name;

        // Check if this is the Evil Creature Duo Boss (spawns Red & Blue together!)
        if (mainBoss.TryGetComponent<EvilCreatureBoss>(out var evilMain) && evilMain.duoPartnerPrefab != null)
        {
            Vector2 awayDir = player != null
                ? ((Vector2)(player.position - spawnPos)).normalized
                : Vector2.left;
            Vector3 partnerPos = ComputeFairBossSpawnPosition(awayDir);
            GameObject partnerObj = SpawnSingleBossInstance(evilMain.duoPartnerPrefab, partnerPos);

            if (partnerObj != null && partnerObj.TryGetComponent<EvilCreatureBoss>(out var evilPartner))
            {
                evilMain.LinkPartner(evilPartner);
                evilPartner.LinkPartner(evilMain);
            }

            displayName = "Twin Evil Creatures (Red & Blue)";
            if (bossNameText != null)
            {
                bossNameText.text = displayName;
            }
        }

        displayedBossFill = 1f;
        if (healthBar != null) healthBar.fillAmount = 1f;

        ToggleExpBar(false);

        var feel = GameFeelManager.EnsureInstance();
        feel.PlayBossWarning(displayName);
    }

    private GameObject SpawnSingleBossInstance(GameObject prefab, Vector3 spawnPos)
    {
        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);
        if (!obj.CompareTag("Enemy")) obj.tag = "Enemy";

        IBoss bossScript = obj.GetComponent<IBoss>();
        if (bossScript != null)
        {
            if (bossNameText != null) bossScript.InitializeBoss(bossNameText);
            activeBossObjects.Add(obj);
            activeBossScripts.Add(bossScript);
        }

        if (obj.TryGetComponent<BossBase>(out var bossBase) && playerCharacter != null)
        {
            bossBase.ApplyWaveScaling(playerCharacter.currentWave);
        }

        var feel = GameFeelManager.EnsureInstance();
        feel.SpawnShockwaveRing(spawnPos, GameFeelManager.PaletteCrimson, 0.5f, 5.5f, 0.55f);
        feel.SpawnBurst(spawnPos, GameFeelManager.PaletteCrimson, 24, 2f, 5.5f, 0.3f, 0.6f);
        return obj;
    }

    private Vector3 ComputeFairBossSpawnPosition(Vector2 preferredDirection)
    {
        if (player == null) return transform.position;

        Vector2 dir = preferredDirection.sqrMagnitude > 0.01f
            ? preferredDirection.normalized
            : Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
        return player.position + new Vector3(dir.x, dir.y, 0f) * bossSpawnDistance;
    }

    private void UpdateHealthBar()
    {
        if (healthBar == null || activeBossScripts.Count == 0) return;

        float totalCur = 0f;
        float totalMax = 0f;
        for (int i = 0; i < activeBossScripts.Count; i++)
        {
            if (activeBossScripts[i] == null) continue;
            totalCur += Mathf.Max(0f, activeBossScripts[i].GetCurrentHealth());
            totalMax += Mathf.Max(1f, activeBossScripts[i].GetMaxHealth());
        }

        float targetFill = totalMax > 0f ? Mathf.Clamp01(totalCur / totalMax) : 0f;
        displayedBossFill = Mathf.Lerp(displayedBossFill, targetFill, Time.deltaTime * 10f);
        healthBar.fillAmount = displayedBossFill;

        if (bossSubStatusText != null)
        {
            if (activeBossScripts.Count >= 2)
            {
                float hp0 = activeBossScripts[0] != null ? Mathf.Clamp01(activeBossScripts[0].GetCurrentHealth() / Mathf.Max(1f, activeBossScripts[0].GetMaxHealth())) : 0f;
                float hp1 = activeBossScripts[1] != null ? Mathf.Clamp01(activeBossScripts[1].GetCurrentHealth() / Mathf.Max(1f, activeBossScripts[1].GetMaxHealth())) : 0f;
                int p0 = Mathf.RoundToInt(hp0 * 100f);
                int p1 = Mathf.RoundToInt(hp1 * 100f);
                string label = $"<color=#FF5C6C>CRIMSON {p0}%</color>   •   <color=#5CC8FF>AZURE {p1}%</color>";
                if (bossSubStatusText.text != label) bossSubStatusText.text = label;
                if (!bossSubStatusText.gameObject.activeSelf) bossSubStatusText.gameObject.SetActive(true);
            }
            else if (bossSubStatusText.gameObject.activeSelf)
            {
                bossSubStatusText.gameObject.SetActive(false);
            }
        }
    }

    public void ToggleExpBar(bool expBarActive)
    {
        if (expBarCanvas != null) expBarCanvas.SetActive(expBarActive);
        if (golemHealthBarCanvas != null) golemHealthBarCanvas.SetActive(!expBarActive);
    }

    public void OnBossDeath(IBoss deadBoss = null)
    {
        if (deadBoss != null)
        {
            int idx = activeBossScripts.IndexOf(deadBoss);
            if (idx >= 0)
            {
                activeBossScripts.RemoveAt(idx);
                if (idx < activeBossObjects.Count) activeBossObjects.RemoveAt(idx);
            }
        }
        else
        {
            PruneDeadBossReferences();
        }

        // Wait until ALL active bosses (both Evil Creature Red & Blue) are defeated!
        if (activeBossScripts.Count > 0)
        {
            return;
        }

        CompleteBossEncounter();
    }

    private void PruneDeadBossReferences()
    {
        for (int i = activeBossScripts.Count - 1; i >= 0; i--)
        {
            bool invalid = activeBossScripts[i] == null
                || (i < activeBossObjects.Count && activeBossObjects[i] == null)
                || activeBossScripts[i].GetCurrentHealth() <= 0f;
            if (invalid)
            {
                activeBossScripts.RemoveAt(i);
                if (i < activeBossObjects.Count) activeBossObjects.RemoveAt(i);
            }
        }
    }

    private void CompleteBossEncounter()
    {
        activeBossObjects.Clear();
        activeBossScripts.Clear();
        isWaitingForWaveClear = false;
        pendingBossPrefab = null;
        ToggleExpBar(true);

        // Resume regular enemy spawning now that the boss is defeated!
        SetAllSpawnersPaused(false);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ShowBanner("BOSS DEFEATED!", GameFeelManager.PaletteEmberGold, 1.5f);
        }

        if (playerCharacter != null)
        {
            if (playerCharacter.healthbar != null)
            {
                playerCharacter.healthbar.AddHealth(Mathf.Max(6, playerCharacter.maxHealth / 4));
            }
            StartCoroutine(DelayedBossRewardXp());
        }
    }

    private IEnumerator DelayedBossRewardXp()
    {
        yield return new WaitForSeconds(0.55f);
        if (playerCharacter != null)
        {
            playerCharacter.AddExperience(Mathf.Max(40, playerCharacter.maxExp / 2));
        }
    }
}
