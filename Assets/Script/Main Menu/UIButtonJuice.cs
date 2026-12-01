using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Adds crisp hover scale pop, press squash, subtle color highlight, and click SFX
/// to any uGUI Button using unscaled time so it works even while paused.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.09f;
    [SerializeField] private float pressScale = 0.93f;
    [SerializeField] private float tweenDuration = 0.14f;
    [SerializeField] private Color hoverTint = new Color(1.12f, 1.04f, 0.88f, 1f);

    private Vector3 baselineScale;
    private Graphic targetGraphic;
    private Color baselineColor = Color.white;
    private Coroutine scaleRoutine;
    private bool capturedBaseline;
    private bool isHovered;

    public void CaptureBaseline()
    {
        if (capturedBaseline) return;
        baselineScale = transform.localScale;
        if (baselineScale == Vector3.zero) baselineScale = Vector3.one;

        var btn = GetComponent<Button>();
        targetGraphic = btn != null ? btn.targetGraphic : GetComponent<Graphic>();
        if (targetGraphic != null) baselineColor = targetGraphic.color;

        capturedBaseline = true;
    }

    private void Start()
    {
        CaptureBaseline();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        CaptureBaseline();
        isHovered = true;
        TweenTo(baselineScale * hoverScale, Ease.OutBack);
        if (targetGraphic != null) targetGraphic.color = baselineColor * hoverTint;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 1.25f, 1.38f, 0.28f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        CaptureBaseline();
        isHovered = false;
        TweenTo(baselineScale, Ease.OutCubic);
        if (targetGraphic != null) targetGraphic.color = baselineColor;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        CaptureBaseline();
        TweenTo(baselineScale * pressScale, Ease.OutCubic, 0.08f);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 0.95f, 1.05f, 0.85f);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        CaptureBaseline();
        TweenTo(isHovered ? baselineScale * hoverScale : baselineScale, Ease.OutBack, 0.12f);
    }

    private void TweenTo(Vector3 target, System.Func<float, float> ease, float? customDuration = null)
    {
        if (!gameObject.activeInHierarchy) return;
        if (scaleRoutine != null) StopCoroutine(scaleRoutine);
        scaleRoutine = StartCoroutine(ScaleCoroutine(target, customDuration ?? tweenDuration, ease));
    }

    private IEnumerator ScaleCoroutine(Vector3 target, float duration, System.Func<float, float> ease)
    {
        Vector3 start = transform.localScale;
        yield return Ease.Tween(duration, t =>
        {
            transform.localScale = Vector3.LerpUnclamped(start, target, t);
        }, ease, unscaled: true);
        transform.localScale = target;
        scaleRoutine = null;
    }

    private void OnDisable()
    {
        if (capturedBaseline)
        {
            transform.localScale = baselineScale;
            if (targetGraphic != null) targetGraphic.color = baselineColor;
        }
    }
}
