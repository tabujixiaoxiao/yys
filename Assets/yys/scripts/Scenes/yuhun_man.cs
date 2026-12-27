// 记录从主界面打开灵印页的请求，并进入过场。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class yuhun_man : MonoBehaviour
{
    // 记录是否点击了灵印入口。
    // 控制当前流程是否继续的标记。
    public bool flag = false;
    void Start()
    {
        flag = false;
    }

    // 记录灵印页返回主界面的路径，再通过过场加载灵印页。
    // 涉及的调用：LingyinSceneContext.OpenFromMain()、SceneManager.LoadScene()。
    public void Onclick()
    {
        flag = true;
        if (flag)
        {
            LingyinSceneContext.OpenFromMain();
            curvalue.nextSceneName = "lingyin_scenes";
            SceneManager.LoadScene("qiehuan_scenes");
        }
    }
}
