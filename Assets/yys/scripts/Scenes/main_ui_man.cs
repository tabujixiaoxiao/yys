// 处理主界面地图入口，记录地图为目标并进入过场。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class main_ui_man : MonoBehaviour
{
    // 记录是否点击了地图入口。
    public bool flag = false;
    void Start()
    {
        flag = false;
    }

    // 把 map_scenes 写入 curvalue.nextSceneName，经由过场进入地图。
    // 涉及的调用：SceneManager.LoadScene()。
    public void  Onclick()
    {
        flag = true;
        if (flag)
        {
            curvalue.nextSceneName = "map_scenes";
            SceneManager.LoadScene("qiehuan_scenes");
        }
    }
}
