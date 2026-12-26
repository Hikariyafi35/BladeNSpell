using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Hybrid Global Live (Firebase Realtime Database via UnityWebRequest REST API) + Local Fallback Leaderboard.
/// 100% WebGL & itch.io compatible (HTTPS + CORS, zero native SDKs).
/// </summary>
public class LeaderboardManager2 : MonoBehaviour
{
    public static LeaderboardManager2 Instance { get; private set; }

    public const string DefaultFirebaseDatabaseUrl = "https://bladenspell-default-rtdb.asia-southeast1.firebasedatabase.app";

    private const string LeaderboardPrefsKey = "Leaderboard";
    public const int MaxEntries = 100;
    private const float RequestTimeoutSeconds = 7f;

    [Header("Live Global Leaderboard (Firebase RTDB)")]
    [SerializeField] private bool enableLiveGlobalLeaderboard = true;
    [SerializeField] private string firebaseDatabaseUrl = DefaultFirebaseDatabaseUrl;

    [Header("Scene UI References")]
    [SerializeField] private TMP_Text[] nameTexts;
    [SerializeField] private TMP_Text[] scoreTexts;
    [SerializeField] private RectTransform scrollContentContainer;
    [SerializeField] private TMP_FontAsset titleFontAsset;
    [SerializeField] private TMP_FontAsset scoreFontAsset;
    [SerializeField] private Sprite rowBgSprite;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject resetButtonObject;

    private readonly List<RowWidgets> dynamicRows = new List<RowWidgets>();

    private class RowWidgets
    {
        public GameObject Root;
        public Image BgImage;
        public Outline BorderOutline;
        public TMP_Text RankText;
        public TMP_Text NameText;
        public TMP_Text ScoreText;
    }

    private static List<LeaderboardEntry> cachedLeaderboard;
    private static readonly Regex EntryObjectRegex = new Regex(@"\{[^{}]*\}", RegexOptions.Compiled);
    private static readonly Regex NameFieldRegex = new Regex(@"""name""\s*:\s*""([^""]{1,16})""", RegexOptions.Compiled);
    private static readonly Regex ScoreFieldRegex = new Regex(@"""score""\s*:\s*(-?\d+)", RegexOptions.Compiled);

    public bool IsLiveEnabled => enableLiveGlobalLeaderboard && !string.IsNullOrWhiteSpace(GetSanitizedBaseUrl());

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (string.IsNullOrWhiteSpace(firebaseDatabaseUrl))
        {
            firebaseDatabaseUrl = DefaultFirebaseDatabaseUrl;
        }

        EnsureLoaded();
        AutoBindSceneReferences();
        UpdateResetButtonVisibility();
        UpdateLeaderboardUI();
    }

    private void Start()
    {
        AutoBindSceneReferences();
        UpdateResetButtonVisibility();
        UpdateLeaderboardUI();

        if (IsLiveEnabled)
        {
            StartCoroutine(FetchLiveLeaderboardCoroutine());
        }
        else
        {
            SetStatus("LOCAL HALL OF FAME", new Color(0.76f, 0.80f, 0.88f, 0.9f));
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static string GetEndpointUrl(string customBaseUrl = null)
    {
        string url = string.IsNullOrWhiteSpace(customBaseUrl) ? DefaultFirebaseDatabaseUrl : customBaseUrl;
        return url.Trim().TrimEnd('/') + "/leaderboard.json";
    }

    private string GetSanitizedBaseUrl()
    {
        return string.IsNullOrWhiteSpace(firebaseDatabaseUrl)
            ? DefaultFirebaseDatabaseUrl
            : firebaseDatabaseUrl.Trim().TrimEnd('/');
    }

    public static List<LeaderboardEntry> GetEntries()
    {
        EnsureLoaded();
        return cachedLeaderboard;
    }

    public static void AddEntry(string playerName, int score)
    {
        EnsureLoaded();
        string cleanName = SanitizeName(playerName);
        int cleanScore = Mathf.Clamp(score, 0, 99999999);

        cachedLeaderboard.Add(new LeaderboardEntry(cleanName, cleanScore));
        SortAndTrim(cachedLeaderboard);
        SaveLeaderboardStatic();

        if (Instance != null)
        {
            Instance.UpdateLeaderboardUI();
        }
    }

    /// <summary>
    /// Submits a score to the Live Firebase Realtime Database AND caches it locally immediately as fallback.
    /// Safe to run from any MonoBehaviour (e.g. ClaimScore) on PC, Mobile, and WebGL itch.io.
    /// </summary>
    public static IEnumerator SubmitEntryLiveCoroutine(string playerName, int score, Action<bool, string> onComplete = null)
    {
        string cleanName = SanitizeName(playerName);
        int cleanScore = Mathf.Clamp(score, 0, 99999999);

        // Save locally right away so even offline players never lose their run
        AddEntry(cleanName, cleanScore);

        string endpoint = GetEndpointUrl();
        string payload = $"{{\"name\":\"{EscapeJson(cleanName)}\",\"score\":{cleanScore}}}";
        byte[] bodyBytes = Encoding.UTF8.GetBytes(payload);

        using (var req = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyBytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = Mathf.RoundToInt(RequestTimeoutSeconds);

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                onComplete?.Invoke(true, "Score submitted to Global Hall of Fame!");
            }
            else
            {
                Debug.LogWarning($"[LeaderboardManager2] Live submit failed (saved locally): {req.error}");
                onComplete?.Invoke(false, "Saved locally (offline mode)");
            }
        }
    }

    public void RefreshLiveLeaderboard()
    {
        if (IsLiveEnabled)
        {
            StartCoroutine(FetchLiveLeaderboardCoroutine());
        }
    }

    private IEnumerator FetchLiveLeaderboardCoroutine()
    {
        SetStatus("SYNCING GLOBAL HALL OF FAME...", new Color(1.00f, 0.88f, 0.44f, 1f));

        string endpoint = GetSanitizedBaseUrl() + "/leaderboard.json";
        using (var req = UnityWebRequest.Get(endpoint))
        {
            req.timeout = Mathf.RoundToInt(RequestTimeoutSeconds);
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[LeaderboardManager2] Live fetch failed (using local cache): {req.error}");
                SetStatus("OFFLINE  •  SHOWING LOCAL SCORES", new Color(1.00f, 0.68f, 0.42f, 1f));
                yield break;
            }

            string rawJson = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            List<LeaderboardEntry> liveEntries = ParseFirebaseEntries(rawJson);

            if (liveEntries != null)
            {
                cachedLeaderboard = liveEntries;
                SortAndTrim(cachedLeaderboard);
                SaveLeaderboardStatic();
                UpdateLeaderboardUI();
                SetStatus("LIVE GLOBAL HALL OF FAME", new Color(0.56f, 1.00f, 0.66f, 1f));
            }
            else
            {
                SetStatus("LIVE GLOBAL HALL OF FAME", new Color(0.56f, 1.00f, 0.66f, 1f));
            }
        }
    }

    public static List<LeaderboardEntry> ParseFirebaseEntries(string rawJson)
    {
        var result = new List<LeaderboardEntry>();
        if (string.IsNullOrWhiteSpace(rawJson) || rawJson.Trim() == "null" || rawJson.Trim() == "{}")
        {
            return result;
        }

        MatchCollection objMatches = EntryObjectRegex.Matches(rawJson);
        for (int i = 0; i < objMatches.Count; i++)
        {
            string objStr = objMatches[i].Value;
            Match nameMatch = NameFieldRegex.Match(objStr);
            Match scoreMatch = ScoreFieldRegex.Match(objStr);

            if (nameMatch.Success && scoreMatch.Success && int.TryParse(scoreMatch.Groups[1].Value, out int parsedScore))
            {
                string parsedName = SanitizeName(nameMatch.Groups[1].Value);
                result.Add(new LeaderboardEntry(parsedName, Mathf.Max(0, parsedScore)));
            }
        }

        SortAndTrim(result);
        return result;
    }

    public static void ClearAll()
    {
        EnsureLoaded();
        cachedLeaderboard.Clear();
        PlayerPrefs.DeleteKey(LeaderboardPrefsKey);
        PlayerPrefs.Save();

        if (Instance != null)
        {
            Instance.UpdateLeaderboardUI();
        }
    }

    public void AddScore(string playerName, int score)
    {
        AddEntry(playerName, score);
    }

    public void ResetLeaderboard()
    {
        ClearAll();
    }

    private static string SanitizeName(string raw)
    {
        string clean = string.IsNullOrWhiteSpace(raw)
            ? "PLY"
            : raw.Trim().ToUpperInvariant();
        if (clean.Length > 3) clean = clean.Substring(0, 3);
        return clean;
    }

    private static string EscapeJson(string s)
    {
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private static void SortAndTrim(List<LeaderboardEntry> list)
    {
        if (list == null) return;
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > MaxEntries)
        {
            list.RemoveRange(MaxEntries, list.Count - MaxEntries);
        }
    }

    private static void EnsureLoaded()
    {
        if (cachedLeaderboard != null) return;

        cachedLeaderboard = new List<LeaderboardEntry>();
        string json = PlayerPrefs.GetString(LeaderboardPrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
        {
            return;
        }

        try
        {
            LeaderboardList parsed = JsonUtility.FromJson<LeaderboardList>(json);
            if (parsed != null && parsed.leaderboard != null)
            {
                cachedLeaderboard = parsed.leaderboard;
                SortAndTrim(cachedLeaderboard);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[LeaderboardManager2] Failed to parse saved leaderboard, resetting safely: {ex.Message}");
            cachedLeaderboard = new List<LeaderboardEntry>();
        }
    }

    private static void SaveLeaderboardStatic()
    {
        string json = JsonUtility.ToJson(new LeaderboardList { leaderboard = cachedLeaderboard });
        PlayerPrefs.SetString(LeaderboardPrefsKey, json);
        PlayerPrefs.Save();
    }

    private bool NeedsRebind(TMP_Text[] arr)
    {
        if (arr == null || arr.Length == 0) return true;
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i] == null || !arr[i].gameObject.scene.IsValid())
            {
                return true;
            }
        }
        return false;
    }

    private void AutoBindSceneReferences()
    {
        if (scrollContentContainer == null)
        {
            var contentGo = GameObject.Find("LeaderboardScrollContent");
            if (contentGo != null) scrollContentContainer = contentGo.GetComponent<RectTransform>();
        }

        if (scrollContentContainer == null && NeedsRebind(nameTexts))
        {
            var found = new List<TMP_Text>();
            for (int i = 1; i <= 5; i++)
            {
                var go = GameObject.Find($"Name_{i}");
                if (go != null && go.TryGetComponent<TMP_Text>(out var t)) found.Add(t);
            }
            if (found.Count > 0) nameTexts = found.ToArray();
        }

        if (scrollContentContainer == null && NeedsRebind(scoreTexts))
        {
            var found = new List<TMP_Text>();
            for (int i = 1; i <= 5; i++)
            {
                var go = GameObject.Find($"Score_{i}");
                if (go != null && go.TryGetComponent<TMP_Text>(out var t)) found.Add(t);
            }
            if (found.Count > 0) scoreTexts = found.ToArray();
        }

        if (statusText == null)
        {
            var stGo = GameObject.Find("LiveStatusText");
            if (stGo != null) statusText = stGo.GetComponent<TMP_Text>();
        }

        if (resetButtonObject == null)
        {
            resetButtonObject = GameObject.Find("ResetScoreBtn");
        }
    }

    private void UpdateResetButtonVisibility()
    {
        // Hide public Reset button in Live Global mode so online itch.io players cannot wipe the global board
        if (resetButtonObject != null)
        {
            resetButtonObject.SetActive(!IsLiveEnabled);
        }
    }

    private void SetStatus(string msg, Color col)
    {
        if (statusText != null)
        {
            statusText.text = msg;
            statusText.color = col;
        }
    }

    public void BindUI(TMP_Text[] names, TMP_Text[] scores)
    {
        nameTexts = names;
        scoreTexts = scores;
        UpdateLeaderboardUI();
    }

    public void UpdateLeaderboardUI()
    {
        EnsureLoaded();

        // Modern Top-100 ScrollView dynamic row rendering
        if (scrollContentContainer != null)
        {
            UpdateScrollableRows();
            return;
        }

        int slotCount = 0;
        if (nameTexts != null) slotCount = Mathf.Max(slotCount, nameTexts.Length);
        if (scoreTexts != null) slotCount = Mathf.Max(slotCount, scoreTexts.Length);

        for (int i = 0; i < slotCount; i++)
        {
            bool hasEntry = i < cachedLeaderboard.Count;
            if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null && nameTexts[i].gameObject.scene.IsValid())
            {
                nameTexts[i].text = hasEntry ? cachedLeaderboard[i].name : "---";
            }
            if (scoreTexts != null && i < scoreTexts.Length && scoreTexts[i] != null && scoreTexts[i].gameObject.scene.IsValid())
            {
                scoreTexts[i].text = hasEntry ? cachedLeaderboard[i].score.ToString("N0") : "0";
            }
        }
    }

    private void UpdateScrollableRows()
    {
        // Always display the full Top 100 leaderboard (#1 through #100)
        int visibleCount = MaxEntries;

        while (dynamicRows.Count < visibleCount)
        {
            dynamicRows.Add(CreateDynamicRow(dynamicRows.Count));
        }

        Color colGold = new Color(1.00f, 0.84f, 0.34f, 1f);
        Color colSilver = new Color(0.86f, 0.90f, 0.96f, 1f);
        Color colBronze = new Color(0.92f, 0.64f, 0.38f, 1f);
        Color colIvory = new Color(0.98f, 0.95f, 0.88f, 1f);
        Color colMuted = new Color(0.74f, 0.70f, 0.64f, 0.86f);

        for (int i = 0; i < dynamicRows.Count; i++)
        {
            var row = dynamicRows[i];
            bool active = i < visibleCount;
            if (row.Root.activeSelf != active) row.Root.SetActive(active);
            if (!active) continue;

            bool hasEntry = i < cachedLeaderboard.Count;
            Color rankCol = i == 0 ? colGold : (i == 1 ? colSilver : (i == 2 ? colBronze : colMuted));
            Color bgCol = i == 0
                ? new Color(1.00f, 0.90f, 0.65f, 1f)
                : (i == 1 ? new Color(0.90f, 0.94f, 1.00f, 1f)
                : (i == 2 ? new Color(0.96f, 0.84f, 0.74f, 1f)
                : (i % 2 == 0 ? Color.white : new Color(0.88f, 0.85f, 0.82f, 1f))));

            row.BgImage.color = bgCol;
            row.RankText.text = $"#{i + 1}";
            row.RankText.color = rankCol;
            row.NameText.text = hasEntry ? cachedLeaderboard[i].name : "---";
            row.NameText.color = hasEntry ? (i == 0 ? colGold : colIvory) : colMuted;
            row.ScoreText.text = hasEntry ? cachedLeaderboard[i].score.ToString("N0") : "0";
            row.ScoreText.color = hasEntry ? (i == 0 ? colGold : colIvory) : colMuted;
        }
    }

    private RowWidgets CreateDynamicRow(int index)
    {
        var theme = MedievalUITheme.Load();
        var rowGo = new GameObject($"Row_{index + 1}");
        rowGo.transform.SetParent(scrollContentContainer, false);
        var rRt = rowGo.AddComponent<RectTransform>();
        rRt.sizeDelta = new Vector2(800f, 56f);

        var le = rowGo.AddComponent<UnityEngine.UI.LayoutElement>();
        le.preferredWidth = 800f;
        le.preferredHeight = 56f;
        le.minHeight = 56f;

        var bg = rowGo.AddComponent<Image>();
        Sprite sp = (theme != null && theme.ribbonBanner != null) ? theme.ribbonBanner : rowBgSprite;
        MedievalUITheme.ApplySliced(bg, sp, Color.white, 0.35f);
        bg.raycastTarget = false;

        TMP_Text MakeText(string n, TextAlignmentOptions align, float sz, TMP_FontAsset font, float left, float right, bool anchorRight)
        {
            var go = new GameObject(n);
            go.transform.SetParent(rowGo.transform, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = sz;
            t.alignment = align;
            t.fontStyle = FontStyles.Normal;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            if (anchorRight)
            {
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-right, 0f);
                rt.sizeDelta = new Vector2(left, 48f);
            }
            else
            {
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(left, 0f);
                rt.sizeDelta = new Vector2(right, 48f);
            }
            return t;
        }

        TMP_FontAsset rowFont = (theme != null && theme.fontTitle != null) ? theme.fontTitle : titleFontAsset;
        var rankTxt = MakeText($"Rank_{index + 1}", TextAlignmentOptions.Left, 21f, rowFont, 36f, 110f, false);
        var nameTxt = MakeText($"Name_{index + 1}", TextAlignmentOptions.Left, 22f, rowFont, 160f, 320f, false);
        nameTxt.characterSpacing = 2.0f;
        var scoreTxt = MakeText($"Score_{index + 1}", TextAlignmentOptions.Right, 23f, rowFont, 280f, 36f, true);

        return new RowWidgets
        {
            Root = rowGo,
            BgImage = bg,
            RankText = rankTxt,
            NameText = nameTxt,
            ScoreText = scoreTxt
        };
    }
}

[Serializable]
public class LeaderboardEntry
{
    public string name;
    public int score;

    public LeaderboardEntry(string name, int score)
    {
        this.name = name;
        this.score = score;
    }
}

[Serializable]
public class LeaderboardList
{
    public List<LeaderboardEntry> leaderboard;
}


