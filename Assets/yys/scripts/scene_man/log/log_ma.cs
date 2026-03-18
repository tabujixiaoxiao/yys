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

    // 当前场景先决定目标场景，再进入中转过场场景。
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
