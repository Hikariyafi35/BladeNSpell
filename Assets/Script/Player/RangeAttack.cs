using UnityEngine;

public class RangeAttack : MonoBehaviour
{
    public Transform player;
    public Vector3 offsetFromPlayer = Vector3.zero;
    public GameObject weaponObject;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float bulletSpeed = 13.5f;
    public AudioClip shootSFX;

    [SerializeField] private float manualFireCooldown = 0.25f;

    private bool isAiming;
    private float nextManualFireTime;
    private AudioSource audioSource;
    private Character character;
    private RoguelikeSkillManager skillManager;
    private Camera cachedMainCam;

    // Sync RMB AimRange arrow visual with current Magic Arrow tier (Lv1 Orange, Lv2 Blue, Lv3+ Void Purple)
    private Animator aimWeaponAnimator;
    private SpriteRenderer aimWeaponSr;
    private Vector3 aimWeaponBaseScale = Vector3.one;
    private int lastSyncedAimTier = -1;

    private void Start()
    {
        cachedMainCam = Camera.main;
        audioSource = GetComponent<AudioSource>();
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (player != null)
        {
            character = player.GetComponent<Character>();
            skillManager = player.GetComponent<RoguelikeSkillManager>();
        }

        SetupAimWeaponAnimator();
    }

    private void SetupAimWeaponAnimator()
    {
        if (weaponObject == null) return;
        aimWeaponBaseScale = weaponObject.transform.localScale;
        if (aimWeaponBaseScale == Vector3.zero) aimWeaponBaseScale = Vector3.one;
        aimWeaponSr = weaponObject.GetComponent<SpriteRenderer>();
        aimWeaponAnimator = weaponObject.GetComponent<Animator>();

        if (bulletPrefab != null && bulletPrefab.TryGetComponent<Animator>(out var bulletAnim) && bulletAnim.runtimeAnimatorController != null)
        {
            if (aimWeaponAnimator == null)
            {
                aimWeaponAnimator = weaponObject.AddComponent<Animator>();
            }
            if (aimWeaponAnimator.runtimeAnimatorController == null)
            {
                aimWeaponAnimator.runtimeAnimatorController = bulletAnim.runtimeAnimatorController;
            }
        }
    }

    private void SyncAimVisualToArrowLevel()
    {
        if (weaponObject == null) return;
        if (skillManager == null && player != null) skillManager = player.GetComponent<RoguelikeSkillManager>();
        int arrowLv = skillManager != null ? skillManager.MagicArrowLevel : 1;
        int tier = arrowLv >= 3 ? 3 : (arrowLv == 2 ? 2 : 1);

        if (aimWeaponSr != null)
        {
            aimWeaponSr.color = Color.white;
        }

        if (aimWeaponAnimator != null && aimWeaponAnimator.runtimeAnimatorController != null)
        {
            aimWeaponAnimator.enabled = true;
            string stateName = tier switch
            {
                1 => "lvl1",
                2 => "Idle",
                _ => "lvl3"
            };
            if (lastSyncedAimTier != tier || !aimWeaponAnimator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            {
                aimWeaponAnimator.Play(stateName, 0, 0f);
                aimWeaponAnimator.Update(0f);
                lastSyncedAimTier = tier;
            }
        }
        else if (aimWeaponSr != null)
        {
            // Fallback tint if controller missing
            aimWeaponSr.color = tier == 3
                ? GameFeelManager.PaletteVoidViolet
                : (tier == 2 ? Color.white : new Color(1f, 0.58f, 0.22f, 1f));
        }

        float scaleBoost = 1f + (tier - 1) * 0.14f;
        weaponObject.transform.localScale = new Vector3(
            aimWeaponBaseScale.x * scaleBoost,
            Mathf.Abs(aimWeaponBaseScale.y) * scaleBoost,
            aimWeaponBaseScale.z
        );
    }

    private void Update()
    {
        if (player != null)
        {
            transform.position = player.position + offsetFromPlayer;
        }

        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;

        HandleAiming();
        HandleShooting();
    }

    private bool isMobileAimActive;
    private Movement playerMovement;

    private void HandleAiming()
    {
        if (cachedMainCam == null) cachedMainCam = Camera.main;
        if (weaponObject == null || player == null || cachedMainCam == null) return;
        if (playerMovement == null) playerMovement = player.GetComponent<Movement>();

        // 1. Mobile Twin-Stick Aiming (Arrow touch button)
        if (MobileControlsHUD.IsArrowAiming)
        {
            if (!isMobileAimActive)
            {
                isMobileAimActive = true;
                weaponObject.SetActive(true);
                lastSyncedAimTier = -1;
            }
            SyncAimVisualToArrowLevel();

            Vector2 dir = MobileControlsHUD.ArrowAimDirection;
            if (dir.sqrMagnitude < 0.01f) dir = ResolveSmartAimDirection();
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            weaponObject.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            return;
        }
        else if (isMobileAimActive)
        {
            isMobileAimActive = false;
            if (!isAiming) weaponObject.SetActive(false);
        }

        // 2. Desktop Right-Click Aiming
        if (Input.GetMouseButtonDown(1))
        {
            isAiming = true;
            weaponObject.SetActive(true);
            lastSyncedAimTier = -1;
            SyncAimVisualToArrowLevel();
        }

        if (Input.GetMouseButton(1) && isAiming)
        {
            SyncAimVisualToArrowLevel();

            Vector3 mousePos = cachedMainCam.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = player.position.z;
            Vector3 direction = mousePos - player.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            weaponObject.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private Vector2 ResolveSmartAimDirection()
    {
        // Prefer nearest alive enemy or boss for crisp mobile tap-to-shoot!
        Vector3 origin = player != null ? player.position : transform.position;
        float bestDistSqr = 15f * 15f;
        Vector2 bestDir = playerMovement != null && playerMovement.lastMoveDirection.sqrMagnitude > 0.01f
            ? playerMovement.lastMoveDirection.normalized
            : Vector2.right;

        for (int i = 0; i < EnemyMelee.ActiveInstances.Count; i++)
        {
            var e = EnemyMelee.ActiveInstances[i];
            if (e == null || !e.IsAlive) continue;
            Vector2 d = (Vector2)(e.transform.position - origin);
            if (d.sqrMagnitude < bestDistSqr) { bestDistSqr = d.sqrMagnitude; bestDir = d.normalized; }
        }
        for (int i = 0; i < EnemyRange.ActiveInstances.Count; i++)
        {
            var e = EnemyRange.ActiveInstances[i];
            if (e == null || !e.IsAlive) continue;
            Vector2 d = (Vector2)(e.transform.position - origin);
            if (d.sqrMagnitude < bestDistSqr) { bestDistSqr = d.sqrMagnitude; bestDir = d.normalized; }
        }
        if (GamaManager.Instance != null && GamaManager.Instance.ActiveBossObjects != null)
        {
            var bosses = GamaManager.Instance.ActiveBossObjects;
            for (int i = 0; i < bosses.Count; i++)
            {
                if (bosses[i] == null || !bosses[i].activeInHierarchy) continue;
                Vector2 d = (Vector2)(bosses[i].transform.position - origin);
                if (d.sqrMagnitude < bestDistSqr) { bestDistSqr = d.sqrMagnitude; bestDir = d.normalized; }
            }
        }
        return bestDir;
    }

    private void HandleShooting()
    {
        // Mobile Arrow button release (tap = smart auto-aim, drag = manual aim)
        if (MobileControlsHUD.ConsumeArrowFireRequest(out Vector2 mobileDir, out bool useAutoAim))
        {
            if (Time.time >= nextManualFireTime && bulletPrefab != null)
            {
                nextManualFireTime = Time.time + manualFireCooldown;
                if (skillManager == null && player != null) skillManager = player.GetComponent<RoguelikeSkillManager>();
                int arrowLv = skillManager != null ? skillManager.MagicArrowLevel : 1;
                Vector2 dir = useAutoAim ? ResolveSmartAimDirection() : mobileDir;
                Vector3 spawnPos = firePoint != null ? firePoint.position : (player != null ? player.position : transform.position);
                FirePooledArrow(spawnPos, dir, 2.5f + arrowLv * 0.8f, 1 + arrowLv / 2, arrowLv);
            }
        }

        if (Input.GetMouseButtonUp(1) && isAiming)
        {
            isAiming = false;
            if (weaponObject != null) weaponObject.SetActive(false);

            if (Time.time < nextManualFireTime || bulletPrefab == null || firePoint == null) return;
            nextManualFireTime = Time.time + manualFireCooldown;

            if (skillManager == null && player != null) skillManager = player.GetComponent<RoguelikeSkillManager>();
            int arrowLv = skillManager != null ? skillManager.MagicArrowLevel : 1;

            Vector2 fireDirection = weaponObject != null ? (Vector2)weaponObject.transform.right : Vector2.right;
            FirePooledArrow(firePoint.position, fireDirection, 2.5f + arrowLv * 0.8f, 1 + arrowLv / 2, arrowLv);
        }
    }

    public void FirePooledArrow(Vector3 spawnPos, Vector2 direction, float baseDamage, int pierceCount, int arrowLevel = 1)
    {
        if (bulletPrefab == null) return;

        direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);

        GameObject bullet = PoolManager.EnsureInstance().Spawn(bulletPrefab, spawnPos, rot);
        if (bullet == null) return;

        if (bullet.TryGetComponent<ProjectilePlayer>(out var proj))
        {
            proj.Launch(direction, bulletSpeed, baseDamage, pierceCount, character, arrowLevel);
        }
        else if (bullet.TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.linearVelocity = direction * bulletSpeed;
        }

        if (AudioManager.Instance != null && shootSFX != null)
        {
            AudioManager.Instance.PlayClip(shootSFX, 0.94f, 1.12f, 0.7f);
        }
        else if (audioSource != null && shootSFX != null)
        {
            audioSource.PlayOneShot(shootSFX);
        }
    }
}
