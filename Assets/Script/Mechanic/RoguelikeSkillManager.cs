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
    RockEruption,
    AstralMeteor,
    VoidCrescent,
    IceShatter,
    HolySmite,
    VenomSplash,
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
                ? "Unlocks Auto-Slash + bigger blade arc & slash damage"
                : $"Wider blade slash, faster swing & +25% damage (Lv {next})",
            RoguelikeUpgradeId.MagicArrowVolley => next switch
            {
                2 => "Unlocks Auto-Arrow Volley + Arcane Blue Arrows! Fires 2 piercing shots",
                3 => "Evolves Arrows into VOID PHANTOM ARROWS! Fires 2 heavy piercing shots",
                _ => $"Auto-fires {1 + next / 2} evolved piercing Magic Arrows at nearest foe"
            },
            RoguelikeUpgradeId.ThunderCall => next == 1
                ? "Calls animated lightning bolts on nearby enemies"
                : $"Strikes {1 + next} enemies with AoE thunder bolts",
            RoguelikeUpgradeId.OrbitingObelisks => next == 1
                ? "Summons 2 animated Obelisks orbiting & shredding foes"
                : $"Increases orbiting Obelisks to {1 + next} with faster spin",
            RoguelikeUpgradeId.InfernoNova => next == 1
                ? "Erupts blazing Fire Pillars in a ring around you"
                : $"Summons {3 + next} scorching Fire Pillars around you",
            RoguelikeUpgradeId.RockEruption => next == 1
                ? "Erupts Stone Spikes from earth that crush & slow foes"
                : $"Summons {2 + next} massive Rock Eruptions with longer slow",
            RoguelikeUpgradeId.AstralMeteor => next == 1
                ? "Calls cosmic Void Meteors crashing diagonally from the sky"
                : $"Rains {1 + next} explosive Astral Meteors across enemy packs",
            RoguelikeUpgradeId.VoidCrescent => next == 1
                ? "Unleashes piercing shadow slash waves toward nearest enemies"
                : $"Fires {1 + next / 2} huge Void Crescent waves slicing through crowds",
            RoguelikeUpgradeId.IceShatter => next == 1
                ? "Detonates crystalline Ice Shards that freeze & slow nearby foes"
                : $"Triggers {1 + next} Frost Crystal bursts with heavy chill",
            RoguelikeUpgradeId.HolySmite => next == 1
                ? "Drops a radiant Solar Lance onto the strongest foe or Boss"
                : $"Calls {1 + next / 2} Holy Smite lances with guaranteed high Crit",
            RoguelikeUpgradeId.VenomSplash => next == 1
                ? "Detonates toxic Acid Blobs that splash & corrode nearby enemies"
                : $"Triggers {1 + next} Acid Bursts + Venom Stream that melts crowds",
            RoguelikeUpgradeId.MightTome => "+22% All Damage & +5% Crit Chance",
            RoguelikeUpgradeId.HasteTome => "-12% Cooldown on all skills & attacks",
            RoguelikeUpgradeId.SwiftBoots => "+14% Movement Speed",
            RoguelikeUpgradeId.VitalityHeart => "+20 Max HP, Heal +20 & +0.8 HP/s Regen",
            RoguelikeUpgradeId.ArcaneMagnet => "+1.5 EXP Gem Magnet Pickup Radius",
            RoguelikeUpgradeId.AegisWard => "+8 Max Shield, +8 Shield Now & Faster Shield Regen",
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
    private float meteorTimer;
    private float voidWaveTimer;
    private float iceTimer;
    private float smiteTimer;
    private float venomTimer;

    private readonly List<OrbitingBladeOrb> activeOrbiters = new List<OrbitingBladeOrb>();
    private float orbitAngle;

    public const int MaxSpellSlots = 5;

    public int MagicArrowLevel => upgrades.TryGetValue(RoguelikeUpgradeId.MagicArrowVolley, out var d) ? d.Level : 1;

    public int GetOwnedSpellCount()
    {
        int count = 0;
        for (int i = 0; i < upgradeList.Count; i++)
        {
            if (upgradeList[i].Category == "SPELL" && upgradeList[i].Level > 0) count++;
        }
        return count;
    }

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

        // Early game default state: ONLY manual Blade Slash (LMB/Space) & manual Magic Arrow (RMB)!
        // Spells (including Thunder Call / Lightning) stay locked (Level 0) until unlocked via Level-Up!
        upgrades[RoguelikeUpgradeId.BladeMastery].Level = 1;
        upgrades[RoguelikeUpgradeId.MagicArrowVolley].Level = 1;
        upgrades[RoguelikeUpgradeId.ThunderCall].Level = 0;
        if (meleeAttack != null) meleeAttack.BladeSkillLevel = 1;
    }

    private void AutoResolveNativeSpellPrefabs()
    {
        if (thunderVfxPrefab != null && fireVfxPrefab != null && obeliskPrefab != null && rockPrefab != null) return;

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
        Add(RoguelikeUpgradeId.RockEruption, "Rock Eruption", "SPELL", new Color(0.86f, 0.72f, 0.45f, 1f));
        Add(RoguelikeUpgradeId.AstralMeteor, "Astral Meteor", "SPELL", new Color(0.62f, 0.42f, 1f, 1f));
        Add(RoguelikeUpgradeId.VoidCrescent, "Void Crescent", "SPELL", new Color(0.88f, 0.34f, 1f, 1f));
        Add(RoguelikeUpgradeId.IceShatter, "Ice Shatter", "SPELL", new Color(0.45f, 0.90f, 1f, 1f));
        Add(RoguelikeUpgradeId.HolySmite, "Holy Smite", "SPELL", new Color(1f, 0.86f, 0.38f, 1f));
        Add(RoguelikeUpgradeId.VenomSplash, "Venom Splash", "SPELL", new Color(0.42f, 0.96f, 0.34f, 1f));

        Add(RoguelikeUpgradeId.MightTome, "Might Tome", "PASSIVE", GameFeelManager.PaletteCrimson);
        Add(RoguelikeUpgradeId.HasteTome, "Haste Tome", "PASSIVE", GameFeelManager.PaletteEmberGold);
        Add(RoguelikeUpgradeId.SwiftBoots, "Swift Boots", "PASSIVE", GameFeelManager.PaletteEmerald);
        Add(RoguelikeUpgradeId.VitalityHeart, "Vitality Heart", "PASSIVE", GameFeelManager.PaletteEmerald);
        Add(RoguelikeUpgradeId.ArcaneMagnet, "Arcane Magnet", "PASSIVE", GameFeelManager.PaletteArcaneCyan);
        Add(RoguelikeUpgradeId.AegisWard, "Aegis Ward", "PASSIVE", GameFeelManager.PaletteVoidViolet);
    }

    public List<RoguelikeUpgradeData> GetRandomChoices(int count = 3)
    {
        bool spellSlotsFull = GetOwnedSpellCount() >= MaxSpellSlots;
        List<RoguelikeUpgradeData> activeCandidates = new List<RoguelikeUpgradeData>();
        List<RoguelikeUpgradeData> passiveCandidates = new List<RoguelikeUpgradeData>();

        for (int i = 0; i < upgradeList.Count; i++)
        {
            var upg = upgradeList[i];
            if (upg.Level >= upg.MaxLevel) continue;

            // Enforce Max 5 distinct Spell variations: once 5 spells are owned, only offer upgrades to owned spells!
            if (spellSlotsFull && upg.Category == "SPELL" && upg.Level == 0) continue;

            if (upg.Category == "SPELL" || upg.Category == "WEAPON")
                activeCandidates.Add(upg);
            else
                passiveCandidates.Add(upg);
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
                    character.damageMultiplier += 0.22f;
                    character.critChance = Mathf.Min(0.70f, character.critChance + 0.05f);
                }
                break;

            case RoguelikeUpgradeId.HasteTome:
                if (character != null)
                {
                    character.cooldownMultiplier = Mathf.Max(0.42f, character.cooldownMultiplier * 0.88f);
                }
                break;

            case RoguelikeUpgradeId.SwiftBoots:
                if (character != null) character.moveSpeedMultiplier += 0.14f;
                break;

            case RoguelikeUpgradeId.VitalityHeart:
                if (character != null)
                {
                    character.IncreaseMaxHealth(20, true);
                    character.hpRegenPerSecond += 0.8f;
                }
                break;

            case RoguelikeUpgradeId.ArcaneMagnet:
                if (character != null) character.pickupRadius += 1.5f;
                break;

            case RoguelikeUpgradeId.AegisWard:
                if (character != null)
                {
                    character.maxShield += 8;
                    character.AddShield(8);
                    character.shieldRegenInterval = Mathf.Max(2.2f, 7.5f - data.Level * 1.1f);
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
        TickAstralMeteor(dt, cdMult);
        TickVoidCrescent(dt, cdMult);
        TickIceShatter(dt, cdMult);
        TickHolySmite(dt, cdMult);
        TickVenomSplash(dt, cdMult);
        TickOrbiters(dt);
    }

    #region 1. Magic Arrow Volley (Evolves Visually Per Level!)

    private void TickMagicArrow(float dt, float cdMult)
    {
        // Level 1 is manual RMB / Touch Arrow only; Auto-Arrow Volley unlocks at Level 2+ (just like Auto-Slash!)
        int lv = upgrades[RoguelikeUpgradeId.MagicArrowVolley].Level;
        if (lv < 2 || rangeAttack == null) return;

        float interval = Mathf.Max(0.30f, (1.12f - lv * 0.12f) * cdMult);
        arrowTimer += dt;
        if (arrowTimer < interval) return;

        Transform target = FindNearestDamageable(12.5f);
        if (target == null) return;

        arrowTimer = 0f;
        Vector2 baseDir = ((Vector2)target.position - (Vector2)transform.position).normalized;
        int shotCount = 1 + lv / 2;
        int pierce = 1 + (lv >= 2 ? 1 : 0) + (lv >= 4 ? 1 : 0);
        float baseDamage = 2.2f + lv * 1.0f;
        float spreadStep = 10f;

        for (int i = 0; i < shotCount; i++)
        {
            float offsetAngle = (i - (shotCount - 1) * 0.5f) * spreadStep;
            Vector2 dir = Quaternion.Euler(0f, 0f, offsetAngle) * baseDir;
            rangeAttack.FirePooledArrow(transform.position, dir, baseDamage, pierce, lv);
        }
    }

    #endregion

    #region 2. Thunder Call (Native Thunder.prefab)

    private void TickThunderCall(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.ThunderCall].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(0.85f, (2.35f - lv * 0.24f) * cdMult);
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
        float baseDmg = 3.6f + lv * 1.9f;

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

    #region 3. Orbiting Arcane Obelisks (Native Obelisk.prefab)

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
                    th.OnSpawnFromPool();
                }
                if (orb.TryGetComponent<Collider2D>(out var col)) col.enabled = false;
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
            activeOrbiters.Add(new OrbitingBladeOrb { Root = orb, AngleOffset = (360f / count) * i });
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
        float baseDmg = 2.5f + lv * 1.2f;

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

    #region 4. Inferno Pillars (Native Fire.prefab)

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
        float baseDmg = 3.5f + lv * 1.6f;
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

    #region 5. Rock Eruption (Native Rock.prefab + Slow)

    private void TickRockEruption(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.RockEruption].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.5f, (3.5f - lv * 0.30f) * cdMult);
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
        float baseDmg = 3.2f + lv * 1.5f;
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

    #region 6. NEW SPELL: Astral Meteor (sprite-sheet.png Cosmic Comet Rain)

    private void TickAstralMeteor(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.AstralMeteor].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.4f, (3.6f - lv * 0.32f) * cdMult);
        meteorTimer += dt;
        if (meteorTimer < interval) return;

        List<IDamageable> targets = FindRandomDamageables(11f, 1 + lv);
        if (targets.Count == 0) return;

        meteorTimer = 0f;
        StartCoroutine(CastMeteorRain(targets, lv));
    }

    private IEnumerator CastMeteorRain(List<IDamageable> targets, int lv)
    {
        float radius = 2.4f + lv * 0.28f;
        float baseDmg = 5.0f + lv * 2.4f;
        Sprite[] frames = SpellVisualLibrary.Instance != null ? SpellVisualLibrary.Instance.astralMeteorFrames : null;

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 impactPos = targets[i].DamageTransform.position;

            if (frames != null && frames.Length > 0)
            {
                SpriteFrameVFX.SpawnOneShot(frames, impactPos + new Vector3(0.4f, 0.5f, 0f), 2.3f + lv * 0.15f, 20f, 0f, Color.white, "Player", 42);
            }

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(impactPos, GameFeelManager.PaletteVoidViolet, 0.35f, radius * 2.1f, 0.38f);
                GameFeelManager.Instance.SpawnBurst(impactPos, GameFeelManager.PaletteArcaneCyan, 16, 2.2f, 6.0f, 0.25f, 0.45f);
                GameFeelManager.Instance.Shake(0.28f, 0.18f);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("bombSFX", 1.05f, 1.25f, 0.45f);

            ApplySpellAoEDamage(impactPos, radius, baseDmg, 5.0f, applySlow: false);
            yield return new WaitForSeconds(0.14f);
        }
    }

    #endregion

    #region 7. NEW SPELL: Void Crescent (sprite-sheet 1.png Piercing Shadow Wave)

    private void TickVoidCrescent(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.VoidCrescent].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.0f, (2.5f - lv * 0.22f) * cdMult);
        voidWaveTimer += dt;
        if (voidWaveTimer < interval) return;

        Transform target = FindNearestDamageable(11f);
        if (target == null) return;

        voidWaveTimer = 0f;
        Vector2 baseDir = ((Vector2)(target.position - transform.position)).normalized;
        int waves = 1 + lv / 2;
        float baseDmg = 3.8f + lv * 1.8f;

        for (int i = 0; i < waves; i++)
        {
            float offset = (i - (waves - 1) * 0.5f) * 22f;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;
            StartCoroutine(VoidCrescentTravelCoroutine(transform.position, dir, baseDmg, 9.5f, 0.85f + lv * 0.08f, 1.9f + lv * 0.18f));
        }
    }

    private IEnumerator VoidCrescentTravelCoroutine(Vector3 startPos, Vector2 dir, float baseDmg, float speed, float duration, float scale)
    {
        var go = new GameObject("VoidCrescentWave");
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.SetPositionAndRotation(startPos, Quaternion.Euler(0f, 0f, angle));
        go.transform.localScale = Vector3.one * scale;

        Sprite[] frames = SpellVisualLibrary.Instance != null ? SpellVisualLibrary.Instance.voidCrescentFrames : null;
        if (frames != null && frames.Length > 0)
        {
            var anim = go.AddComponent<SpriteFrameVFX>();
            anim.Play(frames, 28f, loopAnimation: true, destroyWhenDone: false, sortingLayer: "Player", sortingOrder: 38);
        }
        else
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameFeelManager.EnsureInstance().GetSoftCircleSprite();
            sr.color = GameFeelManager.PaletteVoidViolet;
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 38;
        }

        HashSet<int> hitIds = new HashSet<int>();
        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            go.transform.position += (Vector3)(dir * (speed * dt));

            Collider2D[] hits = Physics2D.OverlapCircleAll(go.transform.position, 1.15f);
            for (int i = 0; i < hits.Length; i++)
            {
                IDamageable target = hits[i].GetComponent<IDamageable>() ?? hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive) continue;
                if (!hitIds.Add(target.DamageTransform.gameObject.GetInstanceID())) continue;

                bool isCrit = false;
                float dmg = character.RollDamage(baseDmg, out isCrit);
                target.TakeDamage(dmg, dir * 3.8f, isCrit);
            }
            yield return null;
        }

        if (go != null) Destroy(go);
    }

    #endregion

    #region 8. NEW SPELL: Ice Shatter (Wizard-Attack01_Effect.png Frost Crystals)

    private void TickIceShatter(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.IceShatter].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.25f, (3.0f - lv * 0.26f) * cdMult);
        iceTimer += dt;
        if (iceTimer < interval) return;

        List<IDamageable> targets = FindRandomDamageables(10f, 1 + lv);
        if (targets.Count == 0) return;

        iceTimer = 0f;
        StartCoroutine(CastIceShatter(targets, lv));
    }

    private IEnumerator CastIceShatter(List<IDamageable> targets, int lv)
    {
        float radius = 2.1f + lv * 0.25f;
        float baseDmg = 3.0f + lv * 1.4f;
        float slowDuration = 2.5f + lv * 0.45f;
        Sprite[] frames = SpellVisualLibrary.Instance != null ? SpellVisualLibrary.Instance.iceShatterFrames : null;
        Color frostCol = new Color(0.45f, 0.90f, 1f, 0.95f);

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 pos = targets[i].DamageTransform.position;

            if (frames != null && frames.Length > 0)
            {
                SpriteFrameVFX.SpawnOneShot(frames, pos, 2.2f + lv * 0.15f, 22f, 0f, Color.white, "Player", 40);
            }

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(pos, frostCol, 0.25f, radius * 1.85f, 0.32f);
                GameFeelManager.Instance.SpawnBurst(pos, frostCol, 12, 1.5f, 4.2f, 0.2f, 0.38f);
            }

            ApplySpellAoEDamage(pos, radius, baseDmg, 2.5f, applySlow: true, slowDuration: slowDuration);
            yield return new WaitForSeconds(0.08f);
        }
    }

    #endregion

    #region 9. NEW SPELL: Holy Smite (Priest-Attack_effect.png Boss/Elite Buster)

    private void TickHolySmite(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.HolySmite].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.2f, (3.1f - lv * 0.28f) * cdMult);
        smiteTimer += dt;
        if (smiteTimer < interval) return;

        List<IDamageable> targets = FindStrongestOrRandomDamageables(12f, 1 + lv / 2);
        if (targets.Count == 0) return;

        smiteTimer = 0f;
        StartCoroutine(CastHolySmite(targets, lv));
    }

    private IEnumerator CastHolySmite(List<IDamageable> targets, int lv)
    {
        float radius = 1.9f + lv * 0.2f;
        float baseDmg = 6.5f + lv * 3.0f;
        Sprite[] frames = SpellVisualLibrary.Instance != null ? SpellVisualLibrary.Instance.holySmiteFrames : null;
        Color goldCol = new Color(1f, 0.86f, 0.38f, 1f);

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 pos = targets[i].DamageTransform.position;

            if (frames != null && frames.Length > 0)
            {
                SpriteFrameVFX.SpawnOneShot(frames, pos + new Vector3(0f, 0.6f, 0f), 2.5f + lv * 0.15f, 16f, 0f, Color.white, "Player", 42);
            }

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(pos, goldCol, 0.25f, radius * 1.9f, 0.34f);
                GameFeelManager.Instance.SpawnBurst(pos, goldCol, 14, 2f, 5f, 0.22f, 0.4f);
                GameFeelManager.Instance.Shake(0.22f, 0.14f);
            }

            ApplySpellAoEDamage(pos, radius, baseDmg, 3.5f, applySlow: false, guaranteedCrit: true);
            yield return new WaitForSeconds(0.12f);
        }
    }

    #endregion

    #region 10. NEW SPELL: Venom Splash (Acid VFX 01 + Acid VFX 02Repeatable)

    private void TickVenomSplash(float dt, float cdMult)
    {
        int lv = upgrades[RoguelikeUpgradeId.VenomSplash].Level;
        if (lv <= 0) return;

        float interval = Mathf.Max(1.15f, (2.8f - lv * 0.24f) * cdMult);
        venomTimer += dt;
        if (venomTimer < interval) return;

        List<IDamageable> targets = FindRandomDamageables(10f, 1 + lv);
        if (targets.Count == 0) return;

        venomTimer = 0f;
        StartCoroutine(CastVenomSplash(targets, lv));
    }

    private IEnumerator CastVenomSplash(List<IDamageable> targets, int lv)
    {
        float radius = 2.0f + lv * 0.25f;
        float baseDmg = 3.4f + lv * 1.6f;
        var lib = SpellVisualLibrary.EnsureInstance();
        Sprite[] splashFrames = lib.acidSplashFrames;
        Sprite[] streamFrames = lib.acidStreamFrames;
        Sprite[] endingFrames = lib.acidEndingFrames;
        Color toxicCol = new Color(0.42f, 0.96f, 0.34f, 0.95f);

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == null || !targets[i].IsAlive) continue;
            Vector3 pos = targets[i].DamageTransform.position;

            // Acid VFX 01: bubbling toxic acid explosion on target
            if (splashFrames != null && splashFrames.Length > 0)
            {
                SpriteFrameVFX.SpawnOneShot(splashFrames, pos, 2.3f + lv * 0.16f, 20f, 0f, Color.white, "Player", 40);
            }

            // Acid VFX 02Repeatable + Acid VFX 02Ending: toxic acid jet streaming toward target & dissipating cleanly!
            Vector2 dir = ((Vector2)(pos - transform.position)).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector3 midPos = Vector3.Lerp(transform.position, pos, 0.55f);
            if (streamFrames != null && streamFrames.Length > 0)
            {
                SpriteFrameVFX.SpawnOneShot(streamFrames, midPos, 1.8f + lv * 0.12f, 24f, angle, Color.white, "Player", 39);
            }
            if (endingFrames != null && endingFrames.Length > 0)
            {
                StartCoroutine(SpawnDelayedAcidEnding(midPos, angle, 1.8f + lv * 0.12f, 0.38f, endingFrames));
            }

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(pos, toxicCol, 0.25f, radius * 1.85f, 0.32f);
                GameFeelManager.Instance.SpawnBurst(pos, toxicCol, 12, 1.6f, 4.4f, 0.2f, 0.38f);
            }

            ApplySpellAoEDamage(pos, radius, baseDmg, 2.2f, applySlow: true, slowDuration: 2.2f + lv * 0.3f);
            yield return new WaitForSeconds(0.09f);
        }
    }

    private IEnumerator SpawnDelayedAcidEnding(Vector3 pos, float angle, float scale, float delay, Sprite[] endingFrames)
    {
        yield return new WaitForSeconds(delay);
        if (endingFrames != null && endingFrames.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(endingFrames, pos, scale, 18f, angle, Color.white, "Player", 39);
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
            th.damage = 0f;
            th.autoDespawn = true;
            th.overrideDuration = duration;
            th.OnSpawnFromPool();
        }
    }

    private void ApplySpellAoEDamage(
        Vector3 center,
        float radius,
        float baseDmg,
        float knockbackForce,
        bool applySlow,
        float slowDuration = 2f,
        bool guaranteedCrit = false)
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
            if (guaranteedCrit && !isCrit)
            {
                isCrit = true;
                dmg *= character.critMultiplier;
            }

            Vector2 kb = ((Vector2)target.DamageTransform.position - (Vector2)center).normalized * knockbackForce;
            target.TakeDamage(dmg, kb, isCrit);

            if (applySlow)
            {
                if (hits[i].TryGetComponent<EnemyMelee>(out var melee)) melee.ApplySlow(0.45f, slowDuration);
                if (hits[i].TryGetComponent<EnemyRange>(out var range)) range.ApplySlow(0.45f, slowDuration);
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

    private List<IDamageable> FindStrongestOrRandomDamageables(float maxRange, int count)
    {
        List<IDamageable> list = FindRandomDamageables(maxRange, 16);
        // Prioritize active bosses first for Holy Smite!
        list.Sort((a, b) =>
        {
            bool aBoss = a is IBoss;
            bool bBoss = b is IBoss;
            if (aBoss != bBoss) return bBoss.CompareTo(aBoss);
            return 0;
        });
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
