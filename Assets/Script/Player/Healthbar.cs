using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Healthbar : MonoBehaviour
{
    public Character character;
    public Image healthBar;
    public Image shieldBar;
    public Canvas gameOverCanvas;
    public float damageInterval = 0.4f;

    [Header("Crowd Contact & Damage Feel")]
    [SerializeField] private float perEnemyContactCooldown = 0.38f;
    [SerializeField] private float projectileDamageCooldown = 0.10f;

    private readonly Dictionary<int, float> enemyLastContactHit = new Dictionary<int, float>();
    private float lastNonContactDamageTime = -10f;
    private float lastFeedbackTime = -10f;
    private float targetHealthFill = 1f;
    private float targetShieldFill = 0f;
    private HitFlash2D hitFlash;
    private SpriteRenderer spriteRenderer;
    private bool isDead;
    private Coroutine blinkRoutine;

    private void Awake()
    {
        hitFlash = GetComponent<HitFlash2D>();
        if (hitFlash == null) hitFlash = gameObject.AddComponent<HitFlash2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (character == null) character = GetComponent<Character>();
        if (character != null)
        {
            character.currentHealth = character.maxHealth;
        }

        targetHealthFill = 1f;
        targetShieldFill = 0f;
        if (healthBar != null) healthBar.fillAmount = 1f;
        if (shieldBar != null) shieldBar.fillAmount = 0f;

        if (gameOverCanvas != null)
        {
            gameOverCanvas.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (healthBar != null)
        {
            healthBar.fillAmount = Mathf.Lerp(healthBar.fillAmount, targetHealthFill, Time.unscaledDeltaTime * 14f);
        }
        if (shieldBar != null)
        {
            shieldBar.fillAmount = Mathf.Lerp(shieldBar.fillAmount, targetShieldFill, Time.unscaledDeltaTime * 14f);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryTakeContactDamage(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryTakeContactDamage(collision.gameObject);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision != null && collision.gameObject != null)
        {
            enemyLastContactHit.Remove(collision.gameObject.GetInstanceID());
        }
    }

    private void TryTakeContactDamage(GameObject other)
    {
        if (isDead || other == null || !other.CompareTag("Enemy")) return;

        // Track cooldown PER ENEMY so getting swarmed by many enemies drains HP drastically!
        int enemyId = other.GetInstanceID();
        float now = Time.time;
        if (enemyLastContactHit.TryGetValue(enemyId, out float lastHit) && now - lastHit < perEnemyContactCooldown)
        {
            return;
        }

        int dmg = ExtractEnemyContactDamage(other);
        if (dmg > 0)
        {
            enemyLastContactHit[enemyId] = now;
            TakeDamage(dmg, ignoreIFrames: true);
        }
    }

    private int ExtractEnemyContactDamage(GameObject enemyObj)
    {
        if (enemyObj.TryGetComponent<EnemyMelee>(out var melee) && melee.IsAlive) return Mathf.Max(2, melee.damageCaused);
        if (enemyObj.TryGetComponent<EnemyRange>(out var range) && range.IsAlive) return Mathf.Max(2, range.damageCaused);
        if (enemyObj.TryGetComponent<BossBase>(out var boss) && boss.IsAlive) return Mathf.Max(3, boss.contactDamage);
        return 0;
    }

    /// <summary>
    /// Unified entry point for ALL player damage (swarms, bullets, boss attacks).
    /// Swarm contact passes ignoreIFrames: true (throttled per enemy); projectiles use brief guard.
    /// Absorbs through Shield first.
    /// </summary>
    public void TakeDamage(int damage, bool ignoreIFrames = false)
    {
        if (isDead || damage <= 0 || character == null) return;
        if (!ignoreIFrames && Time.time - lastNonContactDamageTime < projectileDamageCooldown) return;

        if (!ignoreIFrames)
        {
            lastNonContactDamageTime = Time.time;
        }

        int incoming = damage;
        if (character.currentShield > 0)
        {
            int absorbed = Mathf.Min(incoming, character.currentShield);
            character.ReduceShield(absorbed);
            incoming -= absorbed;

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnShockwaveRing(transform.position, GameFeelManager.PaletteArcaneCyan, 0.3f, 1.3f, 0.2f);
            }
        }

        if (incoming > 0)
        {
            character.currentHealth = Mathf.Max(0, character.currentHealth - incoming);

            // Throttle heavy screen shake/flash slightly so 8 simultaneous hits feel punchy without blinding the player
            float now = Time.unscaledTime;
            if (now - lastFeedbackTime >= 0.08f)
            {
                lastFeedbackTime = now;
                if (hitFlash != null) hitFlash.FlashRed(0.11f);
                if (blinkRoutine != null) StopCoroutine(blinkRoutine);
                if (character.currentHealth > 0)
                {
                    blinkRoutine = StartCoroutine(DamageBlink());
                }
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.ScreenFlash(GameFeelManager.PaletteCrimson, 0.30f, 0.14f);
                    GameFeelManager.Instance.Shake(0.36f, 0.16f);
                }
            }

            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.SpawnDamageNumber(transform.position, incoming, false, isPlayerDamage: true);
            }

            if (character.currentHealth <= 0)
            {
                Die();
            }
        }

        UpdateHealthBar();
        UpdateShieldBar();
    }

    private IEnumerator DamageBlink()
    {
        if (spriteRenderer == null) yield break;

        Color c = spriteRenderer.color;
        c.a = 0.55f;
        spriteRenderer.color = c;
        yield return new WaitForSeconds(0.08f);

        if (spriteRenderer != null)
        {
            c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }
        blinkRoutine = null;
    }

    public void AddHealth(int healthAmount)
    {
        if (isDead || character == null || healthAmount <= 0) return;

        int before = character.currentHealth;
        character.currentHealth = Mathf.Min(character.maxHealth, character.currentHealth + healthAmount);
        int gained = character.currentHealth - before;

        if (gained > 0 && GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.SpawnHealNumber(transform.position, gained);
            GameFeelManager.Instance.SpawnPickupBurst(transform.position, GameFeelManager.PaletteEmerald);
            if (SpellVisualLibrary.Instance != null)
            {
                SpellVisualLibrary.Instance.PlayHealEffectOn(transform, 1.85f);
            }
        }

        UpdateHealthBar();
    }

    public void UpdateHealthBar()
    {
        if (character == null || character.maxHealth <= 0) return;
        targetHealthFill = Mathf.Clamp01((float)character.currentHealth / character.maxHealth);
    }

    public void UpdateShieldBar()
    {
        if (character == null || character.maxShield <= 0) return;
        targetShieldFill = Mathf.Clamp01((float)character.currentShield / character.maxShield);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (AudioManager.Instance != null && AudioManager.Instance.musicSource != null)
        {
            AudioManager.Instance.musicSource.Stop();
        }

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ScreenFlash(GameFeelManager.PaletteCrimson, 0.55f, 0.4f);
            GameFeelManager.Instance.Shake(0.6f, 0.35f);
            GameFeelManager.Instance.SpawnDeathBurst(transform.position, GameFeelManager.PaletteCrimson, true);
            GameFeelManager.Instance.SetGameOver(true);
        }

        if (gameOverCanvas != null)
        {
            gameOverCanvas.gameObject.SetActive(true);
        }

        Movement movement = GetComponent<Movement>();
        if (movement != null)
        {
            movement.SetDead(true);
        }
    }
}
