using System.Collections.Generic;
using UnityEngine;

public class Thunder : MonoBehaviour, IPoolable
{
    public float damage = 1f;
    public float lightningDuration = 0.85f;
    public string sfxName;

    public AudioClip thunderSFX;
    public AudioClip fireSFX;
    public AudioClip rockSFX;
    public AudioClip obeliskSFX;

    [HideInInspector] public bool autoDespawn = true;
    [HideInInspector] public float overrideDuration = -1f;

    private AudioSource audioSource;
    private Animator animator;
    private Collider2D col;
    private float lifeTimer;
    private readonly HashSet<int> hitIds = new HashSet<int>();

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        animator = GetComponent<Animator>();
        col = GetComponent<Collider2D>();
    }

    public void OnSpawnFromPool()
    {
        hitIds.Clear();

        // Replay native spell animation cleanly from frame 0 on every pooled spawn!
        float clipDuration = 0.9f;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Rebind();
            animator.Update(0f);
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.length > 0.1f)
            {
                clipDuration = info.length;
            }
        }

        if (overrideDuration > 0f)
        {
            lifeTimer = overrideDuration;
        }
        else
        {
            // Play full native animation clip (clamped cleanly so it never lingers frozen)
            lifeTimer = Mathf.Clamp(clipDuration, 0.55f, 1.4f);
        }

        if (col != null)
        {
            col.enabled = damage > 0f;
        }

        AudioClip selectedSFX = GetSFXByName(sfxName);
        if (selectedSFX != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayClip(selectedSFX, 0.92f, 1.1f, 0.78f);
            }
            else if (audioSource != null)
            {
                audioSource.PlayOneShot(selectedSFX);
            }
        }
    }

    public void OnReturnToPool()
    {
        hitIds.Clear();
        autoDespawn = true;
        overrideDuration = -1f;
    }

    private void Update()
    {
        if (!autoDespawn) return;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (damage <= 0f || collision == null) return;

        IDamageable target = collision.GetComponent<IDamageable>() ?? collision.GetComponentInParent<IDamageable>();
        if (target == null || !target.IsAlive) return;

        int id = target.DamageTransform.gameObject.GetInstanceID();
        if (!hitIds.Add(id)) return;

        target.TakeDamage(damage, Vector2.zero, false);
    }

    private AudioClip GetSFXByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        return name.ToLowerInvariant() switch
        {
            "thunder" => thunderSFX,
            "fire" => fireSFX,
            "rock" => rockSFX,
            "obelisk" => obeliskSFX,
            _ => null
        };
    }
}
