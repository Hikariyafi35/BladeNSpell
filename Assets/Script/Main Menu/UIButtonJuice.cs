using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Rich DOTween-style tactile button juice (zero external dependencies, WebGL-safe, unscaled time):
/// - Springy OutBack hover scale + optional slide nudge + playful micro-tilt wobble + warm glow tint
/// - Snappy squash-and-stretch press & OutElastic bounce release
/// - Optional gentle idle breathing pulse (for primary PLAY CTA on Home screen)
/// - LayoutGroup-safe: NEVER modifies anchoredPosition when parented under Horizontal/Vertical/GridLayoutGroup!
/// </summary>
[DisallowMultipleComponent]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Hover & Click Tween")]
    [SerializeField] private float hoverScale = 1.09f;
    [SerializeField] private Vector2 hoverPosOffset = Vector2.zero;
    [SerializeField] private float hoverTiltDegrees = 1.4f;
    [SerializeField] private Vector3 pressSquashScale = new Vector3(1.06f, 0.89f, 1f);
    [SerializeField] private float hoverDuration = 0.17f;
    [SerializeField] private Color hoverTint = new Color(1.15f, 1.07f, 0.90f, 1f);

    [Header("Optional Idle Breathing (Primary CTA)")]
    [SerializeField] private bool enableIdlePulse = false;
    [SerializeField] private float idlePulseAmplitude = 0.032f;
    [SerializeField] private float idlePulseSpeed = 2.6f;

    private RectTransform rectTransform;
    private Vector3 baselineScale = Vector3.one;
    private Vector2 baselineAnchoredPos;
    private Quaternion baselineRotation = Quaternion.identity;
    private Graphic targetGraphic;
    private Color baselineColor = Color.white;

    private Coroutine tweenRoutine;
    private Coroutine entranceRoutine;
    private bool capturedBaseline;
    private bool canAnimatePosition;
    private bool isHovered;
    private bool isPressed;
    private bool isPlayingEntrance;
    private float pulsePhase;

    private bool IsManagedByLayoutGroup()
    {
        return transform.parent != null && transform.parent.GetComponent<LayoutGroup>() != null;
    }

    public void ConfigureHomeStyle(bool primaryCta, Vector2 hoverSlideOffset)
    {
        enableIdlePulse = primaryCta;
        hoverPosOffset = IsManagedByLayoutGroup() ? Vector2.zero : hoverSlideOffset;
        hoverScale = primaryCta ? 1.13f : 1.10f;
        hoverTiltDegrees = primaryCta ? 2.1f : 1.5f;
        pulsePhase = Random.Range(0f, Mathf.PI * 2f);
        canAnimatePosition = !IsManagedByLayoutGroup() && hoverPosOffset.sqrMagnitude > 0.01f;
    }

    public void CaptureBaseline()
    {
        if (capturedBaseline) return;
        rectTransform = transform as RectTransform;
        baselineScale = transform.localScale;
        if (baselineScale == Vector3.zero) baselineScale = Vector3.one;

        bool insideLayout = IsManagedByLayoutGroup();
        canAnimatePosition = !insideLayout && hoverPosOffset.sqrMagnitude > 0.01f;
        if (rectTransform != null && !insideLayout)
        {
            baselineAnchoredPos = rectTransform.anchoredPosition;
        }
        baselineRotation = transform.localRotation;

        var btn = GetComponent<Button>();
        targetGraphic = btn != null ? btn.targetGraphic : GetComponent<Graphic>();
        if (targetGraphic != null) baselineColor = targetGraphic.color;

        capturedBaseline = true;
    }

    private void Start()
    {
        CaptureBaseline();
    }

    private void Update()
    {
        if (!capturedBaseline || !enableIdlePulse || isHovered || isPressed || isPlayingEntrance) return;

        float wave = Mathf.Sin(Time.unscaledTime * idlePulseSpeed + pulsePhase);
        float s = 1f + wave * idlePulseAmplitude;
        transform.localScale = baselineScale * s;
        if (canAnimatePosition && rectTransform != null)
        {
            rectTransform.anchoredPosition = baselineAnchoredPos + new Vector2(0f, wave * 2.5f);
        }
    }

    /// <summary>
    /// Plays a DOTween-style staggered slide-in + OutBack pop entrance (skipped safely on LayoutGroup children).
    /// </summary>
    public void PlayEntranceSlide(Vector2 fromOffset, float delay, float duration = 0.42f)
    {
        CaptureBaseline();
        if (!gameObject.activeInHierarchy) return;
        if (entranceRoutine != null) StopCoroutine(entranceRoutine);
        if (tweenRoutine != null) StopCoroutine(tweenRoutine);
        bool slidePos = !IsManagedByLayoutGroup() && rectTransform != null;
        if (slidePos) canAnimatePosition = true;
        entranceRoutine = StartCoroutine(EntranceSlideCoroutine(slidePos ? fromOffset : Vector2.zero, slidePos, delay, duration));
    }

    private IEnumerator EntranceSlideCoroutine(Vector2 fromOffset, bool slidePos, float delay, float duration)
    {
        isPlayingEntrance = true;
        var cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        transform.localScale = baselineScale * 0.72f;
        if (slidePos && rectTransform != null) rectTransform.anchoredPosition = baselineAnchoredPos + fromOffset;

        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        yield return Ease.Tween(duration, t =>
        {
            cg.alpha = Mathf.Clamp01(t * 1.4f);
            transform.localScale = Vector3.LerpUnclamped(baselineScale * 0.72f, baselineScale, t);
            if (slidePos && rectTransform != null)
            {
                rectTransform.anchoredPosition = Vector2.LerpUnclamped(baselineAnchoredPos + fromOffset, baselineAnchoredPos, t);
            }
        }, Ease.OutBack, unscaled: true);

        cg.alpha = 1f;
        transform.localScale = baselineScale;
        if (slidePos && rectTransform != null) rectTransform.anchoredPosition = baselineAnchoredPos;
        isPlayingEntrance = false;
        entranceRoutine = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        CaptureBaseline();
        if (isPlayingEntrance) return;
        isHovered = true;
        float tilt = hoverPosOffset.x < 0f ? -hoverTiltDegrees : hoverTiltDegrees;
        StartTween(
            baselineScale * hoverScale,
            baselineAnchoredPos + hoverPosOffset,
            baselineRotation * Quaternion.Euler(0f, 0f, tilt),
            hoverDuration,
            Ease.OutBack
        );
        if (targetGraphic != null) targetGraphic.color = baselineColor * hoverTint;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 1.25f, 1.38f, 0.28f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        CaptureBaseline();
        if (isPlayingEntrance) return;
        isHovered = false;
        isPressed = false;
        StartTween(baselineScale, baselineAnchoredPos, baselineRotation, 0.16f, Ease.OutCubic);
        if (targetGraphic != null) targetGraphic.color = baselineColor;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        CaptureBaseline();
        isPressed = true;
        Vector3 squash = new Vector3(
            baselineScale.x * pressSquashScale.x,
            baselineScale.y * pressSquashScale.y,
            baselineScale.z
        );
        StartTween(squash, baselineAnchoredPos + hoverPosOffset * 0.5f, baselineRotation, 0.08f, Ease.OutCubic);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 0.95f, 1.05f, 0.85f);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        CaptureBaseline();
        isPressed = false;
        StartTween(
            isHovered ? baselineScale * hoverScale : baselineScale,
            isHovered ? baselineAnchoredPos + hoverPosOffset : baselineAnchoredPos,
            baselineRotation,
            0.22f,
            Ease.OutElastic
        );
    }

    private void StartTween(Vector3 targetScale, Vector2 targetPos, Quaternion targetRot, float duration, System.Func<float, float> ease)
    {
        if (!gameObject.activeInHierarchy) return;
        if (tweenRoutine != null) StopCoroutine(tweenRoutine);
        tweenRoutine = StartCoroutine(TweenCoroutine(targetScale, targetPos, targetRot, duration, ease));
    }

    private IEnumerator TweenCoroutine(Vector3 targetScale, Vector2 targetPos, Quaternion targetRot, float duration, System.Func<float, float> ease)
    {
        Vector3 startScale = transform.localScale;
        Vector2 startPos = (canAnimatePosition && rectTransform != null) ? rectTransform.anchoredPosition : Vector2.zero;
        Quaternion startRot = transform.localRotation;

        yield return Ease.Tween(duration, t =>
        {
            transform.localScale = Vector3.LerpUnclamped(startScale, targetScale, t);
            if (canAnimatePosition && rectTransform != null)
            {
                rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, t);
            }
            transform.localRotation = Quaternion.SlerpUnclamped(startRot, targetRot, t);
        }, ease, unscaled: true);

        transform.localScale = targetScale;
        if (canAnimatePosition && rectTransform != null) rectTransform.anchoredPosition = targetPos;
        transform.localRotation = targetRot;
        tweenRoutine = null;
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;
        isPlayingEntrance = false;
        if (capturedBaseline)
        {
            transform.localScale = baselineScale;
            if (canAnimatePosition && rectTransform != null) rectTransform.anchoredPosition = baselineAnchoredPos;
            transform.localRotation = baselineRotation;
            if (targetGraphic != null) targetGraphic.color = baselineColor;
        }
    }
}
