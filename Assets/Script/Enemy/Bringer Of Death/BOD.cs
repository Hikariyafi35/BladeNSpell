using System.Collections;
using UnityEngine;

/// <summary>
/// Bringer Of Death — Grim Reaper Boss (overhauled to match the 65-frame spritesheet!).
/// Moveset:
/// 1. Void Hand Pillars (Cast anim + rows 7-8 giant shadow hand descending from purple sky portal!)
/// 2. Shadow Step + Scythe Cleave (Attack anim + Void Crescent slash wave!)
/// 3. Astral Void Ring (Phase 2 cosmic meteors / soul orbs!)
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
        if (maxHealth < 90f) maxHealth = 105f;
        spriteFacesLeftByDefault = true;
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
            yield return new WaitForSeconds(isPhaseTwo ? 1.1f : 1.7f);
            if (isDead || player == null) yield break;

            int move = step % 3;
            step++;

            if (move == 0)
            {
                yield return VoidHandPillarsBarrage();
            }
            else if (move == 1)
            {
                yield return ShadowStepScytheCleave();
            }
            else
            {
                yield return SoulOrbAndMeteorRing();
            }
        }
    }

    private IEnumerator VoidHandPillarsBarrage()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        SafeSetTrigger("Cast");
        yield return new WaitForSeconds(0.32f);
        if (isDead) yield break;

        int pillarCount = isPhaseTwo ? 5 : 3;
        Sprite[] voidHandFrames = SpellVisualLibrary.Instance != null
            ? SpellVisualLibrary.Instance.bodVoidHandFrames
            : null;

        for (int i = 0; i < pillarCount; i++)
        {
            if (isDead || player == null) yield break;

            Vector3 targetPos = player.position + (Vector3)(Random.insideUnitCircle * 1.15f);
            StartCoroutine(VoidHandStrike(targetPos, voidHandFrames));
            yield return new WaitForSeconds(isPhaseTwo ? 0.34f : 0.48f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private IEnumerator VoidHandStrike(Vector3 pos, Sprite[] handFrames)
    {
        const float windup = 0.72f;
        const float radius = 2.0f;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(pos, radius, windup, bossThemeColor);
        }

        // Spawn the authentic purple sky portal + descending shadow hand animation from BOD spritesheet!
        if (handFrames != null && handFrames.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(handFrames, pos + new Vector3(0f, 1.3f, 0f), 2.1f, 18f, 0f, Color.white, "Player", 40);
        }

        yield return new WaitForSeconds(windup);
        if (isDead) yield break;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(pos, bossThemeColor, 0.3f, radius * 2.1f, 0.32f);
            GameFeelManager.Instance.SpawnBurst(pos, bossThemeColor, 16, 2f, 5f, 0.22f, 0.42f);
            GameFeelManager.Instance.Shake(0.32f, 0.18f);
        }

        DamagePlayerInRadius(pos, radius, 4);
    }

    private IEnumerator ShadowStepScytheCleave()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Vector2 side = Random.value < 0.5f ? Vector2.left : Vector2.right;
        Vector3 destination = player.position + (Vector3)(side * 3.0f + new Vector2(0f, Random.Range(-0.8f, 0.8f)));

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 14, 1.5f, 4f, 0.24f, 0.4f);
            GameFeelManager.Instance.SpawnTelegraphCircle(destination, 1.5f, 0.55f, bossThemeColor);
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

        SafeSetTrigger("Attack");

        Vector3 cleavePos = transform.position + (Vector3)(toPlayer * 1.7f);
        if (SpellVisualLibrary.Instance != null && SpellVisualLibrary.Instance.voidCrescentFrames != null && SpellVisualLibrary.Instance.voidCrescentFrames.Length > 0)
        {
            float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            SpriteFrameVFX.SpawnOneShot(SpellVisualLibrary.Instance.voidCrescentFrames, cleavePos, 2.5f, 34f, angle, Color.white, "Player", 40);
        }

        yield return PerformTelegraphedSlam(cleavePos, Mathf.Clamp(meleeRadius, 2.7f, 3.4f), 0.52f, 4, bossThemeColor);

        yield return new WaitForSeconds(0.35f);
        isPerformingAction = false;
    }

    private IEnumerator SoulOrbAndMeteorRing()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        SafeSetTrigger("Cast");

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
            FireBossProjectile(null, origin, dir, isPhaseTwo ? 6.5f : 5.3f, 2, bossThemeColor);
        }

        yield return new WaitForSeconds(0.5f);
        isPerformingAction = false;
    }
}
