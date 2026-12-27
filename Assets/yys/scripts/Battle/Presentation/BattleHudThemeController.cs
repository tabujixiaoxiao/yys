// 在战斗界面应用血条、技能按钮和行动队列的视觉样式。
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattleHudThemeController : MonoBehaviour
{
    // 要应用战斗外观的场景名。
    const string BattleSceneName = "basic_scenes";

    // 主要调用：SceneManager.GetActiveScene()。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (SceneManager.GetActiveScene().name != BattleSceneName || FindObjectOfType<BattleHudThemeController>() != null)
        {
            return;
        }

        new GameObject(nameof(BattleHudThemeController)).AddComponent<BattleHudThemeController>();
    }

    IEnumerator Start()
    {
        yield return null;
        ApplyHealthBars();
        ApplySkillButtons();
        ApplyTurnQueue();
    }

    static void ApplyHealthBars()
    {
        // manager：当前要读取或修改的管理组件。
        Hp_manager manager = FindObjectOfType<Hp_manager>();
        if (manager == null || manager.shikimanagers == null) return;

        // i：遍历 manager.shikimanagers 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < manager.shikimanagers.Length; i++)
        {
            // unit：当前处理的战斗单位。
            Shikimanager unit = manager.shikimanagers[i];
            // slider：同步进度的滑动条组件。
            Slider slider = unit == null ? null : unit.curhp;
            if (slider == null) continue;

            // rect：用于定位和调整尺寸的矩形区域。
            RectTransform rect = slider.transform as RectTransform;
            if (rect != null) rect.sizeDelta = new Vector2(112f, 9f);

            // background：界面背景节点或图片。
            Image background = FindImage(slider.transform, "Background");
            if (background != null) background.color = new Color(0.1f, 0.08f, 0.07f, 0.92f);

            // fill：表示当前填充量的图形。
            Image fill = slider.fillRect == null ? null : slider.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                fill.color = unit.friend
                    ? new Color(0.27f, 0.62f, 0.55f, 1f)
                    : new Color(0.68f, 0.25f, 0.2f, 1f);
            }

            // outline：加强边缘辨识度的描边。
            Outline outline = slider.GetComponent<Outline>();
            if (outline == null) outline = slider.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(YysUiTheme.Gold.r, YysUiTheme.Gold.g, YysUiTheme.Gold.b, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;
        }
    }

    // 主要调用：YysUiThemeSettings.cs 中的 YysUiTheme.ApplyButton()。
    static void ApplySkillButtons()
    {
        // input：接收输入的控件。
        skills_active input = FindObjectOfType<skills_active>();
        if (input == null || input.skillHotspots == null) return;

        // i：遍历 input.skillHotspots 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < input.skillHotspots.Length; i++)
        {
            // hotspot：响应点击的区域。
            RectTransform hotspot = input.skillHotspots[i];
            if (hotspot == null) continue;

            // image：当前操作的图片组件。
            Image image = hotspot.GetComponent<Image>();
            if (image != null) image.color = Color.white;

            // outline：加强边缘辨识度的描边。
            Outline outline = hotspot.GetComponent<Outline>();
            if (outline == null) outline = hotspot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(YysUiTheme.Gold.r, YysUiTheme.Gold.g, YysUiTheme.Gold.b, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            // button：本轮创建或绑定的按钮。
            Button button = hotspot.GetComponent<Button>();
            if (button != null) YysUiTheme.ApplyButton(button, Color.white);
        }
    }

    static void ApplyTurnQueue()
    {
        // buttons：待处理的按钮集合。
        Button[] buttons = FindObjectsOfType<Button>(true);
        // i：遍历 buttons 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < buttons.Length; i++)
        {
            // button：本轮创建或绑定的按钮。
            Button button = buttons[i];
            if (button == null || !button.name.StartsWith("Button_turns")) continue;

            // image：当前操作的图片组件。
            Image image = button.GetComponent<Image>();
            if (image != null) image.color = new Color(0.97f, 0.94f, 0.84f, 0.9f);

            // outline：加强边缘辨识度的描边。
            Outline outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.14f, 0.11f, 0.82f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }

    static Image FindImage(Transform root, string childName)
    {
        // direct：直接查找得到的匹配项。
        Transform direct = root.Find(childName);
        if (direct != null) return direct.GetComponent<Image>();

        // images：要逐个处理的图片组件。
        Image[] images = root.GetComponentsInChildren<Image>(true);
        // i：遍历 images 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].name == childName) return images[i];
        }
        return null;
    }
}
