using System.Collections;
using UnityEngine;

public class KingSlime : BossBase
{
    [Header("King Slime Settings (Prefab Compatible)")]
    public float meleeAttackRadius = 2.6f;
    public float chargeAttackRadius = 6f;
    public float rangeAttackRadius = 9f;
    public int damageCaused = 3;
    public float chargeSpeed = 10f;
    public float chargeDelay = 0.8f;
    public GameObject projectilePrefab;
    public Transform projectileSpawnPoint;
    public float rangeAttackCooldown = 2f;
    public int meleeDamage = 3;
    public float meleeAttackCooldown = 1f;
    public new Animator animator;

    [Header("Royal Guard Minions")]
    public GameObject slimeMinionPrefab;
    public int slimeCountToSpawn = 4;
    public float spawnRadius = 3.2f;

    private bool spawnedFirstWave;
    private bool spawnedSecondWave;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "King Slime";
        bossThemeColor = GameFeelManager.PaletteEmerald;
        phaseTwoTint = new Color(0.55f, 1f, 0.55f, 1f);
        contactDamage = Mathf.Max(3, damageCaused);
        if (maxHealth < 70f) maxHealth = 78f;
        spriteFacesLeftByDefault = false;
        base.Awake();
        if (animator != null) base.animator = animator;
    }

    public override void TakeDamage(float damage, Vector2 knockback, bool isCrit = false)
    {
        base.TakeDamage(damage, knockback, isCrit);
        if (isDead) return;

        if (!spawnedFirstWave && health <= maxHealth * 0.6f)
        {
            spawnedFirstWave = true;
            SpawnSlimeMinions(slimeCountToSpawn);
        }
        else if (!spawnedSecondWave && health <= maxHealth * 0.25f)
        {
            spawnedSecondWave = true;
            SpawnSlimeMinions(slimeCountToSpawn + 2);
        }
    }

    protected override IEnumerator BossBrainLoop()
    {
        yield return new WaitForSeconds(0.8f);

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
            yield return new WaitForSeconds(isPhaseTwo ? 1.25f : 1.85f);
            if (isDead || player == null) yield break;

            if (step % 2 == 0)
            {
                yield return RoyalLeapSlam();
            }
            else
            {
                yield return SlimeSpreadVolley();
            }
            step++;
        }
    }

    private IEnumerator RoyalLeapSlam()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("ChargeAttack");

        Vector3 startPos = transform.position;
        Vector3 targetPos = player.position;
        float windup = isPhaseTwo ? 0.6f : 0.78f;
        float slamRadius = isPhaseTwo ? 3.2f : 2.6f;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(targetPos, slamRadius, windup, bossThemeColor);
        }

        // Squash anticipation
        Vector3 origScale = transform.localScale;
        yield return Ease.Tween(windup * 0.55f, t =>
        {
            transform.localScale = new Vector3(origScale.x * (1f + 0.22f * t), origScale.y * (1f - 0.22f * t), origScale.z);
        }, Ease.OutCubic, unscaled: false);

        if (isDead) yield break;

        // Smooth parabolic leap to target
        float leapDuration = 0.42f;
        float elapsed = 0f;
        while (elapsed < leapDuration && !isDead)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / leapDuration);
            float arc = Mathf.Sin(t * Mathf.PI) * 2.0f;
            transform.position = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * arc;
            transform.localScale = origScale;
            yield return null;
        }

        if (isDead) yield break;
        transform.position = targetPos;
        transform.localScale = origScale;

        DamagePlayerInRadius(targetPos, slamRadius, Mathf.Max(3, meleeDamage));

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(targetPos, bossThemeColor, 0.3f, slamRadius * 2f, 0.35f);
            GameFeelManager.Instance.SpawnBurst(targetPos, bossThemeColor, 20, 2f, 5f, 0.24f, 0.45f);
            GameFeelManager.Instance.Shake(0.38f, 0.22f);
        }

        // Splash droplets on landing
        int splashCount = isPhaseTwo ? 8 : 5;
        for (int i = 0; i < splashCount; i++)
        {
            float angle = (360f / splashCount) * i * Mathf.Deg2Rad;
            FireBossProjectile(projectilePrefab, targetPos, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 5.4f, 2, bossThemeColor);
        }

        yield return new WaitForSeconds(0.4f);
        isPerformingAction = false;
    }

    private IEnumerator SlimeSpreadVolley()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("RangeAttack");

        Vector3 origin = projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
        Vector2 baseDir = ((Vector2)(player.position - origin)).normalized;
        FaceDirection(baseDir.x);

        yield return new WaitForSeconds(0.28f);
        if (isDead) yield break;

        int count = isPhaseTwo ? 5 : 3;
        float spread = 16f;
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * spread;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;
            FireBossProjectile(projectilePrefab, origin, dir, isPhaseTwo ? 7.2f : 6.0f, 2, bossThemeColor);
        }

        yield return new WaitForSeconds(0.35f);
        isPerformingAction = false;
    }

    private void SpawnSlimeMinions(int count)
    {
        if (slimeMinionPrefab == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle.normalized * Mathf.Max(2.2f, spawnRadius);
            Vector3 spawnPos = transform.position + (Vector3)offset;
            PoolManager.EnsureInstance().Spawn(slimeMinionPrefab, spawnPos, Quaternion.identity);
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnBurst(spawnPos, bossThemeColor, 8, 1f, 3f, 0.16f, 0.3f);
            }
        }
    }
}
