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

    // Non-overlapping Top-Right survival HUD (Timer | Kills)
    private TMP_Text survivalHudText;
    private Character playerCharacter;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        PoolManager.EnsureInstance();
        GameFeelManager.EnsureInstance();
        SpellVisualLibrary.EnsureInstance();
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

        CreateSurvivalHud();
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
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Place cleanly at Top-Left corner so it never overlaps Top-Center EXP/Level or Top-Right UI
        var pillGo = new GameObject("TopLeftHudPill");
        pillGo.transform.SetParent(canvasGo.transform, false);
        var rect = pillGo.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, -18f);
        rect.sizeDelta = new Vector2(360f, 44f);

        var bg = pillGo.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.12f, 0.74f);
        bg.raycastTarget = false;

        var textGo = new GameObject("HudText");
        textGo.transform.SetParent(pillGo.transform, false);
        survivalHudText = textGo.AddComponent<TextMeshProUGUI>();
        survivalHudText.alignment = TextAlignmentOptions.Center;
        survivalHudText.fontSize = 22f;
        survivalHudText.fontStyle = FontStyles.Bold;
        survivalHudText.color = new Color(0.95f, 0.96f, 1f, 1f);
        survivalHudText.raycastTarget = false;

        var textRect = survivalHudText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 0f);
        textRect.offsetMax = new Vector2(-10f, 0f);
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
    }

    private void UpdateSurvivalHud()
    {
        if (survivalHudText == null) return;

        int minutes = Mathf.FloorToInt(ElapsedRunTime / 60f);
        int seconds = Mathf.FloorToInt(ElapsedRunTime % 60f);

        if (isWaitingForWaveClear)
        {
            int left = EnemySpawner.GetAliveRegularEnemyCount();
            survivalHudText.text = $"{minutes:00}:{seconds:00}  |  CLEAR FOES: {left}";
        }
        else if (IsBossActive)
        {
            survivalHudText.text = $"{minutes:00}:{seconds:00}  |  KILLS {TotalKills}  |  BOSS FIGHT!";
        }
        else
        {
            int nextBossLv = playerCharacter != null ? playerCharacter.GetNextBossLevel() : 5;
            survivalHudText.text = $"{minutes:00}:{seconds:00}  |  KILLS {TotalKills}  |  BOSS LV {nextBossLv}";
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
        foreach (var spawner in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
        {
            if (spawner != null) spawner.SetSpawningPaused(paused);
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
