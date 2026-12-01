using System.Collections;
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

    private GameObject currentGolem;
    private IBoss currentGolemScript;
    private float displayedBossFill = 1f;

    public bool IsBossActive => currentGolem != null && currentGolemScript != null;
    public float ElapsedRunTime { get; private set; }
    public int TotalKills { get; private set; }

    // Runtime top-center survival HUD (Timer | Kills | Level)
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

        // Ensure RoguelikeSkillManager is present on player or GameManager
        var skillMgr = FindFirstObjectByType<RoguelikeSkillManager>();
        if (skillMgr == null && player != null)
        {
            skillMgr = player.gameObject.AddComponent<RoguelikeSkillManager>();
        }

        CreateSurvivalHud();
        ToggleExpBar(true);
    }

    private void DisableLegacyNoisySpawners()
    {
        // Disable legacy floating orb/buff spawners that conflict with the Vampire Survivors roguelike skill system
        foreach (var orb in FindObjectsByType<OrbSpawner>(FindObjectsSortMode.None))
            orb.gameObject.SetActive(false);

        foreach (var bm in FindObjectsByType<BuffManager>(FindObjectsSortMode.None))
            bm.gameObject.SetActive(false);

        foreach (var bl in FindObjectsByType<BuffLighting>(FindObjectsSortMode.None))
            bl.gameObject.SetActive(false);

        // Disable duplicate broken RandomPosSpawn ("randomloc") that spawned raw Spawn Enemy prefabs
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

        var pillGo = new GameObject("TopHudPill");
        pillGo.transform.SetParent(canvasGo.transform, false);
        var rect = pillGo.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -16f);
        rect.sizeDelta = new Vector2(480f, 48f);

        var bg = pillGo.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.12f, 0.72f);
        bg.raycastTarget = false;

        var textGo = new GameObject("HudText");
        textGo.transform.SetParent(pillGo.transform, false);
        survivalHudText = textGo.AddComponent<TextMeshProUGUI>();
        survivalHudText.alignment = TextAlignmentOptions.Center;
        survivalHudText.fontSize = 24f;
        survivalHudText.fontStyle = FontStyles.Bold;
        survivalHudText.color = new Color(0.95f, 0.96f, 1f, 1f);
        survivalHudText.raycastTarget = false;

        var textRect = survivalHudText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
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

        if (currentGolem != null && currentGolemScript != null)
        {
            UpdateHealthBar();
        }
        else if (currentGolem == null && currentGolemScript != null)
        {
            // Failsafe if boss was unexpectedly destroyed
            OnBossDeath();
        }

        UpdateSurvivalHud();
    }

    private void UpdateSurvivalHud()
    {
        if (survivalHudText == null) return;

        int minutes = Mathf.FloorToInt(ElapsedRunTime / 60f);
        int seconds = Mathf.FloorToInt(ElapsedRunTime % 60f);
        int level = playerCharacter != null ? playerCharacter.currentLevel : 1;
        survivalHudText.text = $"{minutes:00}:{seconds:00}   |   LVL {level}   |   KILLS {TotalKills}";
    }

    public void RegisterKill(int scoreReward)
    {
        TotalKills++;
        if (ScoreManager.Instance != null && scoreReward > 0)
        {
            ScoreManager.Instance.AddScore(scoreReward);
        }
    }

    public void SummonBoss(GameObject bossPrefab)
    {
        if (currentGolem != null || bossPrefab == null) return;

        Vector3 spawnPos = ComputeFairBossSpawnPosition();
        currentGolem = Instantiate(bossPrefab, spawnPos, Quaternion.identity);

        // Ensure boss has Enemy tag so all weapons/skills recognize it
        if (!currentGolem.CompareTag("Enemy"))
        {
            currentGolem.tag = "Enemy";
        }

        IBoss bossScript = currentGolem.GetComponent<IBoss>();
        if (bossScript != null)
        {
            if (bossNameText != null)
            {
                bossScript.InitializeBoss(bossNameText);
            }
            currentGolemScript = bossScript;
        }

        // Scale boss HP gently with wave/level progression
        var bossBase = currentGolem.GetComponent<BossBase>();
        if (bossBase != null && playerCharacter != null)
        {
            bossBase.ApplyWaveScaling(playerCharacter.currentWave);
        }

        displayedBossFill = 1f;
        if (healthBar != null)
        {
            healthBar.fillAmount = 1f;
        }

        ToggleExpBar(false);

        string displayName = bossNameText != null && !string.IsNullOrEmpty(bossNameText.text)
            ? bossNameText.text
            : bossPrefab.name;

        var feel = GameFeelManager.EnsureInstance();
        feel.PlayBossWarning(displayName);
        feel.SpawnShockwaveRing(spawnPos, GameFeelManager.PaletteCrimson, 0.5f, 5.5f, 0.55f);
        feel.SpawnBurst(spawnPos, GameFeelManager.PaletteCrimson, 24, 2f, 5.5f, 0.3f, 0.6f);
    }

    private Vector3 ComputeFairBossSpawnPosition()
    {
        if (player == null) return transform.position;

        // Spawn at a readable distance around the player (not directly on top of them)
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
        return player.position + new Vector3(dir.x, dir.y, 0f) * bossSpawnDistance;
    }

    private void UpdateHealthBar()
    {
        if (currentGolemScript == null || healthBar == null) return;

        float maxHp = Mathf.Max(1f, currentGolemScript.GetMaxHealth());
        float targetFill = Mathf.Clamp01(currentGolemScript.GetCurrentHealth() / maxHp);
        displayedBossFill = Mathf.Lerp(displayedBossFill, targetFill, Time.deltaTime * 10f);
        healthBar.fillAmount = displayedBossFill;
    }

    public void ToggleExpBar(bool expBarActive)
    {
        if (expBarCanvas != null)
        {
            expBarCanvas.SetActive(expBarActive);
        }
        if (golemHealthBarCanvas != null)
        {
            golemHealthBarCanvas.SetActive(!expBarActive);
        }
    }

    public void OnBossDeath()
    {
        currentGolem = null;
        currentGolemScript = null;
        ToggleExpBar(true);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ShowBanner("BOSS DEFEATED!", GameFeelManager.PaletteEmberGold, 1.5f);
        }

        // Reward player with a juicy heal + bonus XP burst on boss kill
        if (playerCharacter != null)
        {
            if (playerCharacter.healthbar != null)
            {
                playerCharacter.healthbar.AddHealth(Mathf.Max(5, playerCharacter.maxHealth / 5));
            }
            StartCoroutine(DelayedBossRewardXp());
        }
    }

    private IEnumerator DelayedBossRewardXp()
    {
        yield return new WaitForSeconds(0.6f);
        if (playerCharacter != null)
        {
            playerCharacter.AddExperience(Mathf.Max(35, playerCharacter.maxExp / 2));
        }
    }
}
