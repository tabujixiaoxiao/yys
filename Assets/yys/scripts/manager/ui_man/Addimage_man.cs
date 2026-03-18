using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Addimage_man : MonoBehaviour
{
    public Image curimage;
    public Sprite[] sprs;//²å»­¼¯
    int curturn;
    // Start is called before the first frame update
    void Awake()
    {
        int x=Random.Range(1,sprs.Length);
        curturn = x;
        curimage.sprite = sprs[curturn];
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
