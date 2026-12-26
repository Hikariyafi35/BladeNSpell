using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arcane Nova Bomb blast controller.
/// Ulti Bomb is now a world pickup item (dropped by enemies & Treasure Chests, just like Potions!)
/// instead of a cooldown hotkey. Legacy Bomb CD UI is auto-hidden cleanly.
/// </summary>
public class Bomb : MonoBehaviour
{
    public static Bomb Instance { get; private set; }

    public LayerMask enemyLayer;
    public Image cooldownImage;
    public float cooldownTime = 8f;
    public AudioClip bombSFX;

    [Header("Arcane Nova Pickup Blast Settings")]
    [SerializeField] private float blastRadius = 13f;
    [SerializeField] private float baseEnemyDamage = 40f;
    [SerializeField] private float bossDamageRatio = 0.55f;
    [SerializeField] private float knockbackForce = 9.5f;

    private AudioSource audioSource;
    private Character character;

    public float RemainingCooldown => 0f;
    public float CooldownNormalized => 1f;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        character = GetComponent<Character>() ?? FindFirstObjectByType<Character>();

        // Hide legacy F-key Bomb CD HUD since Bomb is now a world pickup item!
        if (cooldownImage != null && cooldownImage.canvas != null)
        {
            cooldownImage.canvas.gameObject.SetActive(false);
        }
        var legacyBombCanvas = GameObject.Find("Bomb CD");
        if (legacyBombCanvas != null)
        {
            legacyBombCanvas.SetActive(false);
        }
    }

    public static void TriggerGlobalBombBlast(Vector3 origin)
    {
        var inst = Instance != null ? Instance : FindFirstObjectByType<Bomb>();
        if (inst != null)
        {
            inst.ActivateUltAt(origin);
        }
    }

    public bool TryTriggerUlt()
    {
        if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen) return false;
        ActivateUlt();
        return true;
    }

    public void ActivateUlt()
    {
        Vector3 origin = character != null ? character.transform.position : transform.position;
        ActivateUltAt(origin);
    }

    public void ActivateUltAt(Vector3 origin)
    {
        if (character == null) character = FindFirstObjectByType<Character>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, blastRadius);
        var hitIds = new System.Collections.Generic.HashSet<int>();

        foreach (var col in hits)
        {
            if (col == null) continue;
            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) continue;
            if (!hitIds.Add(target.DamageTransform.gameObject.GetInstanceID())) continue;

            // Do not accidentally waste bomb blast on unopened chests — let chests only pop when player actively hits them,
            // or allow bomb to crack them? Cracking chests with bomb feels super fun too!
            bool isBoss = col.GetComponent<IBoss>() != null || col.GetComponentInParent<IBoss>() != null;
            // Scale bomb damage smoothly with current wave so it stays impactful even at Wave 30+!
            int wave = character != null ? Mathf.Max(1, character.currentWave) : 1;
            float waveScaled = baseEnemyDamage * (1f + (wave - 1) * 0.25f);
            float dmg = isBoss ? waveScaled * bossDamageRatio : waveScaled;
            bool isCrit = false;
            if (character != null) dmg = character.RollDamage(dmg, out isCrit);

            Vector2 dir = ((Vector2)target.DamageTransform.position - (Vector2)origin).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            target.TakeDamage(dmg, dir * knockbackForce, isCrit || !isBoss);
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ScreenFlash(GameFeelManager.PaletteArcaneCyan, 0.58f, 0.28f);
            GameFeelManager.Instance.Shake(0.72f, 0.38f);
            GameFeelManager.Instance.TriggerHitStop(0.06f, 0.05f);
            GameFeelManager.Instance.SpawnShockwaveRing(origin, GameFeelManager.PaletteArcaneCyan, 0.6f, blastRadius * 1.9f, 0.48f);
            GameFeelManager.Instance.SpawnShockwaveRing(origin, GameFeelManager.PaletteEmberGold, 0.4f, blastRadius * 1.4f, 0.36f);
            GameFeelManager.Instance.SpawnBurst(origin, GameFeelManager.PaletteArcaneCyan, 36, 3f, 8.5f, 0.28f, 0.62f);
            GameFeelManager.Instance.SpawnBurst(origin, new Color(1f, 0.55f, 0.16f, 1f), 20, 2f, 6.5f, 0.24f, 0.52f);
        }

        if (AudioManager.Instance != null && bombSFX != null)
        {
            AudioManager.Instance.PlayClip(bombSFX, 0.92f, 1.05f, 1f);
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("bombSFX", 0.92f, 1.05f, 1f);
        }
        else if (audioSource != null && bombSFX != null)
        {
            audioSource.PlayOneShot(bombSFX);
        }
    }
}
