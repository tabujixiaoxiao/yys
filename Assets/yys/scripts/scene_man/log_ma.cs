using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class log_ma : MonoBehaviour
{
    public bool flag = false;
    // Start is called before the first frame update
    void Start()
    {
        flag = false;
    }

    // Update is called once per frame
    public void On_click()
    {
        Debug.Log(1);
        flag = true;
        if (flag == true)
        {
            Debug.Log(1);
            SceneManager.LoadScene("qiehuan_scenes");
            while (curvalue.nowbar <= 100) ;
            SceneManager.LoadScene("basic_scenes");
        }
    }
}
