// 读取按钮绑定的场景名，选择直接进入或经由过场加载。
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoadButton : MonoBehaviour
{
    // 按钮准备打开的场景。
    public string sceneName = "Shikis";
    // 切换前是否先进入过渡页。
    public bool useTransitionScene;
    // 用于显示加载进度的场景。
    public string transitionSceneName = "qiehuan_scenes";

    // 主要调用：LingyinSceneContext.OpenFromMain()、SceneManager.LoadScene()。
    public void LoadConfiguredScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("SceneLoadButton sceneName is empty.");
            return;
        }

        if (sceneName == "lingyin_scenes")
        {
            LingyinSceneContext.OpenFromMain();
        }

        if (useTransitionScene)
        {
            curvalue.nextSceneName = sceneName;
            SceneManager.LoadScene(transitionSceneName);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
