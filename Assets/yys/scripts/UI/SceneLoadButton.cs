// 读取按钮绑定的场景名，选择直接进入或经由过场加载。
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoadButton : MonoBehaviour
{
    public string sceneName = "Shikis";
    public bool useTransitionScene;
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
