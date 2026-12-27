// 处理登录页点击，记录主界面为目标并进入过场。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class log_ma : MonoBehaviour
{
    // 控制当前流程是否继续的标记。
    public bool flag = false;

    void Start()
    {
        flag = false;
    }

    // 把 main_scenes 写入 curvalue.nextSceneName，再打开过场场景。
    // 涉及的调用：SceneManager.LoadScene()。
    public void On_click()
    {
        flag = true;
        if (flag)
        {
            // 【主线 1 · 登录】点击后先写入主界面场景名。下面加载的是过渡页，真正切到 main_scenes 的位置在 curvalue.cs。
            curvalue.nextSceneName = "main_scenes";
            SceneManager.LoadScene("qiehuan_scenes");
        }
    }
}
