using System.Collections;
using UnityEngine;

public enum EvilCreatureVariant
{
    Blue,
    Red
}

/// <summary>
/// Evil Creature Duo Boss (Red & Blue Twins).
/// Matches the Evil Creature spritesheets:
/// - Attack1: Energy Blade Sweep (close-mid sweeping slash)
/// - Attack2: Cloak Tentacle Barrage (opens cloak & fires frost/crimson projectiles)
/// - Escape -> Spawn: Portal Ambush Teleport (fair flank offset + portal telegraph)
/// When one twin falls, the surviving twin immediately enters Twin Vengeance Enrage!
/// </summary>
public class EvilCreatureBoss : BossBase
{
    [Header("Duo Boss Settings")]
    public EvilCreatureVariant variant = EvilCreatureVariant.Blue;
    public GameObject duoPartnerPrefab;
    public GameObject projectilePrefab;

    private EvilCreatureBoss linkedPartner;
    private bool isInvulnerableDuringTeleport;

    protected override void Awake()
    {
        bool isRed = variant == EvilCreatureVariant.Red;
        if (string.IsNullOrEmpty(bossName))
        {
            bossName = isRed ? "Evil Creature Red" : "Evil Creature Blue";
        }

        bossThemeColor = isRed
            ? new Color(1f, 0.24f, 0.28f, 1f)
            : new Color(0.24f, 0.72f, 1f, 1f);
        phaseTwoTint = isRed
            ? new Color(1f, 0.52f, 0.42f, 1f)
            : new Color(0.55f, 0.94f, 1f, 1f);

        contactDamage = isRed ? 4 : 3;
        moveSpeed = isRed ? 2.9f : 3.2f;
        if (maxHealth < 70f) maxHealth = 78f;
        spriteFacesLeftByDefault = true; // Evil Creature sprites face left by default
        base.Awake();
    }

    public void LinkPartner(EvilCreatureBoss partner)
    {
        linkedPartner = partner;
    }

    public void OnTwinDefeated()
    {
        if (isDead) return;
        moveSpeed *= 1.25f;
        ForceEnterPhaseTwo($"TWIN VENGEANCE: {bossName.ToUpper()} ENRAGED!");
    }

    public override void TakeDamage(float damage, Vector2 knockback, bool isCrit = false)
    {
        if (isInvulnerableDuringTeleport) return;
        base.TakeDamage(damage, knockback, isCrit);
    }

    public override void Die()
    {
        if (linkedPartner != null && linkedPartner.IsAlive)
        {
            linkedPartner.OnTwinDefeated();
        }
        base.Die();
    }

    protected override IEnumerator BossBrainLoop()
    {
        // Play dramatic spawn-teleport entrance!
        isPerformingAction = true;
        SafeSetTrigger("Spawn");
        yield return new WaitForSeconds(0.95f);
        isPerformingAction = false;

        // Offset initial pattern between Red & Blue so they weave attacks seamlessly!
        int step = variant == EvilCreatureVariant.Red ? 1 : 0;

        while (!isDead)
        {
            FindPlayer();
            if (player == null)
            {
                yield return null;
                continue;
            }

            isPerformingAction = false;
            float chaseDuration = isPhaseTwo ? 1.05f : 1.65f;
            yield return new WaitForSeconds(chaseDuration);
            if (isDead || player == null) yield break;

            int pattern = step % 3;
            step++;

            if (pattern == 0)
            {
                yield return EnergyBladeSweep();
            }
            else if (pattern == 1)
            {
                yield return CloakTentacleVolley();
            }
            else
            {
                yield return PortalFlankAmbush();
            }
        }
    }

    private IEnumerator EnergyBladeSweep()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector2.left;
        FaceDirection(toPlayer.x);

        SafeSetTrigger("Attack1");

        Vector3 slashCenter = transform.position + (Vector3)(toPlayer * 1.9f);
        float slashRadius = isPhaseTwo ? 3.0f : 2.5f;

        // Spawn Evil Creature's themed Energy Blade Crescent VFX sweeping out in sync with Attack1!
        var lib = SpellVisualLibrary.EnsureInstance();
        if (lib != null && lib.voidCrescentFrames != null && lib.voidCrescentFrames.Length > 0)
        {
            float slashAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            Color tint = variant == EvilCreatureVariant.Red
                ? new Color(1f, 0.35f, 0.32f, 1f)
                : new Color(0.32f, 0.85f, 1f, 1f);
            SpriteFrameVFX.SpawnOneShot(lib.voidCrescentFrames, slashCenter, 2.2f, 24f, slashAngle, tint, "Player", 38);
        }

        yield return PerformTelegraphedSlam(slashCenter, slashRadius, 0.55f, variant == EvilCreatureVariant.Red ? 4 : 3, bossThemeColor);

        // Dash slightly forward with the slash
        if (!isDead && rb != null)
        {
            rb.linearVelocity = toPlayer * 6.5f;
            yield return new WaitForSeconds(0.18f);
            rb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSeconds(0.32f);
        isPerformingAction = false;
    }

    private IEnumerator CloakTentacleVolley()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Vector2 baseDir = ((Vector2)(player.position - transform.position)).normalized;
        if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector2.left;
        FaceDirection(baseDir.x);

        SafeSetTrigger("Attack2");
        yield return new WaitForSeconds(0.42f);
        if (isDead || player == null) yield break;

        int count = isPhaseTwo ? 6 : 4;
        float spread = variant == EvilCreatureVariant.Red ? 16f : 19f;
        float speed = isPhaseTwo ? 7.6f : 6.2f;

        Sprite[] customFrames = null;
        if (SpellVisualLibrary.Instance != null)
        {
            customFrames = variant == EvilCreatureVariant.Red
                ? SpellVisualLibrary.Instance.fireballFrames
                : SpellVisualLibrary.Instance.iceShatterFrames;
        }

        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * spread;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * baseDir;

            if (customFrames != null && customFrames.Length > 0)
            {
                StartCoroutine(AnimatedBossProjectile(transform.position, dir, speed, 2, customFrames));
            }
            else
            {
                FireBossProjectile(projectilePrefab, transform.position, dir, speed, 2, bossThemeColor);
            }
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(transform.position, bossThemeColor, 0.3f, 2.8f, 0.3f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private IEnumerator PortalFlankAmbush()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        isInvulnerableDuringTeleport = true;

        SafeSetTrigger("Escape");
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnBurst(transform.position, bossThemeColor, 14, 1.2f, 3.8f, 0.22f, 0.45f);
        }

        yield return new WaitForSeconds(0.55f);
        if (isDead || player == null)
        {
            isInvulnerableDuringTeleport = false;
            yield break;
        }

        // Fair flanking portal position (Blue prefers left flank, Red prefers right flank!)
        float sideSign = variant == EvilCreatureVariant.Blue ? -1f : 1f;
        Vector3 dest = player.position + new Vector3(sideSign * 3.6f, Random.Range(-1.4f, 1.4f), 0f);

        if (mainCollider != null) mainCollider.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnTelegraphCircle(dest, 1.8f, 0.65f, bossThemeColor);
        }

        yield return new WaitForSeconds(0.65f);
        if (isDead)
        {
            isInvulnerableDuringTeleport = false;
            yield break;
        }

        transform.position = dest;
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        if (mainCollider != null) mainCollider.enabled = true;
        isInvulnerableDuringTeleport = false;

        SafeSetTrigger("Spawn");
        DamagePlayerInRadius(dest, 1.8f, 3);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnShockwaveRing(dest, bossThemeColor, 0.3f, 3.8f, 0.32f);
            GameFeelManager.Instance.Shake(0.28f, 0.18f);
        }

        yield return new WaitForSeconds(0.55f);
        isPerformingAction = false;
    }

    private IEnumerator AnimatedBossProjectile(Vector3 startPos, Vector2 dir, float speed, int damage, Sprite[] frames)
    {
        var go = new GameObject("EvilCreatureShot");
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.SetPositionAndRotation(startPos, Quaternion.Euler(0f, 0f, angle));
        go.transform.localScale = Vector3.one * 1.45f;

        var anim = go.AddComponent<SpriteFrameVFX>();
        anim.Play(frames, 16f, loopAnimation: true, destroyWhenDone: false, sortingLayer: "Player", sortingOrder: 24);

        float elapsed = 0f;
        while (elapsed < 3.2f && go != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            go.transform.position += (Vector3)(dir * (speed * dt));

            if (player != null && Vector2.Distance(go.transform.position, player.position) <= 0.72f)
            {
                if (player.TryGetComponent<Healthbar>(out var hb)) hb.TakeDamage(damage);
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.SpawnBurst(go.transform.position, bossThemeColor, 8, 1.5f, 3.8f, 0.18f, 0.28f);
                }
                Destroy(go);
                yield break;
            }
            yield return null;
        }

        if (go != null) Destroy(go);
    }
}
