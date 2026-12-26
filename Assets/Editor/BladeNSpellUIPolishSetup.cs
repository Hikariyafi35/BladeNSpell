#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// BladeNSpell Authentic Pixel-Art Medieval UI Setup.
/// Uses 100% real pixel-art sprites from Assets/Sprite/UI/Mediavel.png and Assets/Sprite/UI/dragonhpbar.png
/// via Assets/Resources/MedievalUITheme.asset — ZERO flat boxes, ZERO Outline hacks, ZERO MediavelFree.png.
/// </summary>
public static class BladeNSpellUIPolishSetup
{
    private static readonly Color ColScrimDark = new Color(0.02f, 0.03f, 0.06f, 0.72f);
    private static readonly Color ColScrimCrimson = new Color(0.08f, 0.02f, 0.03f, 0.78f);
    private static readonly Color ColGold = new Color(1.00f, 0.88f, 0.48f, 1f);
    private static readonly Color ColIvory = new Color(1.00f, 0.96f, 0.86f, 1f);
    private static readonly Color ColWoodInk = new Color(0.18f, 0.08f, 0.03f, 1f);
    private static readonly Color ColWoodSub = new Color(0.28f, 0.13f, 0.05f, 1f);
    private static readonly Color ColWoodGreen = new Color(0.08f, 0.34f, 0.14f, 1f);
    private static readonly Color ColParchmentInk = new Color(0.20f, 0.10f, 0.04f, 1f);
    private static readonly Color ColParchmentSub = new Color(0.34f, 0.19f, 0.09f, 1f);
    private static readonly Color ColCrimsonBright = new Color(1.00f, 0.48f, 0.44f, 1f);

    private static MedievalUITheme theme;
    private static TMP_FontAsset fontTitle;
    private static TMP_FontAsset fontDisplay;
    private static TMP_FontAsset fontBody;
    private static Sprite spriteNewLogo;
    private static Sprite spriteBgSky;
    private static Sprite spriteBgGround;
    private static Sprite spriteSoldierDeath;
    private static Sprite spriteBombIcon;
    private static Sprite spriteTrashIcon;

    [MenuItem("BladeNSpell/Apply P1 UI Responsiveness & Medieval Redesign")]
    public static void ApplyAll()
    {
        LoadAssets();
        if (theme == null)
        {
            Debug.LogError("[BladeNSpellUIPolishSetup] Assets/Resources/MedievalUITheme.asset not found!");
            return;
        }

        string originalScene = EditorSceneManager.GetActiveScene().path;

        PolishMainMenuScene();
        PolishInGameScene();
        PolishClaimScoreScene();
        PolishLeaderboardScene();
        PolishLegacySubmitScoreeScene();

        if (!string.IsNullOrEmpty(originalScene))
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BladeNSpellUIPolishSetup] Authentic Mediavel.png & dragonhpbar.png pixel-art UI applied cleanly across all 5 scenes!");
    }

    private static void LoadAssets()
    {
        theme = AssetDatabase.LoadAssetAtPath<MedievalUITheme>("Assets/Resources/MedievalUITheme.asset");
        fontTitle = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MedievalSharp/MedievalSharp-Bold SDF.asset");
        fontBody = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MedievalSharp/MedievalSharp-Book SDF.asset");
        if (fontTitle == null) fontTitle = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Anton SDF.asset");
        if (fontBody == null) fontBody = fontTitle;
        fontDisplay = fontTitle;

        // Persist the MedievalSharp TMP font references & Mediavel.png HUD/Toggle sprites into MedievalUITheme.asset!
        if (theme != null)
        {
            theme.fontTitle = fontTitle;
            theme.fontBody = fontBody;

            // Load Mediavel_72 (Player Portrait + 3-bar HUD frame) & Toggle Switch sprites (Mediavel_1191 / 840 / 655)
            var allMed = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprite/UI/Mediavel.png");
            for (int i = 0; i < allMed.Length; i++)
            {
                if (allMed[i] is Sprite s)
                {
                    if (s.name == "Mediavel_72") theme.playerHudFrame = s;
                    else if (s.name == "Mediavel_1191") theme.toggleTrackOff = s;
                    else if (s.name == "Mediavel_840") theme.toggleTrackOn = s;
                    else if (s.name == "Mediavel_655") theme.toggleKnob = s;
                }
            }

            // Load Hero Knight Portrait sprite (first Soldier Idle frame)
            Sprite portrait = LoadFirstSubSprite("Assets/Sprite/Player/Melee/Right/Soldier-Idle.png");
            if (portrait == null) portrait = LoadFirstSubSprite("Assets/Sprite/Player/Soldier/Soldier/Soldier-Idle.png");
            if (portrait != null) theme.playerPortrait = portrait;

            EditorUtility.SetDirty(theme);
        }

        spriteNewLogo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/Main Menu/BladeNSpell_Logo.png");
        spriteBgSky = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/Main Menu/Background/1.png");
        spriteBgGround = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/Main Menu/Background/bg.png");
        spriteBombIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Asset 12.png");
        spriteTrashIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Asset 68.png");

        spriteSoldierDeath = LoadLastSubSprite("Assets/Sprite/Player/Melee/Left/Soldier-Death.png");
        if (spriteSoldierDeath == null) spriteSoldierDeath = LoadLastSubSprite("Assets/Sprite/Player/Soldier/Soldier/Soldier-Death.png");
    }

    private static Sprite LoadFirstSubSprite(string path)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite s) return s;
        }
        return null;
    }

    private static Sprite LoadLastSubSprite(string path)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        Sprite last = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite s) last = s;
        }
        return last;
    }

    #region 1. MainMenu.unity

    private static void PolishMainMenuScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        ConfigureScaler(canvas.gameObject, 0);

        Transform bg = canvas.transform.Find("BG");
        if (bg != null && bg is RectTransform bgRt)
        {
            StretchFull(bgRt);
            var img = bg.GetComponent<Image>();
            if (img != null) img.preserveAspect = false;
        }

        Transform logo = canvas.transform.Find("Image");
        if (logo != null && logo is RectTransform logoRt)
        {
            logoRt.anchorMin = new Vector2(0f, 1f);
            logoRt.anchorMax = new Vector2(0f, 1f);
            logoRt.pivot = new Vector2(0.5f, 0.5f);
            logoRt.anchoredPosition = new Vector2(360f, -224f);
            logoRt.sizeDelta = new Vector2(600f, 220f);
            logoRt.localScale = Vector3.one;
            var img = logo.GetComponent<Image>();
            if (img != null)
            {
                if (spriteNewLogo != null) img.sprite = spriteNewLogo;
                img.color = Color.white;
                img.preserveAspect = true;
            }
        }

        // Authentic carved Mediavel.png wooden buttons (removing any old Outline component!)
        StyleExistingMainMenuButton(canvas.transform.Find("Play"), new Vector2(-190f, 110f), "PLAY", theme.buttonWoodWarm, Color.white);
        StyleExistingMainMenuButton(canvas.transform.Find("Leaderboard"), new Vector2(-190f, 14f), "LEADERBOARD", theme.buttonWoodDark, Color.white);
        StyleExistingMainMenuButton(canvas.transform.Find("Exit"), new Vector2(-190f, -82f), "EXIT", theme.buttonWoodDark, new Color(1f, 0.72f, 0.70f, 1f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void StyleExistingMainMenuButton(Transform btnTf, Vector2 anchoredPos, string label, Sprite woodSprite, Color tint)
    {
        if (btnTf == null) return;
        var rt = btnTf as RectTransform;
        if (rt != null)
        {
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(296f, 76f);
            rt.localScale = Vector3.one;
        }

        var oldOutline = btnTf.GetComponent<Outline>();
        if (oldOutline != null) Object.DestroyImmediate(oldOutline);

        var img = btnTf.GetComponent<Image>();
        if (img != null)
        {
            MedievalUITheme.ApplySliced(img, woodSprite, tint, 0.28f);
        }

        var txt = btnTf.GetComponentInChildren<TMP_Text>(true);
        if (txt != null)
        {
            var trt = txt.rectTransform;
            StretchFull(trt, 22f, 8f, 22f, 8f);
            trt.localScale = Vector3.one;
            txt.text = label;
            if (fontTitle != null) txt.font = fontTitle;
            txt.fontSize = 25f;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 17f;
            txt.fontSizeMax = 26f;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = ColIvory;
            txt.characterSpacing = 1.5f;
        }
    }

    #endregion

    #region 2. InGame.unity

    private static void PolishInGameScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/InGame.unity", OpenSceneMode.Single);

        GameObject worldHp = FindRootOrChild(scene, "Canvas hp");
        if (worldHp != null)
        {
            var gr = worldHp.GetComponent<GraphicRaycaster>();
            if (gr != null) Object.DestroyImmediate(gr);
            // Hide legacy world-space player HP bar (replaced by authentic Mediavel_72 Hero Portrait HUD at Top-Left!)
            worldHp.SetActive(false);
        }

        GameObject legacyLvl = FindRootOrChild(scene, "LevelUp Canvas");
        if (legacyLvl != null) ConfigureScaler(legacyLvl, 150);

        PolishInGameExpBar(scene);
        PolishInGameBossBar(scene);
        PolishInGameScoreCanvas(scene);
        PolishInGameBombCd(scene);
        PolishInGamePauseCanvas(scene);
        PolishInGameDeathCanvas(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void PolishInGameExpBar(Scene scene)
    {
        GameObject expCanvas = FindRootOrChild(scene, "Canvas EXP bar");
        if (expCanvas == null) return;
        ConfigureScaler(expCanvas, 20);

        var gr = expCanvas.GetComponent<GraphicRaycaster>();
        if (gr != null) Object.DestroyImmediate(gr);

        Transform bgExp = expCanvas.transform.Find("Bg Exp");
        if (bgExp != null && bgExp is RectTransform bgRt)
        {
            var oldOut = bgExp.GetComponent<Outline>();
            if (oldOut != null) Object.DestroyImmediate(oldOut);

            bgRt.anchorMin = new Vector2(0.5f, 1f);
            bgRt.anchorMax = new Vector2(0.5f, 1f);
            bgRt.pivot = new Vector2(0.5f, 1f);
            bgRt.anchoredPosition = new Vector2(0f, -48f);
            bgRt.sizeDelta = new Vector2(580f, 26f);
            bgRt.localScale = Vector3.one;

            var bgImg = bgExp.GetComponent<Image>();
            if (bgImg != null)
            {
                MedievalUITheme.ApplySliced(bgImg, theme.barFrame, Color.white, 0.40f);
                bgImg.raycastTarget = false;
            }

            Transform colorExp = bgExp.Find("Color EXP");
            if (colorExp != null && colorExp is RectTransform fillRt)
            {
                StretchFull(fillRt, 8f, 5f, 8f, 5f);
                fillRt.localScale = Vector3.one;
                var fillImg = colorExp.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.sprite = theme.barFillGreen;
                    fillImg.type = Image.Type.Filled;
                    fillImg.fillMethod = Image.FillMethod.Horizontal;
                    fillImg.color = Color.white;
                    fillImg.raycastTarget = false;
                }
            }
        }

        Transform waveTf = expCanvas.transform.Find("Wave");
        if (waveTf != null && waveTf is RectTransform wrt)
        {
            wrt.anchorMin = new Vector2(0.5f, 1f);
            wrt.anchorMax = new Vector2(0.5f, 1f);
            wrt.pivot = new Vector2(1f, 1f);
            wrt.anchoredPosition = new Vector2(-4f, -12f);
            wrt.sizeDelta = new Vector2(120f, 34f);
            wrt.localScale = Vector3.one;
            var wt = waveTf.GetComponent<TMP_Text>();
            if (wt != null)
            {
                wt.text = "WAVE";
                if (fontTitle != null) wt.font = fontTitle;
                wt.fontSize = 22f;
                wt.alignment = TextAlignmentOptions.Right;
                wt.color = ColGold;
                wt.raycastTarget = false;
                AddTextShadow(wt.gameObject, 2f);
            }
        }

        Transform waveNumTf = expCanvas.transform.Find("wave number");
        if (waveNumTf != null && waveNumTf is RectTransform wnrt)
        {
            wnrt.anchorMin = new Vector2(0.5f, 1f);
            wnrt.anchorMax = new Vector2(0.5f, 1f);
            wnrt.pivot = new Vector2(0f, 1f);
            wnrt.anchoredPosition = new Vector2(8f, -12f);
            wnrt.sizeDelta = new Vector2(120f, 34f);
            wnrt.localScale = Vector3.one;
            var wnt = waveNumTf.GetComponent<TMP_Text>();
            if (wnt != null)
            {
                if (fontTitle != null) wnt.font = fontTitle;
                wnt.fontSize = 22f;
                wnt.alignment = TextAlignmentOptions.Left;
                wnt.color = ColIvory;
                wnt.raycastTarget = false;
                AddTextShadow(wnt.gameObject, 2f);
            }
        }
    }

    private static void PolishInGameBossBar(Scene scene)
    {
        GameObject bossCanvas = FindRootOrChild(scene, "Canvas HP boss");
        if (bossCanvas == null) return;
        ConfigureScaler(bossCanvas, 25);

        var gr = bossCanvas.GetComponent<GraphicRaycaster>();
        if (gr != null) Object.DestroyImmediate(gr);

        // Authentic Pixel-Art Dragon Boss HP Bar (9-sliced horizontally so dragon head stays crisp while HP bar stretches wide!)
        Transform bgHp = bossCanvas.transform.Find("Bg HP bar");
        if (bgHp != null && bgHp is RectTransform bgRt)
        {
            var oldOut = bgHp.GetComponent<Outline>();
            if (oldOut != null) Object.DestroyImmediate(oldOut);

            bgRt.anchorMin = new Vector2(0.5f, 1f);
            bgRt.anchorMax = new Vector2(0.5f, 1f);
            bgRt.pivot = new Vector2(0.5f, 1f);
            bgRt.anchoredPosition = new Vector2(-12f, -20f);
            // dragonhpbar_7 is 107x29 with border(28,0,12,0). At ppuMult=0.22 (4.54x scale), height=132px & width stretches cleanly to 820px!
            bgRt.sizeDelta = new Vector2(820f, 132f);
            bgRt.localScale = Vector3.one;

            var bgImg = bgHp.GetComponent<Image>();
            if (bgImg != null)
            {
                Sprite dragonEmpty = (theme.dragonHpFrames != null && theme.dragonHpFrames.Length >= 8) ? theme.dragonHpFrames[7] : theme.barFrame;
                MedievalUITheme.ApplySliced(bgImg, dragonEmpty, Color.white, 0.22f);
                bgImg.preserveAspect = false;
                bgImg.raycastTarget = false;
            }

            // Smooth Crimson pixel HP fill aligned right inside the stretched black cavity of dragonhpbar_7!
            Transform colorHp = bgHp.Find("Color HP boss");
            if (colorHp != null && colorHp is RectTransform fillRt)
            {
                fillRt.anchorMin = new Vector2(0f, 0.21f);
                fillRt.anchorMax = new Vector2(1f, 0.49f);
                fillRt.pivot = new Vector2(0f, 0.5f);
                fillRt.offsetMin = new Vector2(100f, 0f);
                fillRt.offsetMax = new Vector2(-34f, 0f);
                fillRt.localScale = Vector3.one;

                var fillImg = colorHp.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.sprite = theme.barFillRed;
                    fillImg.type = Image.Type.Filled;
                    fillImg.fillMethod = Image.FillMethod.Horizontal;
                    fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                    fillImg.color = Color.white;
                    fillImg.raycastTarget = false;
                }
            }
        }

        Transform nameTf = bossCanvas.transform.Find("BossNameText");
        if (nameTf != null && nameTf is RectTransform nrt)
        {
            nrt.anchorMin = new Vector2(0.5f, 1f);
            nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.anchoredPosition = new Vector2(36f, -30f);
            nrt.sizeDelta = new Vector2(620f, 34f);
            nrt.localScale = Vector3.one;
            var nt = nameTf.GetComponent<TMP_Text>();
            if (nt != null)
            {
                if (fontTitle != null) nt.font = fontTitle;
                nt.fontSize = 24f;
                nt.enableAutoSizing = true;
                nt.fontSizeMin = 16f;
                nt.fontSizeMax = 24f;
                nt.alignment = TextAlignmentOptions.Center;
                nt.color = ColGold;
                nt.raycastTarget = false;
                AddTextShadow(nt.gameObject, 2f);
            }
        }

        Transform oldSub = bossCanvas.transform.Find("BossDuoStatusText");
        if (oldSub != null) Object.DestroyImmediate(oldSub.gameObject);

        var subGo = new GameObject("BossDuoStatusText");
        subGo.transform.SetParent(bossCanvas.transform, false);
        var subTxt = subGo.AddComponent<TextMeshProUGUI>();
        if (fontBody != null) subTxt.font = fontBody;
        subTxt.fontSize = 17f;
        subTxt.alignment = TextAlignmentOptions.Center;
        subTxt.color = ColIvory;
        subTxt.raycastTarget = false;
        AddTextShadow(subGo, 2f);
        subTxt.text = "";
        var subRt = subTxt.rectTransform;
        subRt.anchorMin = new Vector2(0.5f, 1f);
        subRt.anchorMax = new Vector2(0.5f, 1f);
        subRt.pivot = new Vector2(0.5f, 1f);
        subRt.anchoredPosition = new Vector2(30f, -142f);
        subRt.sizeDelta = new Vector2(640f, 26f);
        subGo.SetActive(false);

        var gm = Object.FindFirstObjectByType<GamaManager>();
        if (gm != null)
        {
            gm.bossSubStatusText = subTxt;
            EditorUtility.SetDirty(gm);
        }
    }

    private static void PolishInGameScoreCanvas(Scene scene)
    {
        GameObject scoreCanvas = FindRootOrChild(scene, "Score Canvas");
        if (scoreCanvas == null) return;
        ConfigureScaler(scoreCanvas, 30);

        var gr = scoreCanvas.GetComponent<GraphicRaycaster>();
        if (gr != null) Object.DestroyImmediate(gr);

        Transform labelTf = scoreCanvas.transform.Find("score");
        Transform valueTf = scoreCanvas.transform.Find("point score");

        Transform pillTf = scoreCanvas.transform.Find("ScorePillBg");
        if (pillTf != null) Object.DestroyImmediate(pillTf.gameObject);

        var pillGo = new GameObject("ScorePillBg");
        pillGo.transform.SetParent(scoreCanvas.transform, false);
        pillGo.transform.SetAsFirstSibling();
        var prt = pillGo.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(1f, 1f);
        prt.anchorMax = new Vector2(1f, 1f);
        prt.pivot = new Vector2(1f, 1f);
        prt.anchoredPosition = new Vector2(-18f, -14f);
        prt.sizeDelta = new Vector2(306f, 52f);

        var pImg = pillGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(pImg, theme.ribbonBanner, Color.white, 0.35f);
        pImg.raycastTarget = false;

        if (labelTf != null && labelTf is RectTransform lrt)
        {
            lrt.anchorMin = new Vector2(1f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(1f, 1f);
            lrt.anchoredPosition = new Vector2(-194f, -14f);
            lrt.sizeDelta = new Vector2(92f, 52f);
            lrt.localScale = Vector3.one;
            var lt = labelTf.GetComponent<TMP_Text>();
            if (lt != null)
            {
                lt.text = "SCORE";
                if (fontTitle != null) lt.font = fontTitle;
                lt.fontSize = 19f;
                lt.alignment = TextAlignmentOptions.Left;
                lt.color = ColGold;
                lt.raycastTarget = false;
            }
        }

        if (valueTf != null && valueTf is RectTransform vrt)
        {
            vrt.anchorMin = new Vector2(1f, 1f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.pivot = new Vector2(1f, 1f);
            vrt.anchoredPosition = new Vector2(-54f, -14f);
            vrt.sizeDelta = new Vector2(142f, 52f);
            vrt.localScale = Vector3.one;
            var vt = valueTf.GetComponent<TMP_Text>();
            if (vt != null)
            {
                if (fontTitle != null) vt.font = fontTitle;
                vt.fontSize = 22f;
                vt.enableAutoSizing = true;
                vt.fontSizeMin = 14f;
                vt.fontSizeMax = 22f;
                vt.alignment = TextAlignmentOptions.Right;
                vt.color = ColIvory;
                vt.raycastTarget = false;
            }
        }
    }

    private static void PolishInGameBombCd(Scene scene)
    {
        GameObject bombCanvas = FindRootOrChild(scene, "Bomb CD");
        if (bombCanvas == null) return;
        ConfigureScaler(bombCanvas, 35);
        // Bomb is now a world pickup item (dropped by enemies & Treasure Chests!) — hide legacy F-key CD HUD cleanly
        bombCanvas.SetActive(false);

        var gr = bombCanvas.GetComponent<GraphicRaycaster>();
        if (gr != null) Object.DestroyImmediate(gr);

        Vector2 anchor = new Vector2(1f, 0f);
        Vector2 pos = new Vector2(-28f, 34f);
        Vector2 sz = new Vector2(94f, 94f);

        Transform bg = bombCanvas.transform.Find("BG");
        if (bg != null && bg is RectTransform rt)
        {
            var oldOut = bg.GetComponent<Outline>();
            if (oldOut != null) Object.DestroyImmediate(oldOut);

            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = sz; rt.localScale = Vector3.one;
            var img = bg.GetComponent<Image>();
            if (img != null)
            {
                MedievalUITheme.ApplySliced(img, theme.squareSlotFrame, Color.white, 0.35f);
                img.raycastTarget = false;
            }
        }

        Transform cd = bombCanvas.transform.Find("CD");
        if (cd != null && cd is RectTransform crt)
        {
            crt.anchorMin = anchor; crt.anchorMax = anchor; crt.pivot = anchor;
            crt.anchoredPosition = new Vector2(pos.x - 10f, pos.y + 10f);
            crt.sizeDelta = new Vector2(74f, 74f);
            crt.localScale = Vector3.one;
            var img = cd.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = theme.barFillGold;
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Vertical;
                img.fillOrigin = (int)Image.OriginVertical.Bottom;
                img.color = new Color(0.28f, 0.80f, 1f, 0.48f);
                img.raycastTarget = false;
            }
        }

        Transform icon = bombCanvas.transform.Find("BG (1)");
        if (icon != null && icon is RectTransform irt)
        {
            irt.anchorMin = anchor; irt.anchorMax = anchor; irt.pivot = anchor;
            irt.anchoredPosition = new Vector2(pos.x - 18f, pos.y + 18f);
            irt.sizeDelta = new Vector2(58f, 58f);
            irt.localScale = Vector3.one;
            var img = icon.GetComponent<Image>();
            if (img != null)
            {
                if (spriteBombIcon != null) img.sprite = spriteBombIcon;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = ColIvory;
                img.raycastTarget = false;
            }
        }

        Transform oldBadge = bombCanvas.transform.Find("BombKeyBadge");
        if (oldBadge != null) Object.DestroyImmediate(oldBadge.gameObject);

        var badgeGo = new GameObject("BombKeyBadge");
        badgeGo.transform.SetParent(bombCanvas.transform, false);
        var brt = badgeGo.AddComponent<RectTransform>();
        brt.anchorMin = anchor; brt.anchorMax = anchor; brt.pivot = anchor;
        brt.anchoredPosition = new Vector2(pos.x - 24f, pos.y - 14f);
        brt.sizeDelta = new Vector2(46f, 28f);
        var bImg = badgeGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bImg, theme.squareSlotFrame, Color.white, 0.65f);
        bImg.raycastTarget = false;

        var bTxt = CreateTMP(badgeGo.transform, "KeyLabel", "F", fontTitle, 16f, ColGold, TextAlignmentOptions.Center);
        StretchFull(bTxt.rectTransform);
    }

    private static void PolishInGamePauseCanvas(Scene scene)
    {
        GameObject pauseCanvas = FindRootOrChild(scene, "Pause");
        if (pauseCanvas == null) return;
        ConfigureScaler(pauseCanvas, 120);

        PauseGame pauseCtrl = Object.FindFirstObjectByType<PauseGame>();
        ClearChildren(pauseCanvas.transform);

        CreateImage(pauseCanvas.transform, "BackdropScrim", null, ColScrimDark, stretch: true);

        // Authentic Mediavel.png Stone-Riveted Wooden Modal Board!
        var panel = CreateWoodBoard(pauseCanvas.transform, "PauseModal", new Vector2(760f, 720f), theme.modalBoardRivets, 0.22f);

        CreateHeaderRibbon(panel.transform, "TitleRibbon", "GAME PAUSED", new Vector2(440f, 58f), -44f, ColGold, 28f);

        // Clean Dark-Stained Wooden Inset Tray behind all settings rows (zero noisy wood stripes behind text!)
        var settingsTray = CreateDarkWoodTray(panel.transform, "SettingsInsetTray", new Vector2(640f, 212f), -122f);

        // Authentic Pixel-Art Sliders (Mediavel_309 + Mediavel_392 + Mediavel_431)
        CreateVolumeSliderRow(settingsTray.transform, "MusicSliderRow", "MUSIC VOLUME", new Vector2(0f, -20f), out Slider mSlider, out TMP_Text mVal);
        CreateVolumeSliderRow(settingsTray.transform, "SfxSliderRow", "SFX VOLUME", new Vector2(0f, -82f), out Slider sSlider, out TMP_Text sVal);

        // Mobile Joystick Pixel-Art Toggle Switch Row inside Dark-Stained Wooden Inset Tray
        var touchRow = new GameObject("TouchControlsToggleRow");
        touchRow.transform.SetParent(settingsTray.transform, false);
        AnchorTop(touchRow.AddComponent<RectTransform>(), 0f, -146f, 580f, 48f);

        var touchRowLbl = CreateTMP(touchRow.transform, "Label", "MOBILE JOYSTICK", fontTitle, 18f, ColIvory, TextAlignmentOptions.Left);
        SetLeftBox(touchRowLbl.rectTransform, 0f, 240f, 44f);

        var touchStateLbl = CreateTMP(touchRow.transform, "StateValue", "OFF", fontTitle, 18f, ColGold, TextAlignmentOptions.Right);
        SetRightBox(touchStateLbl.rectTransform, 0f, 72f, 44f);

        var touchSwitch = MedievalToggleSwitch.Create(touchRow.transform, "PauseJoystickToggle", new Vector2(82f, 38f), touchStateLbl);
        var tswRt = touchSwitch.GetComponent<RectTransform>();
        tswRt.anchorMin = new Vector2(1f, 0.5f);
        tswRt.anchorMax = new Vector2(1f, 0.5f);
        tswRt.pivot = new Vector2(1f, 0.5f);
        tswRt.anchoredPosition = new Vector2(-88f, 0f);

        var pauseMenuUI = pauseCanvas.GetComponent<PauseMenuUI>() ?? pauseCanvas.AddComponent<PauseMenuUI>();
        pauseMenuUI.BindControls(mSlider, sSlider, mVal, sVal, touchSwitch, touchStateLbl);

        // Wooden Buttons Stack
        var btnContainer = new GameObject("ButtonsStack");
        btnContainer.transform.SetParent(panel.transform, false);
        var bcRt = btnContainer.AddComponent<RectTransform>();
        AnchorTop(bcRt, 0f, -356f, 420f, 218f);
        var vlg = btnContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        var resumeBtn = CreateWoodButton(btnContainer.transform, "ResumeBtn", "RESUME", new Vector2(340f, 58f), theme.buttonWoodWarm, Color.white);
        var restartBtn = CreateWoodButton(btnContainer.transform, "RestartBtn", "RESTART RUN", new Vector2(340f, 58f), theme.buttonWoodDark, Color.white);
        var quitBtn = CreateWoodButton(btnContainer.transform, "MainMenuBtn", "MAIN MENU", new Vector2(340f, 58f), theme.buttonWoodDark, new Color(0.88f, 0.56f, 0.52f, 1f));

        if (pauseCtrl != null)
        {
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseCtrl.ResumeGame);
            UnityEventTools.AddPersistentListener(restartBtn.onClick, pauseCtrl.RestartGame);
            UnityEventTools.AddPersistentListener(quitBtn.onClick, pauseCtrl.QuitGame);
            pauseCtrl.pauseCanvas = pauseCanvas;
            EditorUtility.SetDirty(pauseCtrl);
        }

        // Authentic Mediavel.png Ribbon Controls Strip
        var ctrlStrip = CreateWoodBoard(panel.transform, "ControlsStrip", new Vector2(656f, 48f), theme.ribbonBanner, 0.36f);
        var csRt = ctrlStrip.GetComponent<RectTransform>();
        csRt.anchorMin = new Vector2(0.5f, 0f);
        csRt.anchorMax = new Vector2(0.5f, 0f);
        csRt.pivot = new Vector2(0.5f, 0f);
        csRt.anchoredPosition = new Vector2(0f, 46f);

        var ctrlTxt = CreateTMP(ctrlStrip.transform, "ControlsText", "WASD: Move  •  LMB/Space: Slash  •  RMB: Arrow  •  Hit Chests for Loot  •  ESC: Resume", fontBody, 14f, ColIvory, TextAlignmentOptions.Center);
        ctrlTxt.enableAutoSizing = true;
        ctrlTxt.fontSizeMin = 10f;
        ctrlTxt.fontSizeMax = 14f;
        ctrlTxt.textWrappingMode = TextWrappingModes.NoWrap;
        StretchFull(ctrlTxt.rectTransform, 34f, 4f, 34f, 4f);

        pauseCanvas.SetActive(false);
    }

    private static void PolishInGameDeathCanvas(Scene scene)
    {
        GameObject deathCanvas = FindRootOrChild(scene, "deathCanvas");
        if (deathCanvas == null) return;
        ConfigureScaler(deathCanvas, 180);

        MainMenu mainMenuCtrl = Object.FindFirstObjectByType<MainMenu>();
        ClearChildren(deathCanvas.transform);

        CreateImage(deathCanvas.transform, "BackdropScrim", null, ColScrimCrimson, stretch: true);

        // Authentic Mediavel.png Wooden Modal Board
        var panel = CreateWoodBoard(deathCanvas.transform, "GameOverModal", new Vector2(880f, 650f), theme.modalBoardRivets, 0.22f);

        if (spriteSoldierDeath != null)
        {
            var portrait = CreateImage(panel.transform, "FallenHeroSprite", spriteSoldierDeath, Color.white, stretch: false);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            AnchorTop(portrait.rectTransform, 0f, 76f, 350f, 350f);
        }

        CreateHeaderRibbon(panel.transform, "TitleRibbon", "YOU DIED", new Vector2(420f, 64f), -162f, ColCrimsonBright, 34f);

        // Authentic Pixel-Art Parchment Scroll for Run Summary (ppuMult=0.85 keeps rolled edges crisp & flat center generous!)
        var summaryScroll = CreateWoodBoard(panel.transform, "RunSummaryBox", new Vector2(720f, 174f), theme.parchmentScrollWide, 0.85f);
        AnchorTop(summaryScroll.GetComponent<RectTransform>(), 0f, -244f, 720f, 174f);

        var scoreTxt = CreateTMP(summaryScroll.transform, "FinalScoreText", "FINAL SCORE:  0", fontTitle, 34f, ColParchmentInk, TextAlignmentOptions.Center);
        AnchorTop(scoreTxt.rectTransform, 0f, -44f, 620f, 46f);

        var statsTxt = CreateTMP(summaryScroll.transform, "StatsSummaryText", "WAVE 1   •   LEVEL 1   •   KILLS 0   •   TIME 00:00", fontBody, 18f, ColParchmentSub, TextAlignmentOptions.Center);
        statsTxt.enableAutoSizing = true;
        statsTxt.fontSizeMin = 13f;
        statsTxt.fontSizeMax = 18f;
        statsTxt.textWrappingMode = TextWrappingModes.NoWrap;
        AnchorTop(statsTxt.rectTransform, 0f, -100f, 620f, 32f);

        var goUI = deathCanvas.GetComponent<GameOverUI>() ?? deathCanvas.AddComponent<GameOverUI>();
        goUI.BindTexts(scoreTxt, statsTxt);

        var rowGo = new GameObject("ButtonsRow");
        rowGo.transform.SetParent(panel.transform, false);
        var rRt = rowGo.AddComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.5f, 0f);
        rRt.anchorMax = new Vector2(0.5f, 0f);
        rRt.pivot = new Vector2(0.5f, 0f);
        rRt.anchoredPosition = new Vector2(0f, 60f);
        rRt.sizeDelta = new Vector2(760f, 70f);

        var hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        var restartBtn = CreateWoodButton(rowGo.transform, "Restart", "RESTART", new Vector2(226f, 66f), theme.buttonWoodWarm, Color.white);
        var claimBtn = CreateWoodButton(rowGo.transform, "ClaimScore", "CLAIM SCORE", new Vector2(246f, 66f), theme.buttonWoodWarm, new Color(1f, 0.94f, 0.78f, 1f));
        var quitBtn = CreateWoodButton(rowGo.transform, "MainMenu", "MAIN MENU", new Vector2(226f, 66f), theme.buttonWoodDark, Color.white);

        if (mainMenuCtrl != null)
        {
            UnityEventTools.AddStringPersistentListener(restartBtn.onClick, mainMenuCtrl.PlayGame, "InGame");
            UnityEventTools.AddStringPersistentListener(claimBtn.onClick, mainMenuCtrl.ClaimScore, "ClaimScore");
            UnityEventTools.AddStringPersistentListener(quitBtn.onClick, mainMenuCtrl.ExitMainMenu, "MainMenu");
        }

        deathCanvas.SetActive(false);
    }

    #endregion

    #region 3. ClaimScore.unity

    private static void PolishClaimScoreScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ClaimScore.unity", OpenSceneMode.Single);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var claimCtrl = Object.FindFirstObjectByType<ClaimScore>();
        if (canvas == null) return;

        ConfigureScaler(canvas.gameObject, 0);

        var mainMenuCtrl = Object.FindFirstObjectByType<MainMenu>();
        if (mainMenuCtrl == null || mainMenuCtrl.transform.IsChildOf(canvas.transform))
        {
            var cam = Camera.main;
            if (cam != null) mainMenuCtrl = cam.gameObject.GetComponent<MainMenu>() ?? cam.gameObject.AddComponent<MainMenu>();
        }

        ClearChildren(canvas.transform);
        CreateMedievalSceneBackdrop(canvas.transform);

        // Authentic Mediavel.png Wooden Modal Board
        var panel = CreateWoodBoard(canvas.transform, "ClaimCard", new Vector2(780f, 600f), theme.modalBoardRivets, 0.22f);

        CreateHeaderRibbon(panel.transform, "TitleRibbon", "CLAIM YOUR GLORY", new Vector2(480f, 58f), -50f, ColGold, 28f);

        // Parchment Scroll Score Banner (ppuMult=0.85 keeps rolled edges crisp & center wide!)
        var scoreScroll = CreateWoodBoard(panel.transform, "ScoreBadge", new Vector2(480f, 144f), theme.parchmentScrollWide, 0.85f);
        AnchorTop(scoreScroll.GetComponent<RectTransform>(), 0f, -124f, 480f, 144f);

        var scoreCaption = CreateTMP(scoreScroll.transform, "ScoreCaption", "FINAL RUN SCORE", fontBody, 14f, ColParchmentSub, TextAlignmentOptions.Center);
        scoreCaption.characterSpacing = 2.5f;
        AnchorTop(scoreCaption.rectTransform, 0f, -32f, 380f, 22f);

        var scoreTxt = CreateTMP(scoreScroll.transform, "CurrentScoreText", "0", fontTitle, 38f, ColParchmentInk, TextAlignmentOptions.Center);
        AnchorTop(scoreTxt.rectTransform, 0f, -56f, 400f, 52f);

        // Clean Dark-Stained Wooden Prompt Plaque so instructions pop crisply off the wood planks!
        var promptTray = CreateDarkWoodTray(panel.transform, "PromptTray", new Vector2(460f, 36f), -278f);
        var prompt = CreateTMP(promptTray.transform, "Prompt", "ENTER YOUR 3-LETTER HERO INITIALS", fontTitle, 15f, ColIvory, TextAlignmentOptions.Center);
        prompt.characterSpacing = 1.4f;
        StretchFull(prompt.rectTransform, 14f, 2f, 14f, 2f);

        // Dark Wood Ribbon Input Box (Mediavel_428)
        var inputField = CreateStyledInputField(panel.transform, "InputName", new Vector2(360f, 72f), new Vector2(0f, -324f));

        var errTxt = CreateTMP(panel.transform, "ErrorText", "", fontTitle, 17f, ColGold, TextAlignmentOptions.Center);
        AnchorTop(errTxt.rectTransform, 0f, -408f, 600f, 28f);
        AddTextShadow(errTxt.gameObject, 2f);

        var rowGo = new GameObject("ButtonsRow");
        rowGo.transform.SetParent(panel.transform, false);
        var rRt = rowGo.AddComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.5f, 0f);
        rRt.anchorMax = new Vector2(0.5f, 0f);
        rRt.pivot = new Vector2(0.5f, 0f);
        rRt.anchoredPosition = new Vector2(0f, 56f);
        rRt.sizeDelta = new Vector2(540f, 70f);

        var hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 26f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        var exitBtn = CreateWoodButton(rowGo.transform, "Exit", "MAIN MENU", new Vector2(236f, 66f), theme.buttonWoodDark, Color.white);
        var confirmBtn = CreateWoodButton(rowGo.transform, "Confirm", "CONFIRM", new Vector2(236f, 66f), theme.buttonWoodWarm, Color.white);

        if (mainMenuCtrl != null)
        {
            UnityEventTools.AddStringPersistentListener(exitBtn.onClick, mainMenuCtrl.ExitMainMenu, "MainMenu");
        }
        if (claimCtrl != null)
        {
            UnityEventTools.AddPersistentListener(confirmBtn.onClick, claimCtrl.OnConfirm);
            var so = new SerializedObject(claimCtrl);
            so.FindProperty("currentScoreText").objectReferenceValue = scoreTxt;
            so.FindProperty("nameInputField").objectReferenceValue = inputField;
            so.FindProperty("errorMessageText").objectReferenceValue = errTxt;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(claimCtrl);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    #endregion

    #region 4. Leaderboard.unity

    private static void PolishLeaderboardScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Leaderboard.unity", OpenSceneMode.Single);
        var mainCanvasGo = FindRootOrChild(scene, "Canvas");
        var confirmCanvasGo = FindRootOrChild(scene, "Confirm Reset Score");
        var mainMenuCtrl = Object.FindFirstObjectByType<MainMenu>();
        var resetUiCtrl = Object.FindFirstObjectByType<ResetLeaderboardUI>();
        var lbMgr = Object.FindFirstObjectByType<LeaderboardManager2>();

        if (mainCanvasGo == null) return;
        ConfigureScaler(mainCanvasGo, 0);

        ClearChildren(mainCanvasGo.transform);
        CreateMedievalSceneBackdrop(mainCanvasGo.transform);

        // Authentic Mediavel.png Wooden Hall of Fame Board!
        var panel = CreateWoodBoard(mainCanvasGo.transform, "HallOfFamePanel", new Vector2(980f, 840f), theme.modalBoardCrate, 0.22f);

        CreateHeaderRibbon(panel.transform, "TitleRibbon", "HALL OF FAME  •  TOP 100", new Vector2(580f, 60f), -34f, ColGold, 28f);

        // Dark-Wood Status Pill so LIVE status text is razor-sharp!
        var statusPill = CreateWoodBoard(panel.transform, "StatusPill", new Vector2(400f, 34f), theme.ribbonBanner, 0.45f);
        AnchorTop(statusPill.GetComponent<RectTransform>(), 0f, -104f, 400f, 34f);
        var statusTxt = CreateTMP(statusPill.transform, "LiveStatusText", "LIVE GLOBAL HALL OF FAME", fontTitle, 13f, new Color(0.56f, 1.00f, 0.66f, 1f), TextAlignmentOptions.Center);
        statusTxt.characterSpacing = 1.6f;
        StretchFull(statusTxt.rectTransform, 24f, 2f, 24f, 2f);

        // Clean Dark-Stained Wooden Table Header Bar (zero noisy wood stripes behind RANK / HERO / SCORE!)
        var headerGo = CreateDarkWoodTray(panel.transform, "TableHeader", new Vector2(860f, 38f), -148f);

        var hRank = CreateTMP(headerGo.transform, "HRank", "RANK", fontTitle, 16f, ColGold, TextAlignmentOptions.Left);
        SetLeftBox(hRank.rectTransform, 44f, 110f, 34f);
        var hHero = CreateTMP(headerGo.transform, "HHero", "HERO", fontTitle, 16f, ColGold, TextAlignmentOptions.Left);
        SetLeftBox(hHero.rectTransform, 168f, 300f, 34f);
        var hScore = CreateTMP(headerGo.transform, "HScore", "SCORE", fontTitle, 16f, ColGold, TextAlignmentOptions.Right);
        SetRightBox(hScore.rectTransform, -58f, 280f, 34f);

        // Scrollable Top-100 List
        var scrollGo = new GameObject("LeaderboardScrollView");
        scrollGo.transform.SetParent(panel.transform, false);
        var scrollRt = scrollGo.AddComponent<RectTransform>();
        AnchorTop(scrollRt, 0f, -194f, 860f, 492f);

        var scrollBg = scrollGo.AddComponent<Image>();
        scrollBg.color = new Color(0.10f, 0.05f, 0.02f, 0.45f);
        var scrollRect = scrollGo.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.scrollSensitivity = 36f;

        var viewportGo = new GameObject("Viewport");
        viewportGo.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewportGo.AddComponent<RectTransform>();
        StretchFull(vpRt, 8f, 8f, 34f, 8f);
        viewportGo.AddComponent<RectMask2D>();
        var vpImg = viewportGo.AddComponent<Image>();
        vpImg.color = new Color(1f, 1f, 1f, 0.001f);

        var contentGo = new GameObject("LeaderboardScrollContent");
        contentGo.transform.SetParent(viewportGo.transform, false);
        var contentRt = contentGo.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = Vector2.zero;

        var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(4, 4, 4, 8);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = contentGo.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Pixel-Art Vertical Scrollbar
        var sbGo = new GameObject("ScrollbarVertical");
        sbGo.transform.SetParent(scrollGo.transform, false);
        var sbRt = sbGo.AddComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(1f, 0f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(1f, 0.5f);
        sbRt.offsetMin = new Vector2(-20f, 8f);
        sbRt.offsetMax = new Vector2(-6f, -8f);
        var sbBg = sbGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(sbBg, theme.barFrame, Color.white, 0.5f);

        var sbSlideArea = new GameObject("Sliding Area");
        sbSlideArea.transform.SetParent(sbGo.transform, false);
        StretchFull(sbSlideArea.AddComponent<RectTransform>(), 3f, 3f, 3f, 3f);

        var sbHandle = new GameObject("Handle");
        sbHandle.transform.SetParent(sbSlideArea.transform, false);
        var sbHandleImg = sbHandle.AddComponent<Image>();
        MedievalUITheme.ApplySliced(sbHandleImg, theme.barFillGold, Color.white, 0.5f);
        StretchFull(sbHandleImg.rectTransform);

        var scrollbar = sbGo.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = sbHandleImg.rectTransform;
        scrollbar.targetGraphic = sbHandleImg;

        scrollRect.viewport = vpRt;
        scrollRect.content = contentRt;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbarSpacing = 8f;

        // Back Button (Mediavel.png wood button)
        var backBtn = CreateWoodButton(panel.transform, "BackToMenuBtn", "BACK TO MENU", new Vector2(280f, 64f), theme.buttonWoodWarm, Color.white);
        var bRt = backBtn.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0f);
        bRt.anchorMax = new Vector2(0.5f, 0f);
        bRt.pivot = new Vector2(0.5f, 0f);
        bRt.anchoredPosition = new Vector2(0f, 52f);
        if (mainMenuCtrl != null)
        {
            UnityEventTools.AddStringPersistentListener(backBtn.onClick, mainMenuCtrl.ExitMainMenu, "MainMenu");
        }

        // Reset Button (wooden square slot — hidden automatically in Live Global mode)
        var resetBtnGo = new GameObject("ResetScoreBtn");
        resetBtnGo.transform.SetParent(panel.transform, false);
        var resRt = resetBtnGo.AddComponent<RectTransform>();
        resRt.anchorMin = new Vector2(1f, 0f);
        resRt.anchorMax = new Vector2(1f, 0f);
        resRt.pivot = new Vector2(1f, 0f);
        resRt.anchoredPosition = new Vector2(-58f, 52f);
        resRt.sizeDelta = new Vector2(64f, 64f);
        var resBg = resetBtnGo.AddComponent<Image>();
        MedievalUITheme.ApplySliced(resBg, theme.squareSlotFrame, new Color(1f, 0.72f, 0.72f, 1f), 0.4f);
        var resBtn = resetBtnGo.AddComponent<Button>();
        resetBtnGo.AddComponent<UIButtonJuice>();
        if (spriteTrashIcon != null)
        {
            var iconImg = CreateImage(resetBtnGo.transform, "Icon", spriteTrashIcon, ColIvory, stretch: false);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            StretchFull(iconImg.rectTransform, 14f, 14f, 14f, 14f);
        }
        if (resetUiCtrl != null)
        {
            UnityEventTools.AddPersistentListener(resBtn.onClick, resetUiCtrl.ShowConfirmation);
        }

        if (lbMgr != null)
        {
            var so2 = new SerializedObject(lbMgr);
            so2.FindProperty("nameTexts").ClearArray();
            so2.FindProperty("scoreTexts").ClearArray();
            so2.FindProperty("scrollContentContainer").objectReferenceValue = contentRt;
            so2.FindProperty("titleFontAsset").objectReferenceValue = fontTitle;
            so2.FindProperty("scoreFontAsset").objectReferenceValue = fontTitle;
            so2.FindProperty("rowBgSprite").objectReferenceValue = theme.ribbonBanner;
            so2.FindProperty("statusText").objectReferenceValue = statusTxt;
            so2.FindProperty("resetButtonObject").objectReferenceValue = resetBtnGo;
            so2.FindProperty("enableLiveGlobalLeaderboard").boolValue = true;
            so2.FindProperty("firebaseDatabaseUrl").stringValue = LeaderboardManager2.DefaultFirebaseDatabaseUrl;
            so2.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lbMgr);
        }

        // Confirm Reset Modal (Mediavel.png stone-riveted wooden board)
        if (confirmCanvasGo != null)
        {
            ConfigureScaler(confirmCanvasGo, 20);
            ClearChildren(confirmCanvasGo.transform);

            CreateImage(confirmCanvasGo.transform, "BackdropScrim", null, ColScrimDark, stretch: true);
            var modal = CreateWoodBoard(confirmCanvasGo.transform, "ConfirmModal", new Vector2(660f, 360f), theme.modalBoardRivets, 0.22f);

            CreateHeaderRibbon(modal.transform, "TitleRibbon", "RESET LEADERBOARD?", new Vector2(460f, 54f), -48f, ColGold, 24f);

            var descTray = CreateDarkWoodTray(modal.transform, "DescTray", new Vector2(540f, 72f), -120f);
            var cDesc = CreateTMP(descTray.transform, "Desc", "This will erase saved local Hall of Fame scores.", fontTitle, 17f, ColIvory, TextAlignmentOptions.Center);
            StretchFull(cDesc.rectTransform, 18f, 6f, 18f, 6f);

            var cRow = new GameObject("ButtonsRow");
            cRow.transform.SetParent(modal.transform, false);
            var crRt = cRow.AddComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0.5f, 0f);
            crRt.anchorMax = new Vector2(0.5f, 0f);
            crRt.pivot = new Vector2(0.5f, 0f);
            crRt.anchoredPosition = new Vector2(0f, 52f);
            crRt.sizeDelta = new Vector2(520f, 66f);

            var chlg = cRow.AddComponent<HorizontalLayoutGroup>();
            chlg.spacing = 24f;
            chlg.childAlignment = TextAnchor.MiddleCenter;
            chlg.childControlWidth = false;
            chlg.childControlHeight = false;

            var noBtn = CreateWoodButton(cRow.transform, "NoBtn", "CANCEL", new Vector2(220f, 62f), theme.buttonWoodDark, Color.white);
            var yesBtn = CreateWoodButton(cRow.transform, "YesBtn", "YES, RESET", new Vector2(220f, 62f), theme.buttonWoodWarm, new Color(1f, 0.72f, 0.70f, 1f));

            if (resetUiCtrl != null)
            {
                UnityEventTools.AddPersistentListener(noBtn.onClick, resetUiCtrl.CancelReset);
                UnityEventTools.AddPersistentListener(yesBtn.onClick, resetUiCtrl.ConfirmReset);
                var rso = new SerializedObject(resetUiCtrl);
                rso.FindProperty("confirmResetCanvas").objectReferenceValue = confirmCanvasGo;
                rso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(resetUiCtrl);
            }

            confirmCanvasGo.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    #endregion

    #region 5. Legacy SubmitScoree.unity

    private static void PolishLegacySubmitScoreeScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SubmitScoree.unity", OpenSceneMode.Single);
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ConfigureScaler(canvas.gameObject, canvas.sortingOrder);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    #endregion

    #region Shared Authentic Mediavel.png Builders (Zero AI-Slop Flat Boxes!)

    private static void ConfigureScaler(GameObject canvasGo, int sortingOrder)
    {
        var canvas = canvasGo.GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            canvas.sortingOrder = sortingOrder;
        }
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }
    }

    private static void CreateMedievalSceneBackdrop(Transform canvasTransform)
    {
        if (spriteBgSky != null)
        {
            var sky = CreateImage(canvasTransform, "MedievalSkyBG", spriteBgSky, Color.white, stretch: true);
            sky.raycastTarget = false;
        }
        if (spriteBgGround != null)
        {
            var gnd = CreateImage(canvasTransform, "MedievalGroundBG", spriteBgGround, Color.white, stretch: true);
            gnd.raycastTarget = false;
        }
        var scrim = CreateImage(canvasTransform, "BackdropVignette", null, new Color(0.03f, 0.04f, 0.08f, 0.62f), stretch: true);
        scrim.raycastTarget = false;
    }

    private static GameObject CreateWoodBoard(Transform parent, string name, Vector2 size, Sprite sprite, float ppuMult = 0.25f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        MedievalUITheme.ApplySliced(img, sprite, Color.white, ppuMult);
        return go;
    }

    private static GameObject CreateDarkWoodTray(Transform parent, string name, Vector2 size, float topY)
    {
        var tray = new GameObject(name);
        tray.transform.SetParent(parent, false);
        var rt = tray.AddComponent<RectTransform>();
        AnchorTop(rt, 0f, topY, size.x, size.y);

        var img = tray.AddComponent<Image>();
        MedievalUITheme.ApplySliced(img, theme.wideWoodBox, new Color(0.32f, 0.21f, 0.15f, 0.96f), 0.32f);
        img.raycastTarget = false;
        return tray;
    }

    private static void AddTextShadow(GameObject go, float dist = 1.5f)
    {
        if (go == null) return;
        var sh = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
        sh.effectColor = new Color(0.08f, 0.03f, 0.01f, 0.94f);
        sh.effectDistance = new Vector2(dist, -dist);
    }

    private static GameObject CreateHeaderRibbon(Transform parent, string name, string title, Vector2 size, float topY, Color textColor, float fontSize)
    {
        var ribbon = CreateWoodBoard(parent, name, size, theme.ribbonBanner, 0.34f);
        AnchorTop(ribbon.GetComponent<RectTransform>(), 0f, topY, size.x, size.y);
        var rImg = ribbon.GetComponent<Image>();
        if (rImg != null) rImg.raycastTarget = false;

        var txt = CreateTMP(ribbon.transform, "Title", title, fontTitle, fontSize, textColor, TextAlignmentOptions.Center);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 16f;
        txt.fontSizeMax = fontSize;
        txt.characterSpacing = 2.0f;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.raycastTarget = false;
        StretchFull(txt.rectTransform, 36f, 4f, 36f, 4f);
        return ribbon;
    }

    private static Button CreateWoodButton(Transform parent, string name, string label, Vector2 size, Sprite woodSprite, Color tint)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        Color buttonTint = tint == Color.white ? new Color(0.84f, 0.76f, 0.68f, 1f) : tint;
        MedievalUITheme.ApplySliced(img, woodSprite, buttonTint, 0.28f);

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.14f, 1.10f, 0.98f, 1f);
        colors.pressedColor = new Color(0.80f, 0.76f, 0.72f, 1f);
        btn.colors = colors;

        go.AddComponent<UIButtonJuice>();

        var txt = CreateTMP(go.transform, "Label", label, fontTitle, 21f, ColIvory, TextAlignmentOptions.Center);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 14f;
        txt.fontSizeMax = 22f;
        txt.characterSpacing = 1.4f;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.raycastTarget = false;
        StretchFull(txt.rectTransform, 20f, 6f, 20f, 6f);
        var lblShadow = txt.gameObject.AddComponent<Shadow>();
        lblShadow.effectColor = new Color(0.14f, 0.06f, 0.02f, 0.90f);
        lblShadow.effectDistance = new Vector2(1.5f, -1.5f);

        return btn;
    }

    private static GameObject CreateVolumeSliderRow(Transform parent, string name, string label, Vector2 topPos, out Slider slider, out TMP_Text valText)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        var rRt = row.AddComponent<RectTransform>();
        AnchorTop(rRt, topPos.x, topPos.y, 580f, 48f);

        // Crisp warm ivory & gold text inside the dark-stained wooden inset tray (razor-sharp legibility!)
        var lbl = CreateTMP(row.transform, "Label", label, fontTitle, 18f, ColIvory, TextAlignmentOptions.Left);
        SetLeftBox(lbl.rectTransform, 0f, 185f, 44f);

        var sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(row.transform, false);
        var sRt = sliderGo.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0.5f);
        sRt.anchorMax = new Vector2(0f, 0.5f);
        sRt.pivot = new Vector2(0f, 0.5f);
        sRt.anchoredPosition = new Vector2(198f, 0f);
        sRt.sizeDelta = new Vector2(296f, 28f);

        var bgImg = CreateImage(sliderGo.transform, "Background", null, Color.white, stretch: true);
        MedievalUITheme.ApplySliced(bgImg, theme.barFrame, Color.white, 0.45f);

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        StretchFull(fillArea.AddComponent<RectTransform>(), 7f, 5f, 7f, 5f);
        var fillImg = CreateImage(fillArea.transform, "Fill", null, Color.white, stretch: true);
        MedievalUITheme.ApplySliced(fillImg, theme.barFillGold, Color.white, 0.45f);

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderGo.transform, false);
        StretchFull(handleArea.AddComponent<RectTransform>(), 10f, 0f, 10f, 0f);
        var handleImg = CreateImage(handleArea.transform, "Handle", theme.sliderKnob, Color.white, stretch: false);
        handleImg.preserveAspect = true;
        handleImg.rectTransform.sizeDelta = new Vector2(32f, 32f);

        slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = fillImg.rectTransform;
        slider.handleRect = handleImg.rectTransform;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        valText = CreateTMP(row.transform, "Value", "80%", fontTitle, 18f, ColGold, TextAlignmentOptions.Right);
        SetRightBox(valText.rectTransform, 0f, 72f, 44f);

        return row;
    }

    private static TMP_InputField CreateStyledInputField(Transform parent, string name, Vector2 size, Vector2 topPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        AnchorTop(rt, topPos.x, topPos.y, size.x, size.y);

        var bg = go.AddComponent<Image>();
        MedievalUITheme.ApplySliced(bg, theme.ribbonBanner, Color.white, 0.30f);

        var textArea = new GameObject("Text Area");
        textArea.transform.SetParent(go.transform, false);
        var taRt = textArea.AddComponent<RectTransform>();
        StretchFull(taRt, 34f, 8f, 34f, 8f);
        textArea.AddComponent<RectMask2D>();

        var placeholder = CreateTMP(textArea.transform, "Placeholder", "AAA", fontTitle, 30f, new Color(0.75f, 0.68f, 0.56f, 0.55f), TextAlignmentOptions.Center);
        placeholder.characterSpacing = 10f;
        StretchFull(placeholder.rectTransform);

        var text = CreateTMP(textArea.transform, "Text", "", fontTitle, 32f, ColGold, TextAlignmentOptions.Center);
        text.characterSpacing = 10f;
        StretchFull(text.rectTransform);

        var input = go.AddComponent<TMP_InputField>();
        input.textViewport = taRt;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.characterLimit = 3;
        input.contentType = TMP_InputField.ContentType.Alphanumeric;
        input.caretColor = ColGold;
        input.caretWidth = 3;

        return input;
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        if (sprite != null) img.sprite = sprite;
        img.color = color;
        if (stretch) StretchFull(img.rectTransform);
        return img;
    }

    private static TMP_Text CreateTMP(Transform parent, string name, string text, TMP_FontAsset font, float fontSize, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        return tmp;
    }

    private static void StretchFull(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void AnchorTop(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetLeftBox(RectTransform rt, float x, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void SetRightBox(RectTransform rt, float x, float w, float h)
    {
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    private static GameObject FindRootOrChild(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t.gameObject;
            }
        }
        return null;
    }

    #endregion
}
#endif
