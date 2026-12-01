using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class HitFlash2D : MonoBehaviour
{
    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private Coroutine flashRoutine;
    private bool initialized;

    private void Awake()
    {
        CacheRenderers();
    }

    public void CacheRenderers()
    {
        if (initialized) return;
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                originalColors[i] = renderers[i].color;
            }
        }
        initialized = true;
    }

    public void SetBaseColor(Color color)
    {
        CacheRenderers();
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = color;
            if (renderers[i] != null && flashRoutine == null)
            {
                renderers[i].color = color;
            }
        }
    }

    public void Flash(Color flashColor, float duration = 0.08f)
    {
        CacheRenderers();
        if (!gameObject.activeInHierarchy) return;

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            RestoreVisuals();
        }
        flashRoutine = StartCoroutine(FlashCoroutine(flashColor, duration));
    }

    public void FlashWhite(float duration = 0.08f)
    {
        // Crisp warm hit tint using the sprite's native shader (never breaks 2D alpha!)
        Flash(new Color(1f, 0.42f, 0.32f, 1f), duration);
    }

    public void FlashRed(float duration = 0.12f)
    {
        Flash(new Color(1f, 0.22f, 0.25f, 1f), duration);
    }

    public void ResetVisuals()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }
        RestoreVisuals();
    }

    private IEnumerator FlashCoroutine(Color flashColor, float duration)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = flashColor;
        }

        yield return new WaitForSecondsRealtime(duration);
        RestoreVisuals();
        flashRoutine = null;
    }

    private void RestoreVisuals()
    {
        if (!initialized || renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].color = originalColors[i];
        }
    }

    private void OnDisable()
    {
        ResetVisuals();
    }
}
