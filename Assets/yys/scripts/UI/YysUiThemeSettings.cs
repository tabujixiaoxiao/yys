// 集中保存界面主题数据，为动态按钮应用统一样式。
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "YysUiTheme", menuName = "YYS/UI Theme Settings")]
public sealed class YysUiThemeSettings : ScriptableObject
{
    [Header("Typography")]
    public TMP_FontAsset tmpFont;

    [Header("Palette")]
    public Color paper = new Color(0.97f, 0.94f, 0.84f, 0.94f);
    public Color ink = new Color(0.16f, 0.12f, 0.1f, 1f);
    public Color vermilion = new Color(0.67f, 0.2f, 0.12f, 1f);
    public Color gold = new Color(0.78f, 0.58f, 0.25f, 1f);
    public Color blueGray = new Color(0.28f, 0.4f, 0.42f, 1f);
    public Color disabled = new Color(0.48f, 0.46f, 0.42f, 0.72f);

    [Header("Optional Nine-slice Sprites")]
    public Sprite panelSprite;
    public Sprite buttonSprite;
    public Sprite roundFrameSprite;
    public Sprite progressSprite;
}

public static class YysUiTheme
{
    const string ResourcePath = "UI/YysUiTheme";
    static YysUiThemeSettings cached;

    public static YysUiThemeSettings Current
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<YysUiThemeSettings>(ResourcePath);
            }
            return cached;
        }
    }

    public static Color Paper => Current == null ? new Color(0.97f, 0.94f, 0.84f, 0.94f) : Current.paper;
    public static Color Ink => Current == null ? new Color(0.16f, 0.12f, 0.1f, 1f) : Current.ink;
    public static Color Vermilion => Current == null ? new Color(0.67f, 0.2f, 0.12f, 1f) : Current.vermilion;
    public static Color Gold => Current == null ? new Color(0.78f, 0.58f, 0.25f, 1f) : Current.gold;
    public static Color BlueGray => Current == null ? new Color(0.28f, 0.4f, 0.42f, 1f) : Current.blueGray;

    public static void ApplyButton(Button button, Color baseColor)
    {
        if (button == null) return;
        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.color = baseColor;
            if (Current != null && Current.buttonSprite != null)
            {
                image.sprite = Current.buttonSprite;
                image.type = Image.Type.Sliced;
            }
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f, 1f);
        colors.pressedColor = new Color(0.84f, 0.7f, 0.52f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = Current == null ? new Color(0.5f, 0.5f, 0.48f, 0.65f) : Current.disabled;
        colors.colorMultiplier = 1f;
        button.colors = colors;
    }
}
