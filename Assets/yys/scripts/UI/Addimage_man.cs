// 从插画数组选取一张图片显示在界面上。
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Addimage_man : MonoBehaviour
{
    public Image curimage;
    public Sprite[] sprs; // 随机切换时使用的插画数组。
    int curturn;
    // 从索引 1 开始随机选择插画，赋给当前 Image。
    void Awake()
    {
        int x=Random.Range(1,sprs.Length);
        curturn = x;
        curimage.sprite = sprs[curturn];
    }

    // 当前没有逐帧切图逻辑，插画只在 Awake 中设置。
    void Update()
    {
        
    }
}
