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

    private void Start()
    {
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

    private void HandleAiming()
    {
        if (weaponObject == null || player == null || Camera.main == null) return;

        if (Input.GetMouseButtonDown(1))
        {
            isAiming = true;
            weaponObject.SetActive(true);
        }

        if (Input.GetMouseButton(1) && isAiming)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = player.position.z;
            Vector3 direction = mousePos - player.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            weaponObject.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            Vector3 scale = weaponObject.transform.localScale;
            weaponObject.transform.localScale = new Vector3(scale.x, Mathf.Abs(scale.y), scale.z);
        }
    }

    private void HandleShooting()
    {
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
