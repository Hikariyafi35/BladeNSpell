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

    private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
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

    public void PlayMusicForScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName == "InGame")
        {
            PlayMusic("InGame");
        }
        else if (sceneName == "MainMenu")
        {
            PlayMusic("MainMenu");
        }
    }

    public void PlayMusic(string name)
    {
        if (musicSource == null || musicSound == null) return;

        Sound s = Array.Find(musicSound, x => x.name == name);
        if (s == null || s.clip == null)
        {
            return;
        }

        if (musicSource.clip == s.clip && musicSource.isPlaying) return;
        musicSource.clip = s.clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlaySFX(string name)
    {
        PlaySFX(name, defaultPitchMin, defaultPitchMax, 1f);
    }

    public void PlaySFX(string name, float pitchMin, float pitchMax, float volumeScale = 1f)
    {
        if (sfxSource == null || sfxSound == null || string.IsNullOrEmpty(name)) return;

        // Prevent harsh audio clipping when many hits or gems trigger on the same frame
        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(name, out float lastTime) && now - lastTime < minRepeatInterval)
        {
            return;
        }
        lastPlayTimes[name] = now;

        Sound s = Array.Find(sfxSound, x => x.name == name);
        if (s == null || s.clip == null) return;

        sfxSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        sfxSource.PlayOneShot(s.clip, volumeScale);
    }

    public void PlayClip(AudioClip clip, float pitchMin = 0.94f, float pitchMax = 1.06f, float volumeScale = 1f)
    {
        if (sfxSource == null || clip == null) return;

        string key = clip.name;
        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(key, out float lastTime) && now - lastTime < minRepeatInterval)
        {
            return;
        }
        lastPlayTimes[key] = now;

        sfxSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        sfxSource.PlayOneShot(clip, volumeScale);
    }
}
