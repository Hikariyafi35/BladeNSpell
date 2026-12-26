using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Central ScriptableObject holding authentic pixel-art Medieval UI sprites from
/// Assets/Sprite/UI/Mediavel.png and Assets/Sprite/UI/dragonhpbar.png,
/// plus the MedievalSharp TMP font family.
/// Stored at Assets/Resources/MedievalUITheme.asset so every scene & runtime HUD
/// uses real pixel-art medieval frames, buttons, bars, circles, scrolls, and fonts.
/// </summary>
[CreateAssetMenu(fileName = "MedievalUITheme", menuName = "BladeNSpell/Medieval UI Theme")]
public class MedievalUITheme : ScriptableObject
{
    private static MedievalUITheme cached;

    [Header("Typography (MedievalSharp)")]
    public TMP_FontAsset fontTitle;      // MedievalSharp-Bold SDF
    public TMP_FontAsset fontBody;       // MedievalSharp-Book SDF

    [Header("Wooden Boards & Modals (Mediavel.png)")]
    public Sprite modalBoardRivets;      // Mediavel_404 (73x74 wooden board with 4 corner stones, 9-sliced)
    public Sprite modalBoardCrate;       // Mediavel_400 (70x56 crisp framed wooden panel, 9-sliced)
    public Sprite wideWoodBox;           // Mediavel_401 (70x45 wide wooden frame, 9-sliced)
    public Sprite hangingCardFrame;      // Mediavel_248 (73x94 hanging board with chains & rivets)
    public Sprite parchmentScrollWide;   // Mediavel_1229 (152x91 parchment scroll, 9-sliced)

    [Header("Buttons & HUD Ribbons (Mediavel.png)")]
    public Sprite buttonWoodDark;        // Mediavel_220 (92x29 dark wood button, 9-sliced)
    public Sprite buttonWoodWarm;        // Mediavel_221 (92x28 warm wood button, 9-sliced)
    public Sprite ribbonBanner;          // Mediavel_428 (174x26 hexagonal dark wood banner, 9-sliced)
    public Sprite squareSlotFrame;       // Mediavel_402 (48x41 square wooden slot, 9-sliced)
    public Sprite pauseIconButton;       // Wooden square pause || button from Mediavel.png

    [Header("Bars & Sliders (Mediavel.png & dragonhpbar.png)")]
    public Sprite playerHudFrame;        // Mediavel_72 (80x27 Hero Portrait + 3-bar wooden HUD frame)
    public Sprite playerPortrait;        // Soldier knight portrait sprite
    public Sprite barFrame;              // Mediavel_309 (63x14 dark pixel bar frame, 9-sliced)
    public Sprite barFillGreen;          // Mediavel_398 (48x8 green bar fill, 9-sliced)
    public Sprite barFillGold;           // Mediavel_392 (50x8 gold/amber bar fill, 9-sliced)
    public Sprite barFillRed;            // Mediavel_360 (50x8 crimson bar fill, 9-sliced)
    public Sprite sliderKnob;            // Mediavel_431 (18x18 round knob)
    public Sprite[] dragonHpFrames;      // dragonhpbar_0 (full) .. dragonhpbar_7 (empty)

    [Header("Pixel-Art Toggle Switch (Mediavel.png)")]
    public Sprite toggleTrackOff;        // Mediavel_1191 (32x15 dark espresso pill track)
    public Sprite toggleTrackOn;         // Mediavel_840 (32x15 warm gold/tan pill track)
    public Sprite toggleKnob;            // Mediavel_655 (12x12 warm peach/ivory pixel circle knob)

    [Header("Mobile Joystick & Round Buttons (Mediavel.png)")]
    public Sprite circleWoodLarge;       // Mediavel_403 (50x49 pixel-art wooden medallion)
    public Sprite circleWoodSmall;       // Mediavel_407 (26x26 small wooden knob)

    public static MedievalUITheme Load()
    {
        if (cached == null)
        {
            cached = Resources.Load<MedievalUITheme>("MedievalUITheme");
        }
        return cached;
    }

    public static void ApplyFont(TMP_Text text, bool bold = false)
    {
        if (text == null) return;
        var t = Load();
        if (t == null) return;
        TMP_FontAsset f = bold ? (t.fontTitle != null ? t.fontTitle : t.fontBody) : (t.fontBody != null ? t.fontBody : t.fontTitle);
        if (f != null) text.font = f;
    }

    public static void ApplySliced(Image img, Sprite sprite, Color tint, float ppuMultiplier = 0.25f)
    {
        if (img == null) return;
        if (sprite != null)
        {
            img.sprite = sprite;
            bool hasBorder = sprite.border.sqrMagnitude > 0.01f;
            img.type = hasBorder ? Image.Type.Sliced : Image.Type.Simple;
            if (hasBorder) img.pixelsPerUnitMultiplier = ppuMultiplier;
        }
        img.color = tint;
    }

    public Sprite GetDragonHpFrame(float normalizedFill)
    {
        if (dragonHpFrames == null || dragonHpFrames.Length == 0) return null;
        // dragonhpbar_0 = full (1.0), dragonhpbar_7 = empty (0.0)
        int maxIdx = dragonHpFrames.Length - 1;
        if (normalizedFill <= 0.001f) return dragonHpFrames[maxIdx];
        int idx = Mathf.Clamp(Mathf.RoundToInt((1f - Mathf.Clamp01(normalizedFill)) * (maxIdx - 1)), 0, maxIdx - 1);
        return dragonHpFrames[idx];
    }
}
