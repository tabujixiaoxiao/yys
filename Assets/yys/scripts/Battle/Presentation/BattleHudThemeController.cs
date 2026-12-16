// 在战斗界面应用血条、技能按钮和行动队列的视觉样式。
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattleHudThemeController : MonoBehaviour
{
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
        Hp_manager manager = FindObjectOfType<Hp_manager>();
        if (manager == null || manager.shikimanagers == null) return;

        for (int i = 0; i < manager.shikimanagers.Length; i++)
        {
            Shikimanager unit = manager.shikimanagers[i];
            Slider slider = unit == null ? null : unit.curhp;
            if (slider == null) continue;

            RectTransform rect = slider.transform as RectTransform;
            if (rect != null) rect.sizeDelta = new Vector2(112f, 9f);

            Image background = FindImage(slider.transform, "Background");
            if (background != null) background.color = new Color(0.1f, 0.08f, 0.07f, 0.92f);

            Image fill = slider.fillRect == null ? null : slider.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                fill.color = unit.friend
                    ? new Color(0.27f, 0.62f, 0.55f, 1f)
                    : new Color(0.68f, 0.25f, 0.2f, 1f);
            }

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
        skills_active input = FindObjectOfType<skills_active>();
        if (input == null || input.skillHotspots == null) return;

        for (int i = 0; i < input.skillHotspots.Length; i++)
        {
            RectTransform hotspot = input.skillHotspots[i];
            if (hotspot == null) continue;

            Image image = hotspot.GetComponent<Image>();
            if (image != null) image.color = Color.white;

            Outline outline = hotspot.GetComponent<Outline>();
            if (outline == null) outline = hotspot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(YysUiTheme.Gold.r, YysUiTheme.Gold.g, YysUiTheme.Gold.b, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            Button button = hotspot.GetComponent<Button>();
            if (button != null) YysUiTheme.ApplyButton(button, Color.white);
        }
    }

    static void ApplyTurnQueue()
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !button.name.StartsWith("Button_turns")) continue;

            Image image = button.GetComponent<Image>();
            if (image != null) image.color = new Color(0.97f, 0.94f, 0.84f, 0.9f);

            Outline outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.14f, 0.11f, 0.82f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }

    static Image FindImage(Transform root, string childName)
    {
        Transform direct = root.Find(childName);
        if (direct != null) return direct.GetComponent<Image>();

        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].name == childName) return images[i];
        }
        return null;
    }
}
