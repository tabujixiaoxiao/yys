// 根据目标场景准备或释放游戏数据，更新过场进度并切换场景。
using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class curvalue : MonoBehaviour
{
    // 显示加载目标与百分比的文本。
    public TMP_Text nowvalue;
    // 同步进度的滑动条组件。
    public Slider slider;
    // 当前过渡页显示的百分比。
    public static float nowbar;
    // 上一个页面留下的目的场景名，读取后清空。
    public static string nextSceneName;

    // 目标场景依赖的数据是否就绪。
    bool gameDataReady;
    // 加载失败时保留的错误信息。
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
        // exception：当前捕获的异常。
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

        // 【切场景的公共入口】上游按钮只负责指定目的地。这里每帧检查数据和进度，任一条件未满足就留在过渡页。
        // 先把目的地复制给局部变量再清空静态字段，这样本次仍能加载，下次进入过渡页也不会误用上一次的场景名。
        if (gameDataReady && nowbar >= 100f && !string.IsNullOrEmpty(nextSceneName))
        {
            // targetScene：清空静态字段前保留的目标场景名。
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

        // canvas：承载当前界面控件的画布。
        Transform canvas = transform.parent;
        if (canvas != null)
        {
            // backgroundTransform：控制背景位置和大小的节点。
            Transform backgroundTransform = canvas.Find("Background");
            // background：界面背景节点或图片。
            Image background = backgroundTransform == null ? null : backgroundTransform.GetComponent<Image>();
            // loadingBackground：加载页背景。
            Sprite loadingBackground = Resources.Load<Sprite>("UI/loading_shrine_dawn");
            if (background != null && loadingBackground != null)
            {
                background.sprite = loadingBackground;
                background.color = Color.white;
                background.preserveAspect = false;
            }
        }

        if (slider == null) return;
        // sliderBackground：进度条底图。
        Image sliderBackground = slider.GetComponent<Image>();
        if (sliderBackground != null) sliderBackground.color = new Color(0.96f, 0.91f, 0.8f, 0.92f);
        if (slider.fillRect != null)
        {
            // fill：表示当前填充量的图形。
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
