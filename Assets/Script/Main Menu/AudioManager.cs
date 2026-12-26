using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;
    public Sound[] musicSound, sfxSound;
    public AudioSource musicSource, sfxSource;

    [Header("Juice Audio Tuning")]
    [SerializeField] private float defaultPitchMin = 0.93f;
    [SerializeField] private float defaultPitchMax = 1.07f;
    [SerializeField] private float minRepeatInterval = 0.045f;
    [SerializeField] private int sfxChannelCount = 5;

    private const string MusicVolKey = "MusicVolume";
    private const string SfxVolKey = "SFXVolume";

    public float MusicVolume { get; private set; } = 0.75f;
    public float SfxVolume { get; private set; } = 0.9f;

    private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();
    private readonly Dictionary<string, AudioClip> musicLookup = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioClip> sfxLookup = new Dictionary<string, AudioClip>();
    private readonly List<AudioSource> sfxChannels = new List<AudioSource>();
    private int nextSfxChannel;
    private bool prefsDirty;
    private float nextPrefsSaveTime;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildSoundLookups();
            BuildSfxChannelPool();
            LoadSavedVolumes();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void BuildSoundLookups()
    {
        musicLookup.Clear();
        if (musicSound != null)
        {
            for (int i = 0; i < musicSound.Length; i++)
            {
                if (musicSound[i] != null && !string.IsNullOrEmpty(musicSound[i].name) && musicSound[i].clip != null)
                {
                    musicLookup[musicSound[i].name] = musicSound[i].clip;
                }
            }
        }

        sfxLookup.Clear();
        if (sfxSound != null)
        {
            for (int i = 0; i < sfxSound.Length; i++)
            {
                if (sfxSound[i] != null && !string.IsNullOrEmpty(sfxSound[i].name) && sfxSound[i].clip != null)
                {
                    sfxLookup[sfxSound[i].name] = sfxSound[i].clip;
                }
            }
        }
    }

    private void BuildSfxChannelPool()
    {
        sfxChannels.Clear();
        if (sfxSource != null)
        {
            sfxChannels.Add(sfxSource);
        }

        int desired = Mathf.Max(2, sfxChannelCount);
        while (sfxChannels.Count < desired)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            sfxChannels.Add(src);
        }
    }

    private void Update()
    {
        if (prefsDirty && Time.unscaledTime >= nextPrefsSaveTime)
        {
            PlayerPrefs.Save();
            prefsDirty = false;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && prefsDirty)
        {
            PlayerPrefs.Save();
            prefsDirty = false;
        }
    }

    private void LoadSavedVolumes()
    {
        MusicVolume = PlayerPrefs.GetFloat(MusicVolKey, 0.75f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolKey, 0.9f);
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolKey, MusicVolume);
        MarkPrefsDirty();
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolKey, SfxVolume);
        MarkPrefsDirty();
        ApplyVolumes();
    }

    private void MarkPrefsDirty()
    {
        prefsDirty = true;
        nextPrefsSaveTime = Time.unscaledTime + 0.4f;
    }

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = MusicVolume;
        for (int i = 0; i < sfxChannels.Count; i++)
        {
            if (sfxChannels[i] != null) sfxChannels[i].volume = SfxVolume;
        }
    }

    private void Start()
    {
        PlayMusicForScene();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        lastPlayTimes.Clear();
        PlayMusicForScene();
    }

    private void OnDestroy()
    {
        if (prefsDirty)
        {
            PlayerPrefs.Save();
            prefsDirty = false;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void PlayMusicForScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName == "InGame")
        {
            PlayMusic("InGame");
        }
        else if (sceneName == "MainMenu" || sceneName == "ClaimScore" || sceneName == "Leaderboard" || sceneName == "SubmitScoree")
        {
            PlayMusic("MainMenu");
        }
    }

    public void PlayMusic(string name)
    {
        if (musicSource == null || string.IsNullOrEmpty(name)) return;

        if (!musicLookup.TryGetValue(name, out AudioClip clip) || clip == null)
        {
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlaySFX(string name)
    {
        PlaySFX(name, defaultPitchMin, defaultPitchMax, 1f);
    }

    public void PlaySFX(string name, float pitchMin, float pitchMax, float volumeScale = 1f)
    {
        if (sfxChannels.Count == 0 || string.IsNullOrEmpty(name)) return;

        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(name, out float lastTime) && now - lastTime < minRepeatInterval)
        {
            return;
        }
        lastPlayTimes[name] = now;

        if (!sfxLookup.TryGetValue(name, out AudioClip clip) || clip == null) return;
        PlayOnPooledChannel(clip, pitchMin, pitchMax, volumeScale);
    }

    public void PlayClip(AudioClip clip, float pitchMin = 0.94f, float pitchMax = 1.06f, float volumeScale = 1f)
    {
        if (sfxChannels.Count == 0 || clip == null) return;

        string key = clip.name;
        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(key, out float lastTime) && now - lastTime < minRepeatInterval)
        {
            return;
        }
        lastPlayTimes[key] = now;

        PlayOnPooledChannel(clip, pitchMin, pitchMax, volumeScale);
    }

    private void PlayOnPooledChannel(AudioClip clip, float pitchMin, float pitchMax, float volumeScale)
    {
        AudioSource src = sfxChannels[nextSfxChannel % sfxChannels.Count];
        nextSfxChannel = (nextSfxChannel + 1) % sfxChannels.Count;
        if (src == null) return;

        src.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        src.volume = SfxVolume;
        src.PlayOneShot(clip, volumeScale);
    }
}
