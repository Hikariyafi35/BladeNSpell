using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Global smooth dark-navy fade-out / fade-in scene transition manager.
/// Guarantees Time.timeScale = 1f and resets GameFeelManager time locks on every scene switch.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    private Image fadeImage;
    private bool isTransitioning;

    public static SceneTransitionManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        var existing = FindFirstObjectByType<SceneTransitionManager>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("SceneTransitionManager");
        Instance = go.AddComponent<SceneTransitionManager>();
        return Instance;
    }

    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        EnsureInstance().BeginTransition(sceneName);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlayCanvas();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildOverlayCanvas()
    {
        var canvasGo = new GameObject("SceneTransitionCanvas");
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var imgGo = new GameObject("FadeOverlay");
        imgGo.transform.SetParent(canvasGo.transform, false);
        fadeImage = imgGo.AddComponent<Image>();
        fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 0f);
        fadeImage.raycastTarget = false;

        var rt = fadeImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public void BeginTransition(string sceneName)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        isTransitioning = true;
        if (fadeImage != null) fadeImage.raycastTarget = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("button click", 0.96f, 1.05f, 0.85f);
        }

        // Fade out cleanly using unscaled time (works even while paused at timeScale = 0)
        float t = 0f;
        const float fadeOutDur = 0.20f;
        while (t < fadeOutDur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / fadeOutDur);
            if (fadeImage != null) fadeImage.color = new Color(0.03f, 0.04f, 0.08f, a);
            yield return null;
        }
        if (fadeImage != null) fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 1f);

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.ResetTimeLocks();
        }
        Time.timeScale = 1f;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone) yield return null;
        }
        else
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
        }

        // Fade back in
        t = 0f;
        const float fadeInDur = 0.26f;
        while (t < fadeInDur)
        {
            t += Time.unscaledDeltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeInDur);
            if (fadeImage != null) fadeImage.color = new Color(0.03f, 0.04f, 0.08f, a);
            yield return null;
        }

        if (fadeImage != null)
        {
            fadeImage.color = new Color(0.03f, 0.04f, 0.08f, 0f);
            fadeImage.raycastTarget = false;
        }
        isTransitioning = false;
    }
}
