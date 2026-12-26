using System.Collections;
using UnityEngine;

public class GoblinKing : BossBase
{
    [Header("Goblin King Settings (Prefab Compatible)")]
    public int damageCaused = 3;
    public float healAmount = 10f;
    public GameObject projectilePrefab;
    public Transform shootPoint;
    public float shootDelay = 0.25f;
    public float attackRadius = 7f;
    public float meleeRadius = 2.6f;
    public float meleeDelay = 1f;
    public float teleportDelay = 4f;
    public Collider2D meleeHitbox;
    public new Animator animator;

    private float nextHealAllowedTime;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "Goblin King";
        bossThemeColor = GameFeelManager.PaletteEmberGold;
        phaseTwoTint = new Color(1f, 0.72f, 0.35f, 1f);
        contactDamage = Mathf.Max(3, damageCaused);
        if (maxHealth < 75f) maxHealth = 85f;
        spriteFacesLeftByDefault = false;
        base.Awake();
        if (animator != null) base.animator = animator;
    }

    protected override IEnumerator BossBrainLoop()
    {
        yield return new WaitForSeconds(0.75f);
        nextHealAllowedTime = Time.time + 10f;

        int step = 0;
        while (!isDead)
        {
            FindPlayer();
            if (player == null)
            {
                yield return null;
                continue;
            }

            isPerformingAction = false;
            yield return new WaitForSeconds(isPhaseTwo ? 1.15f : 1.7f);
            if (isDead || player == null) yield break;

            // Occasional interruptible-window Battle Heal below 70% HP
            if (Time.time >= nextHealAllowedTime && health < maxHealth * 0.7f)
            {
                nextHealAllowedTime = Time.time + 15f;
                yield return BattleHealChannel();
                continue;
            }

            float dist = Vector2.Distance(transform.position, player.position);
            int pattern = step % 3;
            step++;

            if (dist > attackRadius || pattern == 2)
            {
                yield return BlinkFlankStrike();
            }
            else if (dist <= meleeRadius + 0.6f || pattern == 0)
            {
                yield return RoyalCleave();
            }
            else
            {
                yield return FanVolley();
            }
        }
    }

    private IEnumerator RoyalCleave()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        FaceDirection(toPlayer.x);

        SafeSetTrigger("MeleeAttack");
        Vector3 strikeCenter = transform.position + (Vector3)(toPlayer * 1.1f);
        yield return PerformTelegraphedSlam(strikeCenter, Mathf.Max(2.2f, meleeRadius), 0.55f, 3, bossThemeColor);

        yield return new WaitForSeconds(0.3f);
        isPerformingAction = false;
    }

    private IEnumerator FanVolley()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("RangeAttack");

        Vector3 origin = shootPoint != null ? shootPoint.position : transform.position;
        Vector2 baseDir = ((Vector2)(player.position - origin)).normalized;
        FaceDirection(baseDir.x);

        yield return new WaitForSeconds(0.32f);
        if (isDead) yield break;

        int bolts = isPhaseTwo ? 5 : 3;
        float spread = 15f;
        float speed = isPhaseTwo ? 7.8f : 6.5f;
        var lib = SpellVisualLibrary.EnsureInstance();
        bool hasCoinBags = lib != null && lib.goblinCoinBagFlyFrames != null && lib.goblinCoinBagFlyFrames.Length > 0;

        for (int i = 0; i < bolts; i++)
        {
            float offset = (i - (bolts - 1) * 0.5f) * spread;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;
            if (hasCoinBags)
            {
                StartCoroutine(CoinBagProjectileCoroutine(origin, dir, speed, 2, lib.goblinCoinBagFlyFrames, lib.goblinCoinBagBurstFrames));
            }
            else
            {
                FireBossProjectile(projectilePrefab, origin, dir, speed, 2, bossThemeColor);
            }
        }

        yield return new WaitForSeconds(0.4f);
        isPerformingAction = false;
    }

    private IEnumerator CoinBagProjectileCoroutine(Vector3 startPos, Vector2 dir, float speed, int damage, Sprite[] flyFrames, Sprite[] burstFrames)
    {
        var go = new GameObject("GoblinCoinBagShot");
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.SetPositionAndRotation(startPos, Quaternion.Euler(0f, 0f, angle));
        go.transform.localScale = Vector3.one * 2.1f;

        var anim = go.AddComponent<SpriteFrameVFX>();
        anim.Play(flyFrames, 12f, loopAnimation: true, destroyWhenDone: false, sortingLayer: "Player", sortingOrder: 24);

        int scaledDmg = Mathf.Max(1, Mathf.RoundToInt(damage * waveDamageMultiplier));
        float scaledSpeed = speed * waveSpeedMultiplier;
        float elapsed = 0f;
        Vector3 finalPos = startPos;

        while (elapsed < 2.6f && go != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            go.transform.position += (Vector3)(dir * (scaledSpeed * dt));
            finalPos = go.transform.position;

            if (player != null && Vector2.Distance(finalPos, player.position) <= 0.72f)
            {
                if (player.TryGetComponent<Healthbar>(out var hb))
                {
                    hb.TakeDamage(scaledDmg);
                }
                break;
            }
            yield return null;
        }

        if (go != null) Destroy(go);

        // Play the Coin Bag golden coin burst explosion animation on hit/impact!
        if (burstFrames != null && burstFrames.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(burstFrames, finalPos, 2.3f, 12f, 0f, Color.white, "Player", 28);
        }
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(finalPos, GameFeelManager.PaletteEmberGold, 8, 1.5f, 3.8f, 0.16f, 0.28f);
        }
    }

    private IEnumerator BlinkFlankStrike()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("Jump");

        // Pick a FAIR flanking position offset from the player (never directly on top of them!)
        Vector2 flankOffset = Random.insideUnitCircle.normalized * 2.8f;
        if (flankOffset.sqrMagnitude < 0.1f) flankOffset = new Vector2(2.8f, 0f);
        Vector3 landingPos = player.position + (Vector3)flankOffset;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(landingPos, 2.0f, 0.7f, bossThemeColor);
            GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 10, 1f, 3f, 0.2f, 0.35f);
        }

        yield return new WaitForSeconds(0.7f);
        if (isDead) yield break;

        transform.position = landingPos;
        SafeSetTrigger("Fall");
        DamagePlayerInRadius(landingPos, 2.0f, 3);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(landingPos, bossThemeColor, 0.3f, 4.2f, 0.3f);
            GameFeelManager.Instance.Shake(0.3f, 0.18f);
        }

        yield return new WaitForSeconds(0.45f);
        SafeSetTrigger("Idle");
        isPerformingAction = false;
    }

    private IEnumerator BattleHealChannel()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("Heal");

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteEmerald, 0.3f, 3.2f, 0.5f);
            GameFeelManager.Instance.SpawnBurst(transform.position, GameFeelManager.PaletteEmerald, 16, 1.5f, 3.8f, 0.2f, 0.55f);
            if (SpellVisualLibrary.Instance != null)
            {
                SpellVisualLibrary.Instance.PlayHealEffectOn(transform, 2.4f);
            }
        }

        yield return new WaitForSeconds(1.2f);
        if (!isDead)
        {
            float heal = Mathf.Max(healAmount, maxHealth * 0.10f);
            health = Mathf.Min(maxHealth, health + heal);
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnHealNumber(transform.position, Mathf.RoundToInt(heal));
            }
        }

        isPerformingAction = false;
    }
}
