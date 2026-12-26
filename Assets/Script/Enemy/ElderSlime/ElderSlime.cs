using System.Collections;
using UnityEngine;

/// <summary>
/// Elder Slime — Ancient Toxic Arch-Slime Boss (previously empty unused script, now fully implemented!).
/// Moveset:
/// 1. Acid Mortar Zones: launches 3-4 delayed toxic splash zones near the player with emerald telegraph rings
/// 2. Toxic Nova Ring: fires a rotating ring of venomous orbs
/// 3. Slime Mitosis (Phase 2): splits out toxic mini-slimes & speeds up jumps
/// </summary>
public class ElderSlime : BossBase
{
    [Header("Elder Slime Settings")]
    public GameObject toxicProjectilePrefab;
    public GameObject slimeMinionPrefab;
    public int minionsPerSplit = 4;

    private bool hasSplitPhaseTwo;
    private float novaOffset;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "Elder Slime";
        bossThemeColor = new Color(0.42f, 0.96f, 0.38f, 1f);
        phaseTwoTint = new Color(0.75f, 1f, 0.35f, 1f);
        contactDamage = 3;
        moveSpeed = 2.5f;
        if (maxHealth < 80f) maxHealth = 90f;
        spriteFacesLeftByDefault = false;
        base.Awake();
    }

    protected override void OnEnterPhaseTwo()
    {
        base.OnEnterPhaseTwo();
        if (!hasSplitPhaseTwo)
        {
            hasSplitPhaseTwo = true;
            SpawnToxicMinions();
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
            yield return new WaitForSeconds(isPhaseTwo ? 1.2f : 1.75f);
            if (isDead || player == null) yield break;

            int move = step % 3;
            step++;

            if (move == 0)
            {
                yield return AcidMortarVolley();
            }
            else if (move == 1)
            {
                yield return ToxicNovaBarrage();
            }
            else
            {
                yield return ToxicPulseAndMitosis();
            }
        }
    }

    private IEnumerator AcidMortarVolley()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        int zones = isPhaseTwo ? 4 : 3;
        var lib = SpellVisualLibrary.EnsureInstance();
        Sprite[] acidSplash = lib != null ? lib.acidSplashFrames : null;
        Sprite[] acidStream = lib != null ? lib.acidStreamFrames : null;
        Sprite[] acidEnding = lib != null ? lib.acidEndingFrames : null;

        for (int i = 0; i < zones; i++)
        {
            if (isDead || player == null) yield break;
            Vector3 dropPos = player.position + (Vector3)(Random.insideUnitCircle * 2.2f);
            StartCoroutine(PerformTelegraphedSlam(dropPos, 2.0f, 0.8f, 3, bossThemeColor));
            StartCoroutine(DelayedAcidTripleVfx(transform.position, dropPos, 0.68f, acidSplash, acidStream, acidEnding));
            yield return new WaitForSeconds(0.32f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private IEnumerator DelayedAcidTripleVfx(Vector3 originPos, Vector3 dropPos, float delay, Sprite[] splash, Sprite[] stream, Sprite[] ending)
    {
        // Play Acid VFX 02Repeatable jet shooting out during telegraph windup
        Vector2 dir = ((Vector2)(dropPos - originPos)).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Vector3 midPos = Vector3.Lerp(originPos, dropPos, 0.55f);
        if (stream != null && stream.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(stream, midPos, 2.1f, 22f, angle, Color.white, "Player", 38);
        }

        yield return new WaitForSeconds(delay * 0.65f);
        if (!isDead && ending != null && ending.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(ending, midPos, 2.1f, 16f, angle, Color.white, "Player", 38);
        }

        yield return new WaitForSeconds(delay * 0.35f);
        if (!isDead && splash != null && splash.Length > 0)
        {
            SpriteFrameVFX.SpawnOneShot(splash, dropPos, 2.6f, 20f, 0f, Color.white, "Player", 40);
        }
    }

    private IEnumerator ToxicNovaBarrage()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        int orbCount = isPhaseTwo ? 10 : 7;
        float stepAngle = 360f / orbCount;

        for (int i = 0; i < orbCount; i++)
        {
            float rad = (novaOffset + i * stepAngle) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            FireBossProjectile(toxicProjectilePrefab, transform.position, dir, isPhaseTwo ? 6.0f : 5.0f, 2, bossThemeColor);
        }

        novaOffset = (novaOffset + stepAngle * 0.5f) % 360f;
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, bossThemeColor, 0.3f, 3.0f, 0.3f);
        }

        yield return new WaitForSeconds(0.45f);
        isPerformingAction = false;
    }

    private IEnumerator ToxicPulseAndMitosis()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        yield return PerformTelegraphedSlam(transform.position, 3.5f, 0.7f, 4, bossThemeColor);

        if (isPhaseTwo)
        {
            SpawnToxicMinions();
        }

        yield return new WaitForSeconds(0.35f);
        isPerformingAction = false;
    }

    private void SpawnToxicMinions()
    {
        if (slimeMinionPrefab == null) return;
        for (int i = 0; i < minionsPerSplit; i++)
        {
            float angle = (360f / minionsPerSplit) * i * Mathf.Deg2Rad;
            Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 2.6f;
            PoolManager.EnsureInstance().Spawn(slimeMinionPrefab, pos, Quaternion.identity);
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnBurst(pos, bossThemeColor, 8, 1f, 3f, 0.16f, 0.3f);
            }
        }
    }
}
