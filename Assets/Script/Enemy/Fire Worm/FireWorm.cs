using System.Collections;
using UnityEngine;

public class FireWorm : BossBase
{
    [Header("Fire Worm Settings (Prefab Compatible)")]
    public float meleeAttackRadius = 2.6f;
    public float chargeAttackRadius = 7.5f;
    public float rangeAttackRadius = 11f;
    public int damageCaused = 3;
    public float chargeSpeed = 12f;
    public float chargeDelay = 0.75f;
    public GameObject projectilePrefab;
    public Transform projectileSpawnPoint;
    public float rangeAttackCooldown = 2f;
    public int meleeDamage = 4;
    public float meleeAttackCooldown = 1f;
    public new Animator animator;

    private LineRenderer lineRenderer;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "Fire Worm";
        bossThemeColor = new Color(1f, 0.42f, 0.14f, 1f);
        phaseTwoTint = new Color(1f, 0.58f, 0.35f, 1f);
        contactDamage = Mathf.Max(3, damageCaused);
        if (maxHealth < 70f) maxHealth = 80f;
        spriteFacesLeftByDefault = false;
        base.Awake();
        if (animator != null) base.animator = animator;
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 0;
            lineRenderer.startColor = new Color(1f, 0.25f, 0.1f, 0.85f);
            lineRenderer.endColor = new Color(1f, 0.6f, 0.1f, 0.2f);
        }
    }

    protected override IEnumerator BossBrainLoop()
    {
        yield return new WaitForSeconds(0.8f);

        int patternStep = 0;
        while (!isDead)
        {
            FindPlayer();
            if (player == null)
            {
                yield return null;
                continue;
            }

            float chaseTime = isPhaseTwo ? 1.15f : 1.75f;
            isPerformingAction = false;
            yield return new WaitForSeconds(chaseTime);
            if (isDead || player == null) yield break;

            float dist = Vector2.Distance(transform.position, player.position);
            int choice = patternStep % 3;
            patternStep++;

            if (dist <= meleeAttackRadius + 0.5f && choice == 0)
            {
                yield return MoltenSlam();
            }
            else if (choice == 1)
            {
                yield return FlameCharge();
            }
            else
            {
                yield return FireballSpread();
            }
        }
    }

    private IEnumerator MoltenSlam()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("MeleeAttack");

        float radius = isPhaseTwo ? 3.4f : 2.8f;
        yield return PerformTelegraphedSlam(transform.position, radius, 0.65f, Mathf.Max(3, meleeDamage), bossThemeColor);

        if (isPhaseTwo)
        {
            // Erupt a ring of 6 fireballs on slam in Phase 2
            Vector3 origin = projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                FireBossProjectile(projectilePrefab, origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), 6.2f, 2, bossThemeColor);
            }
        }

        yield return new WaitForSeconds(0.35f);
        isPerformingAction = false;
    }

    private IEnumerator FlameCharge()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("ChargeAttack");

        Vector3 startPos = transform.position;
        Vector2 dir = ((Vector2)(player.position - startPos)).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
        FaceDirection(dir.x);

        float dashDist = isPhaseTwo ? 9.5f : 7.8f;
        Vector3 endPos = startPos + (Vector3)(dir * dashDist);
        float windup = isPhaseTwo ? 0.55f : 0.72f;

        if (lineRenderer != null)
        {
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, startPos);
            lineRenderer.SetPosition(1, endPos);
        }
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(endPos, 1.5f, windup, bossThemeColor);
        }

        yield return new WaitForSeconds(windup);
        if (lineRenderer != null) lineRenderer.positionCount = 0;
        if (isDead) yield break;

        float dashSpeed = isPhaseTwo ? Mathf.Max(13f, chargeSpeed * 1.2f) : Mathf.Max(10.5f, chargeSpeed);
        float dashDuration = dashDist / dashSpeed;
        float elapsed = 0f;
        float trailTick = 0f;

        while (elapsed < dashDuration && !isDead)
        {
            elapsed += Time.deltaTime;
            trailTick += Time.deltaTime;
            if (rb != null) rb.linearVelocity = dir * dashSpeed;

            if (trailTick >= 0.08f)
            {
                trailTick = 0f;
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 5, 0.8f, 2.5f, 0.22f, 0.3f);
                }
            }

            DamagePlayerInRadius(transform.position, 1.35f, Mathf.Max(3, contactDamage));
            yield return null;
        }

        if (rb != null) rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(0.45f);
        isPerformingAction = false;
    }

    private IEnumerator FireballSpread()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("RangeAttack");

        Vector3 spawnPos = projectileSpawnPoint != null ? projectileSpawnPoint.position : transform.position;
        Vector2 baseDir = ((Vector2)(player.position - spawnPos)).normalized;
        FaceDirection(baseDir.x);

        yield return new WaitForSeconds(0.3f);
        if (isDead) yield break;

        int count = isPhaseTwo ? 5 : 3;
        float spread = 16f;
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * spread;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;
            FireBossProjectile(projectilePrefab, spawnPos, dir, isPhaseTwo ? 7.8f : 6.5f, 2, bossThemeColor);
        }

        yield return new WaitForSeconds(0.45f);
        isPerformingAction = false;
    }

    protected override void OnBossCleanup()
    {
        if (lineRenderer != null) lineRenderer.positionCount = 0;
    }
}
