using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Character : MonoBehaviour
{
    [Header("Health & EXP (Scene Compatible)")]
    [SerializeField] public int currentHealth = 30;
    [SerializeField] public int maxHealth = 30;
    [SerializeField] public int currentExp = 0;
    [SerializeField] public int maxExp = 24;
    [SerializeField] private Image expBar;
    [SerializeField] public int currentWave = 1;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private GamaManager gamaManager;
    [SerializeField] private GameObject[] bossPrefabs;
    [SerializeField] private EnemySpawner enemySpawner;
    public LevelupManager levelupManager;
    public int currentShield = 0;
    public int maxShield = 10;
    public Healthbar healthbar;

    [Header("Roguelike Stats")]
    public int currentLevel = 1;
    public float damageMultiplier = 1f;
    public float cooldownMultiplier = 1f;
    public float moveSpeedMultiplier = 1f;
    public float pickupRadius = 2.8f;
    public float critChance = 0.12f;
    public float critMultiplier = 1.75f;
    public float hpRegenPerSecond = 0f;
    public float shieldRegenInterval = 0f;

    [Header("Progression Cadence")]
    [SerializeField] private int levelsPerSkillChoice = 1;
    [SerializeField] private int levelsPerBoss = 5;

    private float displayedExpFill;
    private float hpRegenBuffer;
    private float shieldRegenTimer;
    private int bossesSpawnedCount;

    private void Start()
    {
        if (maxHealth < 40) maxHealth = 40;
        if (currentHealth <= 0 || currentHealth > maxHealth) currentHealth = maxHealth;

        // Fast, rewarding XP curve tuned for 5-level spell card cadence
        currentExp = 0;
        maxExp = 24;
        displayedExpFill = 0f;
        if (expBar != null) expBar.fillAmount = 0f;

        if (gamaManager == null) gamaManager = FindFirstObjectByType<GamaManager>();
        if (levelupManager == null)
        {
            levelupManager = FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
        }
        if (levelupManager != null && !levelupManager.gameObject.activeSelf)
        {
            levelupManager.gameObject.SetActive(true);
        }
        if (enemySpawner == null) enemySpawner = FindFirstObjectByType<EnemySpawner>();
        if (healthbar == null) healthbar = GetComponent<Healthbar>();

        UpdateWaveText();
    }

    private void Update()
    {
        if (expBar != null && maxExp > 0)
        {
            float targetFill = Mathf.Clamp01((float)currentExp / maxExp);
            displayedExpFill = Mathf.Lerp(displayedExpFill, targetFill, Time.unscaledDeltaTime * 10f);
            expBar.fillAmount = displayedExpFill;
        }

        if (hpRegenPerSecond > 0f && currentHealth > 0 && currentHealth < maxHealth)
        {
            hpRegenBuffer += hpRegenPerSecond * Time.deltaTime;
            if (hpRegenBuffer >= 1f)
            {
                int heal = Mathf.FloorToInt(hpRegenBuffer);
                hpRegenBuffer -= heal;
                if (healthbar != null) healthbar.AddHealth(heal);
            }
        }

        if (shieldRegenInterval > 0f && currentShield < maxShield && currentHealth > 0)
        {
            shieldRegenTimer += Time.deltaTime;
            if (shieldRegenTimer >= shieldRegenInterval)
            {
                shieldRegenTimer = 0f;
                AddShield(2);
            }
        }
    }

    public int GetNextBossLevel()
    {
        int step = Mathf.Max(1, levelsPerBoss);
        int next = ((currentLevel / step) + 1) * step;
        return next;
    }

    public int GetNextCardLevel()
    {
        int step = Mathf.Max(1, levelsPerSkillChoice);
        int next = ((currentLevel / step) + 1) * step;
        return next;
    }

    public float RollDamage(float baseDamage, out bool isCrit)
    {
        isCrit = Random.value < critChance;
        float dmg = baseDamage * damageMultiplier;
        if (isCrit) dmg *= critMultiplier;
        return dmg;
    }

    public void AddExperience(int amount)
    {
        if (amount <= 0) return;
        currentExp += amount;

        while (currentExp >= maxExp)
        {
            currentExp -= maxExp;
            LevelUp();
        }
    }

    private void LevelUp()
    {
        currentLevel++;
        maxHealth += 4;
        if (healthbar != null)
        {
            healthbar.AddHealth(4);
        }

        // Smooth scaling curve so reaching Level 5, 10, 15 feels energetic
        maxExp = Mathf.RoundToInt(maxExp * 1.15f + 7);
        currentWave++;

        UpdateWaveText();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("lvl up", 0.98f, 1.06f, 0.95f);
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.PlayLevelUpMoment(transform.position, currentLevel);
            if (currentWave % 10 == 0)
            {
                GameFeelManager.Instance.ShowBanner($"WAVE {currentWave}! ENEMIES GREW STRONGER!", GameFeelManager.PaletteCrimson, 1.8f);
            }
        }

        if (enemySpawner != null)
        {
            enemySpawner.SetWave(currentWave);
        }

        // Show Roguelike Spell/Upgrade Card Selection on every level up (default levelsPerSkillChoice = 1)
        int cardInterval = Mathf.Max(1, levelsPerSkillChoice);
        if (currentLevel % cardInterval == 0)
        {
            if (levelupManager == null)
            {
                levelupManager = FindFirstObjectByType<LevelupManager>(FindObjectsInactive.Include);
            }
            if (levelupManager != null)
            {
                if (!levelupManager.gameObject.activeSelf) levelupManager.gameObject.SetActive(true);
                levelupManager.ShowLevelUpCanvas();
            }
        }

        // Pause enemy spawning & summon next boss once remaining enemies are cleared (every 5 levels)
        int bossInterval = Mathf.Max(1, levelsPerBoss);
        if (currentLevel % bossInterval == 0 && gamaManager != null && !gamaManager.IsBossEncounterInProgress)
        {
            SummonNextBoss();
        }
    }

    private void SummonNextBoss()
    {
        List<GameObject> validBosses = new List<GameObject>();
        if (bossPrefabs != null)
        {
            for (int i = 0; i < bossPrefabs.Length; i++)
            {
                if (bossPrefabs[i] != null) validBosses.Add(bossPrefabs[i]);
            }
        }

        if (validBosses.Count == 0) return;

        GameObject chosenBoss;
        if (bossesSpawnedCount < validBosses.Count)
        {
            chosenBoss = validBosses[bossesSpawnedCount];
        }
        else
        {
            chosenBoss = validBosses[Random.Range(0, validBosses.Count)];
        }

        bossesSpawnedCount++;
        gamaManager.QueueBossAfterWaveClear(chosenBoss);
    }

    public void IncreaseMaxHealth(int bonus, bool healBonus = true)
    {
        maxHealth += bonus;
        if (healBonus && healthbar != null)
        {
            healthbar.AddHealth(bonus);
        }
    }

    private void UpdateWaveText()
    {
        if (waveText != null)
        {
            waveText.text = currentLevel.ToString();
        }
    }

    public void AddShield(int shieldAmount)
    {
        if (shieldAmount <= 0) return;
        currentShield = Mathf.Min(maxShield, currentShield + shieldAmount);

        if (healthbar != null) healthbar.UpdateShieldBar();
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteArcaneCyan, 0.3f, 1.5f, 0.25f);
        }
    }

    public void ReduceShield(int amount)
    {
        currentShield = Mathf.Max(0, currentShield - amount);
        if (healthbar != null) healthbar.UpdateShieldBar();
    }
}
