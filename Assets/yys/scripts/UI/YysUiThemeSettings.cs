// 集中保存界面主题数据，为动态按钮应用统一样式。
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "YysUiTheme", menuName = "YYS/UI Theme Settings")]
public sealed class YysUiThemeSettings : ScriptableObject
{
    // 创建 TextMeshPro 文字时使用的字体。
    [Header("Typography")]
    public TMP_FontAsset tmpFont;

    // 面板的纸张底色。
    [Header("Palette")]
    public Color paper = new Color(0.97f, 0.94f, 0.84f, 0.94f);
    // 深色文字使用的墨色。
    public Color ink = new Color(0.16f, 0.12f, 0.1f, 1f);
    // 主题中的朱红色。
    public Color vermilion = new Color(0.67f, 0.2f, 0.12f, 1f);
    // 主题中的金色强调色。
    public Color gold = new Color(0.78f, 0.58f, 0.25f, 1f);
    // 主题中的蓝灰色。
    public Color blueGray = new Color(0.28f, 0.4f, 0.42f, 1f);
    // 不可操作时使用的颜色。
    public Color disabled = new Color(0.48f, 0.46f, 0.42f, 0.72f);

    // 面板使用的背景图片。
    [Header("Optional Nine-slice Sprites")]
    public Sprite panelSprite;
    // 按钮使用的底图。
    public Sprite buttonSprite;
    // 圆形头像的边框图片。
    public Sprite roundFrameSprite;
    // 进度条使用的图片。
    public Sprite progressSprite;
}

public static class YysUiTheme
{
    // 从 Resources 加载主题的相对路径。
    const string ResourcePath = "UI/YysUiTheme";
    // 上次加载后保留的结果，供后续复用。
    static YysUiThemeSettings cached;

    // 界面获取当前主题的统一入口，优先复用已加载的设置。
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

    // 面板的纸张底色。
    public static Color Paper => Current == null ? new Color(0.97f, 0.94f, 0.84f, 0.94f) : Current.paper;
    // 深色文字使用的墨色。
    public static Color Ink => Current == null ? new Color(0.16f, 0.12f, 0.1f, 1f) : Current.ink;
    // 主题中的朱红色。
    public static Color Vermilion => Current == null ? new Color(0.67f, 0.2f, 0.12f, 1f) : Current.vermilion;
    // 玩家持有的金币数量。
    public static Color Gold => Current == null ? new Color(0.78f, 0.58f, 0.25f, 1f) : Current.gold;
    // 主题中的蓝灰色。
    public static Color BlueGray => Current == null ? new Color(0.28f, 0.4f, 0.42f, 1f) : Current.blueGray;

    public static void ApplyButton(Button button, Color baseColor)
    {
        if (button == null) return;
        // image：当前操作的图片组件。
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

        // colors：控件在不同交互状态下的配色。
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
