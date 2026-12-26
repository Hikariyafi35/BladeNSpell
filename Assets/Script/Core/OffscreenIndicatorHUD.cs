using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Responsive Screen-Space HUD providing:
/// 1. Off-screen directional indicators for Active Bosses (including Twin Evil Creatures Red & Blue!)
/// 2. Off-screen directional indicators for dropped HP Potions (important loot)
/// 3. Non-blocking Opening Controls Hint Toast at the start of an InGame run (auto-fades after 4.5s)
/// Zero per-frame allocations; adapts cleanly to 4:3, 16:10, 16:9, 21:9 Ultrawide, and small WebGL viewports.
/// </summary>
public class OffscreenIndicatorHUD : MonoBehaviour
{
    private class IndicatorWidget
    {
        public GameObject Root;
        public RectTransform Rect;
        public Image BgImage;
        public RectTransform ArrowRect;
        public Image ArrowImage;
        public TMP_Text LabelText;
        public int LastDistanceMeters = -1;
        public string LastTag = "";
    }

    private const int MaxBossIndicators = 3;
    private const int MaxLootIndicators = 3;

    private GameObject canvasGo;
    private RectTransform canvasRect;
    private Camera cachedCam;
    private Sprite arrowSprite;

    private readonly List<IndicatorWidget> bossWidgets = new List<IndicatorWidget>();
    private readonly List<IndicatorWidget> lootWidgets = new List<IndicatorWidget>();

    private CanvasGroup controlsToastGroup;
    private GameObject controlsToastGo;

    private void Start()
    {
        cachedCam = Camera.main;
        BuildArrowSprite();
        BuildCanvasAndWidgets();
        StartCoroutine(ControlsToastRoutine());
    }

    private void OnDestroy()
    {
        if (canvasGo != null) Destroy(canvasGo);
    }

    private void BuildArrowSprite()
    {
        // Crisp 24x24 pixel-art right-pointing triangle sprite
        const int sz = 24;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float ny = Mathf.Abs((y - (sz - 1) * 0.5f) / (sz * 0.48f));
                float nx = x / (float)(sz - 1);
                bool inside = nx >= 0.12f && ny <= (1f - nx) * 0.95f;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        arrowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
    }

    private void BuildCanvasAndWidgets()
    {
        canvasGo = new GameObject("OffscreenIndicatorCanvas");
        canvasGo.transform.SetParent(null, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasRect = canvasGo.GetComponent<RectTransform>();

        for (int i = 0; i < MaxBossIndicators; i++)
        {
            bossWidgets.Add(CreateWidget($"BossIndicator_{i}", new Vector2(114f, 42f), 17f));
        }

        for (int i = 0; i < MaxLootIndicators; i++)
        {
            lootWidgets.Add(CreateWidget($"LootIndicator_{i}", new Vector2(94f, 34f), 15f));
        }

        BuildControlsToast();
    }

    private IndicatorWidget CreateWidget(string name, Vector2 size, float fontSize)
    {
        var theme = MedievalUITheme.Load();
        var go = new GameObject(name);
        go.transform.SetParent(canvasGo.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;

        var bg = go.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bg, theme != null ? theme.ribbonBanner : null, Color.white, 0.45f);
        bg.raycastTarget = false;

        // Directional Arrow (orbits edge of pill toward target)
        var arrowGo = new GameObject("Arrow");
        arrowGo.transform.SetParent(go.transform, false);
        var aImg = arrowGo.AddComponent<Image>();
        aImg.sprite = arrowSprite;
        aImg.color = GameFeelManager.PaletteCrimson;
        aImg.raycastTarget = false;
        var aRt = aImg.rectTransform;
        aRt.anchorMin = new Vector2(0.5f, 0.5f);
        aRt.anchorMax = new Vector2(0.5f, 0.5f);
        aRt.sizeDelta = new Vector2(20f, 20f);

        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(txt, bold: true);
        txt.alignment = TextAlignmentOptions.Center;
        txt.fontSize = fontSize;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 10f;
        txt.fontSizeMax = fontSize;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.color = new Color(1f, 0.95f, 0.86f, 1f);
        txt.raycastTarget = false;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 0f);
        trt.offsetMax = new Vector2(-12f, 0f);

        go.SetActive(false);
        return new IndicatorWidget
        {
            Root = go,
            Rect = rt,
            BgImage = bg,
            ArrowRect = aRt,
            ArrowImage = aImg,
            LabelText = txt
        };
    }

    private void BuildControlsToast()
    {
        var theme = MedievalUITheme.Load();
        controlsToastGo = new GameObject("OpeningControlsToast");
        controlsToastGo.transform.SetParent(canvasGo.transform, false);

        // Fully responsive horizontal ribbon: scales cleanly with any aspect ratio without touching corner HUDs
        var rt = controlsToastGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.18f, 0f);
        rt.anchorMax = new Vector2(0.82f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 20f);
        rt.sizeDelta = new Vector2(0f, 48f);

        var bg = controlsToastGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bg, theme != null ? theme.ribbonBanner : null, Color.white, 0.36f);
        bg.raycastTarget = false;

        controlsToastGroup = controlsToastGo.AddComponent<CanvasGroup>();
        controlsToastGroup.alpha = 0f;
        controlsToastGroup.interactable = false;
        controlsToastGroup.blocksRaycasts = false;

        var txtGo = new GameObject("ToastText");
        txtGo.transform.SetParent(controlsToastGo.transform, false);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        MedievalUITheme.ApplyFont(txt, bold: true);
        txt.text = "WASD: Move  •  LMB / Space: Slash  •  RMB: Arrow  •  Hit Chests for Loot  •  ESC: Pause";
        txt.alignment = TextAlignmentOptions.Center;
        txt.fontSize = 16f;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 10f;
        txt.fontSizeMax = 16f;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Ellipsis;
        txt.color = new Color(1f, 0.94f, 0.80f, 1f);
        txt.raycastTarget = false;
        var trt = txt.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(44f, 4f);
        trt.offsetMax = new Vector2(-44f, -4f);
    }

    private IEnumerator ControlsToastRoutine()
    {
        if (controlsToastGroup == null) yield break;

        // Fade in quickly
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            controlsToastGroup.alpha = Mathf.Clamp01(t / 0.35f);
            yield return null;
        }
        controlsToastGroup.alpha = 1f;

        // Hold for 4.5s
        yield return new WaitForSecondsRealtime(4.5f);

        // Fade out gently
        t = 0f;
        while (t < 0.8f)
        {
            t += Time.unscaledDeltaTime;
            controlsToastGroup.alpha = 1f - Mathf.Clamp01(t / 0.8f);
            yield return null;
        }

        if (controlsToastGo != null) controlsToastGo.SetActive(false);
    }

    private void LateUpdate()
    {
        if (cachedCam == null) cachedCam = Camera.main;
        if (cachedCam == null || canvasRect == null) return;

        bool hideAll = GameFeelManager.Instance != null && GameFeelManager.Instance.IsGameplayFrozen;
        if (hideAll)
        {
            HideWidgetList(bossWidgets, 0);
            HideWidgetList(lootWidgets, 0);
            return;
        }

        UpdateBossIndicators();
        UpdatePotionIndicators();
    }

    private void UpdateBossIndicators()
    {
        int used = 0;
        var gm = GamaManager.Instance;
        if (gm != null && gm.ActiveBossObjects != null)
        {
            var bosses = gm.ActiveBossObjects;
            for (int i = 0; i < bosses.Count && used < bossWidgets.Count; i++)
            {
                GameObject bossObj = bosses[i];
                if (bossObj == null || !bossObj.activeInHierarchy) continue;

                bool isBlue = bossObj.name.ToLowerInvariant().Contains("blue");
                Color col = isBlue ? GameFeelManager.PaletteArcaneCyan : GameFeelManager.PaletteCrimson;
                string tag = isBlue ? "BLUE" : "BOSS";

                if (TryPlaceIndicator(bossWidgets[used], bossObj.transform.position, tag, col, pulseSpeed: 5.5f))
                {
                    used++;
                }
            }
        }
        HideWidgetList(bossWidgets, used);
    }

    private void UpdatePotionIndicators()
    {
        int used = 0;

        // 1. Prioritize nearby unopened Treasure Chests so players love hunting them!
        var chests = TreasureChest.ActiveChests;
        for (int i = 0; i < chests.Count && used < lootWidgets.Count; i++)
        {
            var chest = chests[i];
            if (chest == null || !chest.IsAlive) continue;
            if (TryPlaceIndicator(lootWidgets[used], chest.transform.position, "CHEST", GameFeelManager.PaletteEmberGold, pulseSpeed: 4.2f))
            {
                used++;
            }
        }

        // 2. Special Pickups (Bomb, Magnet Potion, HP Potion)
        var potions = CollectGems.ActivePotions;
        for (int i = 0; i < potions.Count && used < lootWidgets.Count; i++)
        {
            var pot = potions[i];
            if (pot == null || !pot.gameObject.activeInHierarchy || pot.gemLoot == null) continue;

            string tag = "HP";
            Color col = GameFeelManager.PaletteEmerald;
            if (pot.gemLoot.specialEffect == LootEffectType.ArcaneBomb)
            {
                tag = "BOMB";
                col = new Color(1f, 0.56f, 0.16f, 1f);
            }
            else if (pot.gemLoot.specialEffect == LootEffectType.GemMagnet)
            {
                tag = "MAG";
                col = GameFeelManager.PaletteArcaneCyan;
            }

            if (TryPlaceIndicator(lootWidgets[used], pot.transform.position, tag, col, pulseSpeed: 3.5f))
            {
                used++;
            }
        }
        HideWidgetList(lootWidgets, used);
    }

    private bool TryPlaceIndicator(IndicatorWidget w, Vector3 worldPos, string tag, Color accentColor, float pulseSpeed)
    {
        Vector3 vp = cachedCam.WorldToViewportPoint(worldPos);
        if (vp.z < 0f)
        {
            vp.x = 1f - vp.x;
            vp.y = 1f - vp.y;
        }

        // If visible comfortably on screen, don't show edge indicator
        if (vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.05f && vp.y <= 0.94f)
        {
            return false;
        }

        Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();

        float halfW = canvasRect.rect.width * 0.5f;
        float halfH = canvasRect.rect.height * 0.5f;

        // Keep safe margins clear of Top HUD bar & Bottom HUD corners
        float marginX = Mathf.Max(82f, w.Rect.sizeDelta.x * 0.65f);
        float marginTop = 115f;
        float marginBottom = 110f;

        float maxX = Mathf.Max(60f, halfW - marginX);
        float maxTop = Mathf.Max(60f, halfH - marginTop);
        float maxBot = Mathf.Max(60f, halfH - marginBottom);

        float tx = Mathf.Abs(dir.x) > 0.0001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
        float ty = dir.y > 0.0001f ? maxTop / dir.y : (dir.y < -0.0001f ? maxBot / -dir.y : float.MaxValue);
        float scale = Mathf.Min(tx, ty);

        Vector2 pos = dir * scale;
        w.Rect.anchoredPosition = pos;

        // Rotate arrow toward target and offset outside the pill edge
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        w.ArrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        w.ArrowRect.anchoredPosition = new Vector2(
            dir.x * (w.Rect.sizeDelta.x * 0.5f + 12f),
            dir.y * (w.Rect.sizeDelta.y * 0.5f + 12f)
        );

        // Pulse scale gently
        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        w.Rect.localScale = Vector3.one * pulse;

        w.ArrowImage.color = accentColor;

        int meters = Mathf.RoundToInt(Vector2.Distance(cachedCam.transform.position, worldPos));
        if (meters != w.LastDistanceMeters || tag != w.LastTag)
        {
            w.LastDistanceMeters = meters;
            w.LastTag = tag;
            w.LabelText.text = $"{tag} {meters}m";
            w.LabelText.color = accentColor;
        }

        if (!w.Root.activeSelf) w.Root.SetActive(true);
        return true;
    }

    private static void HideWidgetList(List<IndicatorWidget> list, int fromIndex)
    {
        for (int i = fromIndex; i < list.Count; i++)
        {
            if (list[i].Root != null && list[i].Root.activeSelf)
            {
                list[i].Root.SetActive(false);
            }
        }
    }
}
