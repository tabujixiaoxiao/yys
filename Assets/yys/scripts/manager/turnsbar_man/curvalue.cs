using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;



public class curvalue : MonoBehaviour
{
    public TMP_Text nowvalue;
    public Slider slider;
    public static int nowbar;
    // Start is called before the first frame update
    // Update is called once per frame
    void Start()
    {
        nowbar = 0;
    }
    void Update()
    {
        slider.value += 250 * Time.deltaTime;
        nowvalue.text = slider.value.ToString();
        nowbar= (int)slider.value;
    }
}
