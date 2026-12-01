using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RoguelikeUpgradeId
{
    BladeMastery,
    MagicArrowVolley,
    ThunderCall,
    OrbitingObelisks,
    InfernoNova,
    FrostPulse,
    MightTome,
    HasteTome,
    SwiftBoots,
    VitalityHeart,
    ArcaneMagnet,
    AegisWard
}

public class RoguelikeUpgradeData
{
    public RoguelikeUpgradeId Id;
    public string Name;
    public string Category; // "WEAPON", "SPELL", or "PASSIVE"
    public Color AccentColor;
    public int Level;
    public int MaxLevel = 5;

    public string GetNextDescription()
    {
        int next = Level + 1;
        return Id switch
        {
            RoguelikeUpgradeId.BladeMastery => next == 2
                ? "Unlocks Auto-Slash + bigger blade arc & damage"
                : $"Wider blade slash, faster swing & +25% slash damage (Lv {next})",
            RoguelikeUpgradeId.MagicArrowVolley => $"Auto-fires {1 + next / 2} piercing Magic Arrows at nearest foe",
            RoguelikeUpgradeId.ThunderCall => next == 1
                ? "Calls animated lightning strikes on nearby enemies"
                : $"Strikes {1 + next} enemies with AoE thunder bolts",
            RoguelikeUpgradeId.OrbitingObelisks => next == 1
                ? "Summons 2 arcane Obelisks orbiting & shredding foes"
                : $"Increases orbiting Obelisks to {1 + next} with faster spin",
            RoguelikeUpgradeId.InfernoNova => next == 1
                ? "Erupts blazing Fire Pillars in a ring around you"
                : $"Summons {3 + next} scorching Fire Pillars around enemies",
            RoguelikeUpgradeId.FrostPulse => next == 1
                ? "Erupts Stone Spikes from the earth that crush & slow foes"
                : $"Summons {2 + next} massive Rock Eruptions with stronger slow",
            RoguelikeUpgradeId.MightTome => "+18% All Damage & +4% Crit Chance",
            RoguelikeUpgradeId.HasteTome => "-10% Cooldown on all skills & attacks",
            RoguelikeUpgradeId.SwiftBoots => "+12% Movement Speed",
            RoguelikeUpgradeId.VitalityHeart => "+15 Max HP, Heal +15 & +0.6 HP/s Regen",
            RoguelikeUpgradeId.ArcaneMagnet => "+1.4 EXP Gem Magnet Pickup Radius",
            RoguelikeUpgradeId.AegisWard => "+6 Max Shield, +6 Shield Now & Faster Shield Regen",
            _ => "Upgrade power"
        };
    }
}

public class RoguelikeSkillManager : MonoBehaviour
{
    [Header("Native Spell Animation Prefabs (Auto-Resolved if Empty)")]
    public GameObject thunderVfxPrefab;
    public GameObject fireVfxPrefab;
    public GameObject obeliskPrefab;
    public GameObject rockPrefab;

    private Character character;
    private Attack meleeAttack;
    private RangeAttack rangeAttack;

    private readonly Dictionary<RoguelikeUpgradeId, RoguelikeUpgradeData> upgrades = new Dictionary<RoguelikeUpgradeId, RoguelikeUpgradeData>();
    private readonly List<RoguelikeUpgradeData> upgradeList = new List<RoguelikeUpgradeData>();

    // Active skill timers
    private float arrowTimer;
    private float thunderTimer;
    private float infernoTimer;
    private float rockTimer;

    // Orbiting Obelisks runtime state (world-space so player flip never glitches them)
    private readonly List<OrbitingBladeOrb> activeOrbiters = new List<OrbitingBladeOrb>();
    private float orbitAngle;

    private void Awake()
    {
        BuildUpgradeCatalog();
    }

    private void Start()
    {
        character = GetComponent<Character>() ?? FindFirstObjectByType<Character>();
        meleeAttack = GetComponent<Attack>() ?? FindFirstObjectByType<Attack>();
        rangeAttack = FindFirstObjectByType<RangeAttack>();

        AutoResolveNativeSpellPrefabs();

        // Starter build: Blade Mastery Lv 1 + Magic Arrow Lv 1 + Thunder Call Lv 1
        upgrades[RoguelikeUpgradeId.BladeMastery].Level = 1;
        upgrades[RoguelikeUpgradeId.MagicArrowVolley].Level = 1;
        upgrades[RoguelikeUpgradeId.ThunderCall].Level = 1;
        if (meleeAttack != null) meleeAttack.BladeSkillLevel = 1;
    }

    /// <summary>
    /// Automatically extracts the original animated spell prefabs (Thunder, Fire, Obelisk, Rock)
    /// from the scene's OrbSpawner chain if they weren't manually assigned in the Inspector.
    /// </summary>
    private void AutoResolveNativeSpellPrefabs()
    {
        if (thunderVfxPrefab != null && fireVfxPrefab != null && obeliskPrefab != null && rockPrefab != null)
        {
            return;
        }

        var orbSpawners = FindObjectsByType<OrbSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int s = 0; s < orbSpawners.Length; s++)
        {
            var spawner = orbSpawners[s];
            if (spawner == null || spawner.orbPrefabs == null) continue;

            for (int i = 0; i < spawner.orbPrefabs.Length; i++)
            {
                GameObject orb = spawner.orbPrefabs[i];
                if (orb == null) continue;

                var lightningOrb = orb.GetComponent<LightningOrb>();
                if (lightningOrb == null || lightningOrb.buffSpawnerPrefab == null) continue;

                GameObject spawnerPrefab = lightningOrb.buffSpawnerPrefab;

                if (spawnerPrefab.TryGetComponent<BuffSpawner>(out var bs) && bs.buffPrefab != null)
                {
                    string n = bs.buffPrefab.name.ToLowerInvariant();
                    if (thunderVfxPrefab == null && n.Contains("thunder")) thunderVfxPrefab = bs.buffPrefab;
                    else if (fireVfxPrefab == null && n.Contains("fire")) fireVfxPrefab = bs.buffPrefab;
                }

                if (spawnerPrefab.TryGetComponent<ObeliskSpawner>(out var os) && os.buffPrefab != null)
                {
                    if (obeliskPrefab == null) obeliskPrefab = os.buffPrefab;
                }

                if (spawnerPrefab.TryGetComponent<BuffRock>(out var br) && br.buffPrefab != null)
                {
                    if (rockPrefab == null) rockPrefab = br.buffPrefab;
                }
            }
        }
    }

    private void BuildUpgradeCatalog()
    {
        upgradeList.Clear();
        upgrades.Clear();

        void Add(RoguelikeUpgradeId id, string name, string cat, Color col)
        {
            var data = new RoguelikeUpgradeData
            {
                Id = id,
                Name = name,
                Category = cat,
                AccentColor = col,
                Level = 0,
                MaxLevel = 5
            };
            upgrades[id] = data;
            upgradeList.Add(data);
        }

        Add(RoguelikeUpgradeId.BladeMastery, "Blade Mastery", "WEAPON", GameFeelManager.PaletteEmberGold);
        Add(RoguelikeUpgradeId.MagicArrowVolley, "Magic Arrow", "WEAPON", GameFeelManager.PaletteArcaneCyan);
        Add(RoguelikeUpgradeId.ThunderCall, "Thunder Call", "SPELL", GameFeelManager.PaletteVoidViolet);
        Add(RoguelikeUpgradeId.OrbitingObelisks, "Arcane Obelisks", "SPELL", GameFeelManager.PaletteArcaneCyan);
        Add(RoguelikeUpgradeId.InfernoNova, "Inferno Pillars", "SPELL", new Color(1f, 0.45f, 0.16f, 1f));
        Add(RoguelikeUpgradeId.FrostPulse, "Rock Eruption", "SPELL", new Color(0.82f, 0.68f, 0.45f, 1f));

        Add(RoguelikeUpgradeId.MightTome, "Might Tome", "PASSIVE", GameFeelManager.PaletteCrimson);
        Add(RoguelikeUpgradeId.HasteTome, "Haste Tome", "PASSIVE", GameFeelManager.PaletteEmberGold);
        Add(RoguelikeUpgradeId.SwiftBoots, "Swift Boots", "PASSIVE", GameFeelManager.PaletteEmerald);
        Add(RoguelikeUpgradeId.VitalityHeart, "Vitality Heart", "PASSIVE", GameFeelManager.PaletteEmerald);
        Add(RoguelikeUpgradeId.ArcaneMagnet, "Arcane Magnet", "PASSIVE", GameFeelManager.PaletteArcaneCyan);
        Add(RoguelikeUpgradeId.AegisWard, "Aegis Ward", "PASSIVE", GameFeelManager.PaletteVoidViolet);
    }

    public List<RoguelikeUpgradeData> GetRandomChoices(int count = 3)
    {
        List<RoguelikeUpgradeData> activeCandidates = new List<RoguelikeUpgradeData>();
        List<RoguelikeUpgradeData> passiveCandidates = new List<RoguelikeUpgradeData>();

        for (int i = 0; i < upgradeList.Count; i++)
        {
            if (upgradeList[i].Level >= upgradeList[i].MaxLevel) continue;
            if (upgradeList[i].Category == "SPELL" || upgradeList[i].Category == "WEAPON")
                activeCandidates.Add(upgradeList[i]);
            else
                passiveCandidates.Add(upgradeList[i]);
        }

        ShuffleList(activeCandidates);
        ShuffleList(passiveCandidates);

        List<RoguelikeUpgradeData> result = new List<RoguelikeUpgradeData>(count);
        int activePickTarget = Mathf.Min(2, activeCandidates.Count);
        for (int i = 0; i < activePickTarget && result.Count < count; i++)
        {
            result.Add(activeCandidates[i]);
        }

        List<RoguelikeUpgradeData> remaining = new List<RoguelikeUpgradeData>();
        for (int i = activePickTarget; i < activeCandidates.Count; i++) remaining.Add(activeCandidates[i]);
        remaining.AddRange(passiveCandidates);
        ShuffleList(remaining);

        for (int i = 0; i < remaining.Count && result.Count < count; i++)
        {
            result.Add(remaining[i]);
        }

        ShuffleList(result);
        return result;
    }

    private static void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public List<RoguelikeUpgradeData> GetAcquiredUpgrades()
    {
        List<RoguelikeUpgradeData> owned = new List<RoguelikeUpgradeData>();
        for (int i = 0; i < upgradeList.Count; i++)
        {
            if (upgradeList[i].Level > 0) owned.Add(upgradeList[i]);
        }
        return owned;
    }

    public void ApplyUpgrade(RoguelikeUpgradeId id)
    {
        if (!upgrades.TryGetValue(id, out var data)) return;
        if (data.Level >= data.MaxLevel) return;

        data.Level++;

        switch (id)
        {
            case RoguelikeUpgradeId.BladeMastery:
                if (meleeAttack != null) meleeAttack.BladeSkillLevel = data.Level;
                break;

            case RoguelikeUpgradeId.OrbitingObelisks:
                RebuildOrbiters(1 + data.Level);
                break;

            case RoguelikeUpgradeId.MightTome:
                if (character != null)
                {
                    character.damageMultiplier += 0.18f;
                    character.critChance = Mathf.Min(0.65f, character.critChance + 0.04f);
                }
                break;

            case RoguelikeUpgradeId.HasteTome:
                if (character != null)
                {
                    character.cooldownMultiplier = Mathf.Max(0.45f, character.cooldownMultiplier * 0.90f);
                }
                break;

            case RoguelikeUpgradeId.SwiftBoots:
                if (character != null)
                {
                    character.moveSpeedMultiplier += 0.12f;
                }
                break;

            case RoguelikeUpgradeId.VitalityHeart:
                if (character != null)
                {
                    character.IncreaseMaxHealth(15, true);
                    character.hpRegenPerSecond += 0.6f;
                }
                break;

            case RoguelikeUpgradeId.ArcaneMagnet:
                if (character != null)
                {
                    character.pickupRadius += 1.4f;
                }
                break;

            case RoguelikeUpgradeId.AegisWard:
                if (character != null)
                {
                    character.maxShield += 6;
                    character.AddShield(6);
                    character.shieldRegenInterval = Mathf.Max(2.5f, 8f - data.Level * 1.1f);
                }
                break;
        }
    }

    private void Update()
    {
        if (character == null || character.currentHealth <= 0) return;
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;

        float dt = Time.deltaTime;
        float cdMult = character.cooldownMultiplier;

        TickMagicArrow(dt, cdMult);
        TickThunderCall(dt, cdMult);
        TickInfernoPillars(dt, cdMult);
        TickRockEruption(dt, cdMult);
        TickOrbiters(dt);
    }

    #region Active Skill 1: Magic Arrow Volley (Native Magic Arrow Prefab)

    private void TickMagicArrow(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.MagicArrowVolley].Level;
        if (lv <= 0 || rangeAttack == null) return;

        float interval = Mathf.Max(0.32f, (1.15f - lv * 0.12f) * cdMult);
        arrowTimer += dt;
        if (arrowTimer < interval) return;

        Transform target = FindNearestDamageable(12f);
        if (target == null) return;

        arrowTimer = 0f;
        Vector2 baseDir = ((Vector2)target.position - (Vector2)transform.position).normalized;
        int shotCount = 1 + lv / 2;
        int pierce = 1 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
        float baseDamage = 2.0f + lv * 0.85f;
        float spreadStep = 10f;

        for (int i = 0; i < shotCount; i++)
        {
            float offsetAngle = (i - (shotCount - 1) * 0.5f) * spreadStep;
            Vector2 dir = Quaternion.Euler(0f, 0f, offsetAngle) * baseDir;
            rangeAttack.FirePooledArrow(transform.position, dir, baseDamage, pierce);
        }
    }

    #endregion

    #region Active Skill 2: Thunder Call (Native Thunder.prefab Animation + SFX)

    private void TickThunderCall(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.ThunderCall].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(0.9f, (2.4f - lv * 0.24f) * cdMult);
        thunderTimer += dt;
        if (thunderTimer < interval) return;

        List<IDamageable> targets = FindRandomDamageables(10.5f, 1 + lv);
        if (targets.Count == 0) return;

        thunderTimer = 0f;
        StartCoroutine(CastThunderChain(targets, lv));
    }

    private IEnumerator CastThunderChain(List<IDamageable> targets, int lv)
    {
        float radius = 1.75f + lv * 0.2f;
        float baseDmg = 3.5f + lv * 1.8f;

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 strikePos = targets[i].DamageTransform.position;

            SpawnNativeSpellVfx(thunderVfxPrefab, strikePos, 0.9f + lv * 0.08f, 0.85f);

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(strikePos, GameFeelManager.PaletteVoidViolet, 0.2f, radius * 1.8f, 0.28f);
                GameFeelManager.Instance.SpawnBurst(strikePos, GameFeelManager.PaletteArcaneCyan, 10, 1.8f, 4.5f, 0.18f, 0.32f);
                GameFeelManager.Instance.Shake(0.15f, 0.12f);
            }

            ApplySpellAoEDamage(strikePos, radius, baseDmg, 2.5f, applySlow: false);
            yield return new WaitForSeconds(0.10f);
        }
    }

    #endregion

    #region Active Skill 3: Orbiting Arcane Obelisks (Native Obelisk.prefab Animation)

    private class OrbitingBladeOrb
    {
        public GameObject Root;
        public float AngleOffset;
        public readonly Dictionary<int, float> LastHitTimes = new Dictionary<int, float>();
    }

    private void RebuildOrbiters(int count)
    {
        for (int i = 0; i < activeOrbiters.Count; i++)
        {
            if (activeOrbiters[i].Root != null) Destroy(activeOrbiters[i].Root);
        }
        activeOrbiters.Clear();

        var feel = GameFeelManager.EnsureInstance();

        for (int i = 0; i < count; i++)
        {
            GameObject orb;
            if (obeliskPrefab != null)
            {
                orb = Instantiate(obeliskPrefab, transform.position, Quaternion.identity);
                orb.transform.localScale = Vector3.one * 0.62f;

                if (orb.TryGetComponent<Thunder>(out var th))
                {
                    th.damage = 0f;
                    th.autoDespawn = false;
                    th.OnSpawnFromPool(); // Plays native Obelisk SFX & animation cleanly
                }
                if (orb.TryGetComponent<Collider2D>(out var col))
                {
                    col.enabled = false;
                }
            }
            else
            {
                orb = new GameObject($"ArcaneObelisk_{i}");
                var sr = orb.AddComponent<SpriteRenderer>();
                sr.sprite = feel.GetSoftCircleSprite();
                sr.color = GameFeelManager.PaletteArcaneCyan;
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 15;
                orb.transform.localScale = Vector3.one * 0.72f;
            }

            orb.transform.SetParent(null);
            activeOrbiters.Add(new OrbitingBladeOrb
            {
                Root = orb,
                AngleOffset = (360f / count) * i
            });
        }
    }

    private void TickOrbiters(float dt)
    {
        int lv = upgrades[RoguelikeUpgradeId.OrbitingObelisks].Level;
        if (lv <= 0 || activeOrbiters.Count == 0) return;

        float orbitRadius = 2.6f + lv * 0.18f;
        float angularSpeed = 135f + lv * 22f;
        float hitRadius = 0.85f;
        float hitCooldown = 0.35f;
        float baseDmg = 2.4f + lv * 1.15f;

        orbitAngle = (orbitAngle + angularSpeed * dt) % 360f;
        Vector3 center = transform.position;
        float now = Time.time;

        for (int i = 0; i < activeOrbiters.Count; i++)
        {
            var orb = activeOrbiters[i];
            if (orb.Root == null) continue;

            float rad = (orbitAngle + orb.AngleOffset) * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitRadius;
            orb.Root.transform.position = pos;

            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, hitRadius);
            for (int h = 0; h < hits.Length; h++)
            {
                IDamageable target = hits[h].GetComponent<IDamageable>() ?? hits[h].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;

                int id = target.DamageTransform.gameObject.GetInstanceID();
                if (orb.LastHitTimes.TryGetValue(id, out float lastHit) && now - lastHit < hitCooldown) continue;
                orb.LastHitTimes[id] = now;

                bool isCrit = false;
                float dmg = character.RollDamage(baseDmg, out isCrit);
                Vector2 kb = ((Vector2)target.DamageTransform.position - (Vector2)center).normalized * 3.5f;
                target.TakeDamage(dmg, kb, isCrit);
            }
        }
    }

    #endregion

    #region Active Skill 4: Inferno Pillars (Native Fire.prefab Animation + SFX)

    private void TickInfernoPillars(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.InfernoNova].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.35f, (3.2f - lv * 0.30f) * cdMult);
        infernoTimer += dt;
        if (infernoTimer < interval) return;
        infernoTimer = 0f;

        StartCoroutine(CastInfernoPillars(lv));
    }

    private IEnumerator CastInfernoPillars(int lv)
    {
        int pillarCount = 3 + lv;
        float baseDmg = 3.2f + lv * 1.5f;
        float hitRadius = 1.65f + lv * 0.15f;
        float ringRadius = 3.1f + lv * 0.25f;
        Vector3 origin = transform.position;

        float startAngle = Random.Range(0f, 360f);
        Color fireColor = new Color(1f, 0.45f, 0.14f, 0.95f);

        for (int i = 0; i < pillarCount; i++)
        {
            float angle = (startAngle + (360f / pillarCount) * i) * Mathf.Deg2Rad;
            Vector3 pos = origin + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * ringRadius;

            SpawnNativeSpellVfx(fireVfxPrefab, pos, 0.85f + lv * 0.08f, 0.95f);

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(pos, fireColor, 0.25f, hitRadius * 1.8f, 0.3f);
                GameFeelManager.Instance.SpawnBurst(pos, fireColor, 10, 1.5f, 4.2f, 0.2f, 0.38f);
            }

            ApplySpellAoEDamage(pos, hitRadius, baseDmg, 3.2f, applySlow: false);
            yield return new WaitForSeconds(0.06f);
        }
    }

    #endregion

    #region Active Skill 5: Rock Eruption (Native Rock.prefab Animation + SFX + Slow)

    private void TickRockEruption(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.FrostPulse].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.5f, (3.6f - lv * 0.32f) * cdMult);
        rockTimer += dt;
        if (rockTimer < interval) return;

        List<IDamageable> targets = FindRandomDamageables(9.5f, 2 + lv);
        if (targets.Count == 0) return;

        rockTimer = 0f;
        StartCoroutine(CastRockEruptions(targets, lv));
    }

    private IEnumerator CastRockEruptions(List<IDamageable> targets, int lv)
    {
        float radius = 2.0f + lv * 0.22f;
        float baseDmg = 3.0f + lv * 1.4f;
        float slowDuration = 2.0f + lv * 0.35f;
        Color earthColor = new Color(0.88f, 0.72f, 0.45f, 0.95f);

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 pos = targets[i].DamageTransform.position;

            SpawnNativeSpellVfx(rockPrefab, pos, 0.9f + lv * 0.08f, 0.95f);

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(pos, earthColor, 0.3f, radius * 1.9f, 0.34f);
                GameFeelManager.Instance.SpawnBurst(pos, earthColor, 12, 1.8f, 4.5f, 0.22f, 0.4f);
                GameFeelManager.Instance.Shake(0.2f, 0.14f);
            }

            ApplySpellAoEDamage(pos, radius, baseDmg, 4.0f, applySlow: true, slowDuration: slowDuration);
            yield return new WaitForSeconds(0.09f);
        }
    }

    #endregion

    #region Shared Spell VFX & Targeting Helpers

    private void SpawnNativeSpellVfx(GameObject prefab, Vector3 pos, float scale, float duration)
    {
        if (prefab == null) return;

        GameObject vfx = PoolManager.EnsureInstance().Spawn(prefab, pos, Quaternion.identity);
        if (vfx == null) return;

        vfx.transform.localScale = Vector3.one * scale;
        if (vfx.TryGetComponent<Thunder>(out var th))
        {
            th.damage = 0f; // Avoid double hits; RoguelikeSkillManager handles scaled crit/AoE damage
            th.autoDespawn = true;
            th.overrideDuration = duration;
            th.OnSpawnFromPool();
        }
    }

    private void ApplySpellAoEDamage(Vector3 center, float radius, float baseDmg, float knockbackForce, bool applySlow, float slowDuration = 2f)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        HashSet<int> hitIds = new HashSet<int>();

        for (int i = 0; i < hits.Length; i++)
        {
            IDamageable target = hits[i].GetComponent<IDamageable>() ?? hits[i].GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) continue;

            int id = target.DamageTransform.gameObject.GetInstanceID();
            if (!hitIds.Add(id)) continue;

            bool isCrit = false;
            float dmg = character.RollDamage(baseDmg, out isCrit);
            Vector2 kb = ((Vector2)target.DamageTransform.position - (Vector2)center).normalized * knockbackForce;
            target.TakeDamage(dmg, kb, isCrit);

            if (applySlow)
            {
                if (hits[i].TryGetComponent<EnemyMelee>(out var melee)) melee.ApplySlow(0.5f, slowDuration);
                if (hits[i].TryGetComponent<EnemyRange>(out var range)) range.ApplySlow(0.5f, slowDuration);
            }
        }
    }

    private Transform FindNearestDamageable(float maxRange)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, maxRange);
        Transform best = null;
        float bestDistSqr = maxRange * maxRange;

        for (int i = 0; i < hits.Length; i++)
        {
            IDamageable d = hits[i].GetComponent<IDamageable>() ?? hits[i].GetComponentInParent<IDamageable>();
            if (d == null || !d.IsAlive) continue;

            float dSqr = (d.DamageTransform.position - transform.position).sqrMagnitude;
            if (dSqr < bestDistSqr)
            {
                bestDistSqr = dSqr;
                best = d.DamageTransform;
            }
        }
        return best;
    }

    private List<IDamageable> FindRandomDamageables(float maxRange, int count)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, maxRange);
        HashSet<int> seen = new HashSet<int>();
        List<IDamageable> list = new List<IDamageable>();

        for (int i = 0; i < hits.Length; i++)
        {
            IDamageable d = hits[i].GetComponent<IDamageable>() ?? hits[i].GetComponentInParent<IDamageable>();
            if (d == null || !d.IsAlive) continue;
            if (seen.Add(d.DamageTransform.gameObject.GetInstanceID()))
            {
                list.Add(d);
            }
        }

        ShuffleList(list);
        if (list.Count > count) list.RemoveRange(count, list.Count - count);
        return list;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < activeOrbiters.Count; i++)
        {
            if (activeOrbiters[i].Root != null) Destroy(activeOrbiters[i].Root);
        }
        activeOrbiters.Clear();
    }

    #endregion
}
