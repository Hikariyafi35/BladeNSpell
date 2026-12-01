using System.Collections;
using UnityEngine;

/// <summary>
/// Bringer Of Death — Grim Reaper Boss (previously unused in boss rotation & broken).
/// Moveset:
/// 1. Void Spell Pillars: sequential delayed dark strike circles around the player
/// 2. Shadow Step + Scythe Cleave: teleports at a fair flanking offset with portal telegraph, then cleaves
/// 3. Soul Orb Ring (Phase 2): expands ghostly void orbs outward while pressuring the player
/// </summary>
public class BOD : BossBase
{
    [Header("Bringer Of Death Settings (Prefab Compatible)")]
    public GameObject projectilePrefab;
    public Transform shootPoint;
    public float rangeAttackDelay = 2.5f;
    public float rangeAttackRadius = 8.5f;
    public float meleeRadius = 3.2f;
    public float meleeDelay = 1.2f;
    public float teleportDelay = 4f;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "Bringer Of Death";
        bossThemeColor = GameFeelManager.PaletteVoidViolet;
        phaseTwoTint = new Color(0.85f, 0.52f, 1f, 1f);
        contactDamage = 4;
        if (maxHealth < 85f) maxHealth = 95f;
        base.Awake();
    }

    protected override IEnumerator BossBrainLoop()
    {
        yield return new WaitForSeconds(0.85f);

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
            yield return new WaitForSeconds(isPhaseTwo ? 1.15f : 1.75f);
            if (isDead || player == null) yield break;

            int move = step % 3;
            step++;

            if (move == 0)
            {
                yield return VoidPillarsBarrage();
            }
            else if (move == 1)
            {
                yield return ShadowStepScytheCleave();
            }
            else
            {
                yield return SoulOrbRing();
            }
        }
    }

    private IEnumerator VoidPillarsBarrage()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        int pillarCount = isPhaseTwo ? 5 : 3;
        for (int i = 0; i < pillarCount; i++)
        {
            if (isDead || player == null) yield break;

            Vector3 targetPos = player.position + (Vector3)(Random.insideUnitCircle * 1.1f);
            StartCoroutine(PerformTelegraphedSlam(targetPos, 1.9f, 0.72f, 3, bossThemeColor));
            yield return new WaitForSeconds(isPhaseTwo ? 0.34f : 0.48f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private IEnumerator ShadowStepScytheCleave()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        // Fair shadow-step flank (3 units beside player, never on top of player!)
        Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
        Vector3 destination = player.position + (Vector3)(side * 3.0f + new Vector2(0f, Random.Range(-0.8f, 0.8f)));

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 14, 1.5f, 4f, 0.24f, 0.4f);
            GameFeelManager.Instance.SpawnTelegraphCircle(destination, 1.4f, 0.55f, bossThemeColor);
        }

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 0.25f;
            spriteRenderer.color = c;
        }

        yield return new WaitForSeconds(0.55f);
        if (isDead) yield break;

        transform.position = destination;
        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        FaceDirection(toPlayer.x);

        Vector3 cleavePos = transform.position + (Vector3)(toPlayer * 1.6f);
        yield return PerformTelegraphedSlam(cleavePos, Mathf.Clamp(meleeRadius, 2.6f, 3.4f), 0.55f, 4, bossThemeColor);

        yield return new WaitForSeconds(0.35f);
        isPerformingAction = false;
    }

    private IEnumerator SoulOrbRing()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        int orbCount = isPhaseTwo ? 10 : 6;
        Vector3 origin = shootPoint != null ? shootPoint.position : transform.position;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(origin, bossThemeColor, 0.3f, 3.2f, 0.3f);
        }

        for (int i = 0; i < orbCount; i++)
        {
            float angle = (360f / orbCount) * i * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            FireBossProjectile(null, origin, dir, isPhaseTwo ? 6.4f : 5.2f, 2, bossThemeColor);
        }

        yield return new WaitForSeconds(0.5f);
        isPerformingAction = false;
    }
}
