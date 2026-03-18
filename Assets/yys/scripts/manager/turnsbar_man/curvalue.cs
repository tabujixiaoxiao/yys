using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class curvalue : MonoBehaviour
{
    public TMP_Text nowvalue;
    public Slider slider;
    public static int nowbar;
    public static string nextSceneName;

    // 进入过场场景后重置进度，等待切到目标场景。
    void Start()
    {
        nowbar = 0;
        if (slider != null)
        {
            slider.value = 0;
        }
    }

    // 过场页自己推进进度，满 100 后再切到上一场景指定的目标场景。
    void Update()
    {
        if (slider == null || nowvalue == null)
        {
            return;
        }

        slider.value += 250 * Time.deltaTime;
        slider.value = Mathf.Min(slider.value, 100f);
        nowbar = (int)slider.value;
        nowvalue.text = nowbar.ToString();

        if (nowbar >= 100 && !string.IsNullOrEmpty(nextSceneName))
        {
            string targetScene = nextSceneName;
            nextSceneName = "";
            SceneManager.LoadScene(targetScene);
        }
    }
}
