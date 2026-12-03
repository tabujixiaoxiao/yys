using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class yuhun_man : MonoBehaviour
{
    // Start is called before the first frame update
    public bool flag = false;
    void Start()
    {
        flag = false;
    }

    // Update is called once per frame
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
