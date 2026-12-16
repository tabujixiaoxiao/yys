// 根据目标场景准备或释放游戏数据，更新过场进度并切换场景。
using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class curvalue : MonoBehaviour
{
    public TMP_Text nowvalue;
    public Slider slider;
    public static float nowbar;
    public static string nextSceneName;

    bool gameDataReady;
    string loadError;

    // 根据目标场景决定是否等待游戏数据初始化；加载异常交给界面显示。
    // 涉及的调用：GameDataProvider.cs 中的 GameDataService.InitializeAsync()、GameDataProvider.cs 中的 GameDataService.Release()。
    async void Start()
    {
        ApplyVisualTheme();
        nowbar = 0f;
        if (slider != null) slider.value = 0f;

        try
        {
            if (RequiresGameData(nextSceneName))
            {
                await GameDataService.InitializeAsync();
                gameDataReady = GameDataService.IsReady;
            }
            else
            {
                GameDataService.Release();
                gameDataReady = true;
            }

            if (!gameDataReady) loadError = "游戏数据加载失败";
        }
        catch (Exception exception)
        {
            loadError = "游戏数据加载失败：" + exception.Message;
            Debug.LogError(loadError);
        }
    }

    // 更新进度文字和滑条，数据就绪且进度满足条件后加载目标场景。
    // 涉及的调用：SceneManager.LoadScene()。
    void Update()
    {
        if (slider == null || nowvalue == null) return;
        if (!string.IsNullOrEmpty(loadError))
        {
            nowvalue.text = loadError;
            return;
        }

        slider.value += 0.1f;
        slider.value = Mathf.Min(slider.value, gameDataReady ? 100f : 95f);
        nowbar = slider.value;
        nowvalue.text = GetTargetLabel(nextSceneName) + "  " + (int)nowbar + "%";

        if (gameDataReady && nowbar >= 100f && !string.IsNullOrEmpty(nextSceneName))
        {
            string targetScene = nextSceneName;
            nextSceneName = string.Empty;
            SceneManager.LoadScene(targetScene);
        }
    }

    void ApplyVisualTheme()
    {
        if (nowvalue != null)
        {
            if (YysUiTheme.Current != null && YysUiTheme.Current.tmpFont != null)
                nowvalue.font = YysUiTheme.Current.tmpFont;
            nowvalue.color = YysUiTheme.Ink;
            nowvalue.fontSize = 28f;
            nowvalue.fontStyle = FontStyles.Bold;
        }

        Transform canvas = transform.parent;
        if (canvas != null)
        {
            Transform backgroundTransform = canvas.Find("Background");
            Image background = backgroundTransform == null ? null : backgroundTransform.GetComponent<Image>();
            Sprite loadingBackground = Resources.Load<Sprite>("UI/loading_shrine_dawn");
            if (background != null && loadingBackground != null)
            {
                background.sprite = loadingBackground;
                background.color = Color.white;
                background.preserveAspect = false;
            }
        }

        if (slider == null) return;
        Image sliderBackground = slider.GetComponent<Image>();
        if (sliderBackground != null) sliderBackground.color = new Color(0.96f, 0.91f, 0.8f, 0.92f);
        if (slider.fillRect != null)
        {
            Image fill = slider.fillRect.GetComponent<Image>();
            if (fill != null) fill.color = YysUiTheme.Vermilion;
        }
        if (slider.handleRect != null) slider.handleRect.gameObject.SetActive(false);
    }

    static string GetTargetLabel(string sceneName)
    {
        switch (sceneName)
        {
            case "basic_scenes": return "正在进入战斗";
            case "team_select_scenes": return "正在准备队伍";
            case "Shikis": return "正在打开式神录";
            case "lingyin_scenes": return "正在整理灵印";
            case "map_scenes": return "正在前往地图";
            case "main_scenes": return "正在返回庭院";
            default: return "正在加载";
        }
    }

    // 编队、战斗、式神和灵印场景需要先准备游戏数据。
    static bool RequiresGameData(string sceneName)
    {
        return sceneName == "team_select_scenes" || sceneName == "basic_scenes" ||
            sceneName == "Shikis" || sceneName == "lingyin_scenes";
    }
}
