using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Synchronizes the InGame Pause Menu volume sliders and pixel-art Mobile Joystick toggle switch
/// with AudioManager and MobileControlsHUD.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;
    [SerializeField] private MedievalToggleSwitch touchToggleSwitch;
    [SerializeField] private TMP_Text touchToggleLabel;

    private bool isSyncing;

    private void Awake()
    {
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        if (touchToggleSwitch != null)
        {
            touchToggleSwitch.OnValueChanged += OnTouchToggleChanged;
        }
    }

    private void OnEnable()
    {
        SyncFromAudioManager();
        RefreshTouchToggle();
    }

    private void OnDestroy()
    {
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        if (touchToggleSwitch != null) touchToggleSwitch.OnValueChanged -= OnTouchToggleChanged;
    }

    public void BindControls(Slider music, Slider sfx, TMP_Text musicVal, TMP_Text sfxVal, MedievalToggleSwitch touchSwitch = null, TMP_Text touchLbl = null)
    {
        musicSlider = music;
        sfxSlider = sfx;
        musicValueText = musicVal;
        sfxValueText = sfxVal;
        touchToggleSwitch = touchSwitch;
        touchToggleLabel = touchLbl;
    }

    private void OnTouchToggleChanged(bool enabled)
    {
        MobileControlsHUD.SetTouchEnabled(enabled);
        if (touchToggleLabel != null)
        {
            touchToggleLabel.text = enabled ? "ON" : "OFF";
        }
    }

    private void RefreshTouchToggle()
    {
        bool enabled = MobileControlsHUD.IsTouchEnabled();
        if (touchToggleSwitch != null)
        {
            touchToggleSwitch.SetState(enabled, notify: false, instant: true);
        }
        if (touchToggleLabel != null)
        {
            touchToggleLabel.text = enabled ? "ON" : "OFF";
        }
    }

    private void SyncFromAudioManager()
    {
        isSyncing = true;
        float mVol = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : PlayerPrefs.GetFloat("MusicVolume", 0.75f);
        float sVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : PlayerPrefs.GetFloat("SFXVolume", 0.9f);

        if (musicSlider != null) musicSlider.SetValueWithoutNotify(mVol);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sVol);
        UpdateLabels(mVol, sVol);
        isSyncing = false;
    }

    private void OnMusicChanged(float value)
    {
        if (isSyncing) return;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat("MusicVolume", Mathf.Clamp01(value));
        }
        if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void OnSfxChanged(float value)
    {
        if (isSyncing) return;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat("SFXVolume", Mathf.Clamp01(value));
        }
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void UpdateLabels(float mVol, float sVol)
    {
        if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(mVol * 100f)}%";
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(sVol * 100f)}%";
    }
}
