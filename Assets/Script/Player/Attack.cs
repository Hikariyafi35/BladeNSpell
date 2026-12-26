using UnityEngine;
using UnityEngine.EventSystems;

public class Attack : MonoBehaviour
{
    public GameObject melee;
    [SerializeField] private float attackDuration = 0.22f;
    [SerializeField] private float attackCooldown = 0.34f;
    [SerializeField] private bool allowAutoSlashWhenUpgraded = true;

    private bool isAttacking;
    private float attackTimer;
    private float cooldownTimer;
    private float autoSlashTimer;
    private Vector3 baseMeleeScale;
    private WeaponMelee weaponMelee;
    private Character character;
    private Movement movement;

    public int BladeSkillLevel { get; set; } = 1;

    private void Start()
    {
        character = GetComponent<Character>();
        movement = GetComponent<Movement>();
        if (melee != null)
        {
            baseMeleeScale = melee.transform.localScale;
            weaponMelee = melee.GetComponentInChildren<WeaponMelee>(true);
            melee.SetActive(false);
        }
    }

    private void Update()
    {
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return;
        if (movement != null && (movement.isDead || movement.isGameOver)) return;

        CheckMeleeTimer();

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        // Manual Blade Slash (LMB when not clicking UI, Spacebar, or Mobile SLASH button)
        bool mouseSlash = Input.GetMouseButton(0)
            && !MobileControlsHUD.IsAnyTouchControlActive
            && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
        if ((mouseSlash || Input.GetKey(KeyCode.Space) || MobileControlsHUD.IsSlashHeld) && !isAttacking && cooldownTimer <= 0f)
        {
            TriggerSlash();
            return;
        }

        // Hybrid Roguelike bonus: once Blade Slash is upgraded to Lv 2+, also auto-slashes periodically
        if (allowAutoSlashWhenUpgraded && BladeSkillLevel >= 2 && !isAttacking)
        {
            float cdMult = character != null ? character.cooldownMultiplier : 1f;
            float autoInterval = Mathf.Max(0.45f, (1.55f - BladeSkillLevel * 0.2f) * cdMult);
            autoSlashTimer += Time.deltaTime;
            if (autoSlashTimer >= autoInterval)
            {
                autoSlashTimer = 0f;
                TriggerSlash();
            }
        }
    }

    public void TriggerSlash()
    {
        if (melee == null) return;

        float cdMult = character != null ? character.cooldownMultiplier : 1f;
        float sizeBonus = 1f + (BladeSkillLevel - 1) * 0.18f;
        melee.transform.localScale = baseMeleeScale * sizeBonus;

        if (weaponMelee != null)
        {
            weaponMelee.BeginSwing(BladeSkillLevel);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("sword swing", 0.92f, 1.12f, 0.9f);
        }

        melee.SetActive(true);
        isAttacking = true;
        attackTimer = 0f;
        cooldownTimer = Mathf.Max(0.16f, attackCooldown * cdMult);
        autoSlashTimer = 0f;
    }

    private void CheckMeleeTimer()
    {
        if (!isAttacking) return;

        attackTimer += Time.deltaTime;
        if (attackTimer >= attackDuration)
        {
            attackTimer = 0f;
            isAttacking = false;
            if (melee != null) melee.SetActive(false);
        }
    }
}
