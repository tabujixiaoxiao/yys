using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using JetBrains.Annotations;
using UnityEngine;

public class whole_speed : MonoBehaviour
{   public static Camera curcamera;
    public static int curturn = 0;
    public static Camera[] arrcas;
    public  Camera[] arrcameras;
    public Transform[] arrTrans;//´«Èë
    public static Transform[] starrTrans;
    public int[] speeds;
    public static unitdata[] arrunits;
    int Cmp(int x,int y)
    {
        return y.CompareTo(x);
    }
    // Start is called before the first frame update
    void Start()
    {
        arrunits = new unitdata[arrTrans.Length];
        for(int i = 0; i < arrTrans.Length; i++)
        {
            unitdata p1=new unitdata(speeds[i], arrTrans[i]);
            arrunits[i] = p1;
        }
        System.Array.Sort(arrunits, (a, b) => b.speed.CompareTo(a.speed));
        arrcas = arrcameras;
        arrcameras[curturn].gameObject.SetActive(true);

    }
    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {   int w = curturn;
            curturn++;
            curturn %= arrunits.Length;
            arrcameras[w].gameObject.SetActive(false);
            arrcameras[curturn].gameObject.SetActive(true);
        }
    }
}
