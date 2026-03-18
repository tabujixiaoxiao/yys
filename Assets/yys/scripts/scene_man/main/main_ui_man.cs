using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class main_ui_man : MonoBehaviour
{
    // Start is called before the first frame update
    public bool flag = false;
    void Start()
    {
        flag = false;
    }

    // Update is called once per frame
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
