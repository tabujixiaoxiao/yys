using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using JetBrains.Annotations;
using UnityEngine;

public class whole_speed : MonoBehaviour
{
    public Camera worldcamera;
    public static int curturn = 0;
    public GameObject[] arrobjes;
    public static GameObject[] arrobjes_pub;
    public int Cmp(GameObject g1,GameObject g2)
    {
        int g1speed = g1.GetComponent<Shikimanager>().curshiki.stspeed;
        int g2speed = g2.GetComponent<Shikimanager>().curshiki.stspeed;
        return g2speed.CompareTo(g1speed);
    }
    // Start is called before the first frame update
    void Start()
    {
        worldcamera.enabled=true;
        System.Array.Sort(arrobjes,Cmp);
        arrobjes_pub = arrobjes;
    }
    // Update is called once per frame
    void Update()
    {
        shikigamiDatas curshiki = arrobjes[curturn].GetComponent<Shikimanager>().curshiki;
        if (skills_active.nowactskill)
        {   int w = curturn;
            curturn++;
            curturn %= arrobjes.Length;
            skills_active.nowactskill = false;
        }
    }
}
