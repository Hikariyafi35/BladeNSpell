using UnityEngine;
using UnityEngine.UI;

public class Bomb : MonoBehaviour
{
    public LayerMask enemyLayer;
    public Image cooldownImage;
    public float cooldownTime = 8f;
    public AudioClip bombSFX;

    [Header("Arcane Nova Settings")]
    [SerializeField] private float blastRadius = 11f;
    [SerializeField] private float baseEnemyDamage = 25f;
    [SerializeField] private float bossDamageRatio = 0.45f;
    [SerializeField] private float knockbackForce = 8f;

    private float currentCooldownTime;
    private AudioSource audioSource;
    private Character character;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        character = GetComponent<Character>() ?? FindFirstObjectByType<Character>();
    }

    private void Update()
    {
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;

        float effectiveCooldown = cooldownTime * (character != null ? character.cooldownMultiplier : 1f);

        if (currentCooldownTime > 0f)
        {
            currentCooldownTime -= Time.deltaTime;
            if (cooldownImage != null)
            {
                cooldownImage.fillAmount = Mathf.Clamp01(1f - (currentCooldownTime / Mathf.Max(0.5f, effectiveCooldown)));
            }
        }
        else
        {
            if (cooldownImage != null) cooldownImage.fillAmount = 1f;

            if (Input.GetKeyDown(KeyCode.F))
            {
                ActivateUlt();
                currentCooldownTime = effectiveCooldown;
            }
        }
    }

    public void ActivateUlt()
    {
        Vector3 origin = character != null ? character.transform.position : transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, blastRadius);

        foreach (var col in hits)
        {
            if (col == null) continue;
            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) continue;

            bool isBoss = col.GetComponent<IBoss>() != null || col.GetComponentInParent<IBoss>() != null;
            float dmg = isBoss ? baseEnemyDamage * bossDamageRatio : baseEnemyDamage;
            bool isCrit = false;
            if (character != null) dmg = character.RollDamage(dmg, out isCrit);

            Vector2 dir = ((Vector2)target.DamageTransform.position - (Vector2)origin).normalized;
            target.TakeDamage(dmg, dir * knockbackForce, isCrit || !isBoss);
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ScreenFlash(GameFeelManager.PaletteArcaneCyan, 0.55f, 0.25f);
            GameFeelManager.Instance.Shake(0.65f, 0.35f);
            GameFeelManager.Instance.TriggerHitStop(0.06f, 0.05f);
            GameFeelManager.Instance.SpawnShockwaveRing(origin, GameFeelManager.PaletteArcaneCyan, 0.6f, blastRadius * 1.9f, 0.45f);
            GameFeelManager.Instance.SpawnShockwaveRing(origin, GameFeelManager.PaletteEmberGold, 0.4f, blastRadius * 1.4f, 0.35f);
            GameFeelManager.Instance.SpawnBurst(origin, GameFeelManager.PaletteArcaneCyan, 32, 3f, 8f, 0.28f, 0.6f);
        }

        if (AudioManager.Instance != null && bombSFX != null)
        {
            AudioManager.Instance.PlayClip(bombSFX, 0.92f, 1.05f, 1f);
        }
        else if (audioSource != null && bombSFX != null)
        {
            audioSource.PlayOneShot(bombSFX);
        }
    }
}
