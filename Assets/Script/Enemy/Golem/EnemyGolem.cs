using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyGolem : BossBase
{
    [Header("Golem Settings (Prefab Compatible)")]
    public float shootingRange = 7.5f;
    public GameObject bullet;
    public Transform bulletParent;
    public float fireRate = 2.6f;
    public int bulletCount = 8;

    public float lowHealthFireRate = 1.6f;
    public int lowHealthBulletCount = 12;
    public float lowHealthShootingRange = 5f;

    public GameObject boundaryCirclePrefab;
    public float boundaryRadius = 9.5f;
    public float radiusTriggerWall = 11f;
    public int numberOfWalls = 24;

    private bool isWallActive;
    private readonly List<GameObject> boundaryWalls = new List<GameObject>();
    private float spiralOffset;

    protected override void Awake()
    {
        if (string.IsNullOrEmpty(bossName)) bossName = "Ancient Golem";
        bossThemeColor = GameFeelManager.PaletteArcaneCyan;
        phaseTwoTint = new Color(0.45f, 0.95f, 1f, 1f);
        contactDamage = 4;
        if (maxHealth < 90f) maxHealth = 100f;
        spriteFacesLeftByDefault = false;
        base.Awake();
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

            if (!isWallActive && boundaryCirclePrefab != null &&
                Vector2.Distance(transform.position, player.position) <= Mathf.Max(radiusTriggerWall, 9f))
            {
                SpawnBoundaryCircle();
            }

            isPerformingAction = false;
            yield return new WaitForSeconds(isPhaseTwo ? 1.2f : 1.9f);
            if (isDead || player == null) yield break;

            if (step % 3 == 2)
            {
                yield return SeismicStomp();
            }
            else
            {
                yield return RadialSpiralBarrage();
            }
            step++;
        }
    }

    private IEnumerator RadialSpiralBarrage()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        int waves = isPhaseTwo ? 2 : 1;
        int count = isPhaseTwo ? Mathf.Clamp(lowHealthBulletCount, 10, 14) : Mathf.Clamp(bulletCount, 8, 10);
        Vector3 origin = bulletParent != null ? bulletParent.position : transform.position;

        for (int w = 0; w < waves; w++)
        {
            if (isDead) yield break;
            SafeSetTrigger("ArmShoot");
            yield return new WaitForSeconds(0.22f);
            if (isDead) yield break;

            float angleStep = 360f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = (spiralOffset + i * angleStep) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                FireBossProjectile(bullet, origin, dir, isPhaseTwo ? 5.8f : 4.8f, 2, bossThemeColor);
            }

            spiralOffset = (spiralOffset + angleStep * 0.5f) % 360f;
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(origin, bossThemeColor, 0.3f, 2.5f, 0.25f);
            }
            yield return new WaitForSeconds(0.55f);
        }

        isPerformingAction = false;
    }

    private IEnumerator SeismicStomp()
    {
        isPerformingAction = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        SafeSetTrigger("ChargeGlow");
        float radius = isPhaseTwo ? 4.0f : 3.2f;
        yield return PerformTelegraphedSlam(transform.position, radius, 0.85f, 4, bossThemeColor);
        if (!isDead) SafeSetTrigger("Slam");

        yield return new WaitForSeconds(0.45f);
        isPerformingAction = false;
    }

    private void SpawnBoundaryCircle()
    {
        if (isWallActive || boundaryCirclePrefab == null) return;
        isWallActive = true;

        float safeRadius = Mathf.Max(boundaryRadius, 9.5f);
        int wallCount = Mathf.Max(20, numberOfWalls);
        float angleStep = 360f / wallCount;

        for (int i = 0; i < wallCount; i++)
        {
            float rad = i * angleStep * Mathf.Deg2Rad;
            Vector3 wallPos = transform.position + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * safeRadius;
            GameObject wall = Instantiate(boundaryCirclePrefab, wallPos, Quaternion.identity);
            boundaryWalls.Add(wall);
        }
    }

    protected override void OnBossCleanup()
    {
        for (int i = 0; i < boundaryWalls.Count; i++)
        {
            if (boundaryWalls[i] != null) Destroy(boundaryWalls[i]);
        }
        boundaryWalls.Clear();
        isWallActive = false;
    }
}
