// 处理登录页点击，记录主界面为目标并进入过场。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class log_ma : MonoBehaviour
{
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
            curvalue.nextSceneName = "main_scenes";
            SceneManager.LoadScene("qiehuan_scenes");
        }
    }
}
