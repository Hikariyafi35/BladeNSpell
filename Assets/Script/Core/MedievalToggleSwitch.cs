using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Authentic pixel-art Medieval Pill Toggle Switch built directly from Mediavel.png
/// (dark espresso pill track when OFF, warm golden-tan pill track when ON, smooth sliding pixel knob).
/// Works smoothly both during live gameplay and while paused (uses unscaledDeltaTime).
/// </summary>
public class MedievalToggleSwitch : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image trackImage;
    [SerializeField] private RectTransform knobRect;
    [SerializeField] private Image knobImage;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private float knobTravelX = 18f;

    private bool isOn;
    private float currentLerp;
    private bool initialized;

    public bool IsOn => isOn;
    public event Action<bool> OnValueChanged;

    public void Setup(Image track, RectTransform knob, Image knobImg, TMP_Text statusLabel, float travelX)
    {
        trackImage = track;
        knobRect = knob;
        knobImage = knobImg;
        stateText = statusLabel;
        knobTravelX = travelX;
        ApplyVisualImmediate();
    }

    public void SetState(bool on, bool notify = false, bool instant = false)
    {
        isOn = on;
        if (!initialized || instant)
        {
            currentLerp = isOn ? 1f : 0f;
            initialized = true;
            ApplyVisualImmediate();
        }
        else
        {
            ApplySpritesAndLabel();
        }

        if (notify)
        {
            OnValueChanged?.Invoke(isOn);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        SetState(!isOn, notify: true, instant: false);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", isOn ? 1.04f : 0.90f, isOn ? 1.12f : 0.98f, 0.85f);
        }
    }

    private void OnEnable()
    {
        currentLerp = isOn ? 1f : 0f;
        ApplyVisualImmediate();
    }

    private void Update()
    {
        float target = isOn ? 1f : 0f;
        if (!Mathf.Approximately(currentLerp, target))
        {
            currentLerp = Mathf.MoveTowards(currentLerp, target, Time.unscaledDeltaTime * 9f);
            UpdateKnobPosition();
        }
    }

    private void ApplyVisualImmediate()
    {
        ApplySpritesAndLabel();
        UpdateKnobPosition();
    }

    private void ApplySpritesAndLabel()
    {
        var theme = MedievalUITheme.Load();
        if (trackImage != null && theme != null)
        {
            Sprite s = isOn ? theme.toggleTrackOn : theme.toggleTrackOff;
            if (s != null)
            {
                trackImage.sprite = s;
                trackImage.type = Image.Type.Simple;
                trackImage.preserveAspect = true;
            }
            trackImage.color = Color.white;
        }
        if (knobImage != null && theme != null && theme.toggleKnob != null)
        {
            knobImage.sprite = theme.toggleKnob;
            knobImage.type = Image.Type.Simple;
            knobImage.preserveAspect = true;
            knobImage.color = Color.white;
        }
        if (stateText != null)
        {
            stateText.text = isOn ? "ON" : "OFF";
        }
    }

    private void UpdateKnobPosition()
    {
        if (knobRect == null) return;
        float x = Mathf.Lerp(-knobTravelX, knobTravelX, Mathf.SmoothStep(0f, 1f, currentLerp));
        knobRect.anchoredPosition = new Vector2(x, 0f);
    }

    /// <summary>
    /// Helper factory to create a ready-to-use pixel-art Medieval Toggle Switch (Mediavel.png).
    /// </summary>
    public static MedievalToggleSwitch Create(Transform parent, string name, Vector2 size, TMP_Text externalStateLabel = null)
    {
        var theme = MedievalUITheme.Load();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;

        var trackImg = go.AddComponent<Image>();
        trackImg.sprite = theme != null ? theme.toggleTrackOff : null;
        trackImg.type = Image.Type.Simple;
        trackImg.preserveAspect = true;
        trackImg.color = Color.white;

        // Crisp round pixel-art knob (Mediavel_655 = 12x12) sized proportionally to the 32x15 pill track
        float knobSz = Mathf.Round(size.y * 0.78f);
        float travelX = Mathf.Max(6f, (size.x - knobSz) * 0.42f);

        var knobGo = new GameObject("Knob");
        knobGo.transform.SetParent(go.transform, false);
        var kRt = knobGo.AddComponent<RectTransform>();
        kRt.anchorMin = new Vector2(0.5f, 0.5f);
        kRt.anchorMax = new Vector2(0.5f, 0.5f);
        kRt.pivot = new Vector2(0.5f, 0.5f);
        kRt.sizeDelta = new Vector2(knobSz, knobSz);
        kRt.anchoredPosition = new Vector2(-travelX, 0f);

        var knobImg = knobGo.AddComponent<Image>();
        knobImg.sprite = theme != null ? theme.toggleKnob : null;
        knobImg.type = Image.Type.Simple;
        knobImg.preserveAspect = true;
        knobImg.color = Color.white;
        knobImg.raycastTarget = false;

        var sw = go.AddComponent<MedievalToggleSwitch>();
        sw.Setup(trackImg, kRt, knobImg, externalStateLabel, travelX);
        return sw;
    }
}
