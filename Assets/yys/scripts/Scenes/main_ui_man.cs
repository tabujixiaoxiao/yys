// 处理主界面地图入口，记录地图为目标并进入过场。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class main_ui_man : MonoBehaviour
{
    // 记录是否点击了地图入口。
    // 控制当前流程是否继续的标记。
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
            // 【主线 2 · 进入地图】沿着登录页相同的过渡流程进入 map_scenes。之后要等玩家点关卡，再看 StageSelectionService.EnterTeamSelection。
            curvalue.nextSceneName = "map_scenes";
            SceneManager.LoadScene("qiehuan_scenes");
        }
    }
}
