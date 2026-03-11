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
    public static GameObject[] arrobjes_pub;//该数组是最小的一个完整循环
    public int Cmp(GameObject g1,GameObject g2)
    {
        int g1speed = g1.GetComponent<Shikimanager>().curshiki.stspeed;
        int g2speed = g2.GetComponent<Shikimanager>().curshiki.stspeed;
        return g2speed.CompareTo(g1speed);
    }
    public int Cmp_locaturn(GameObject g1, GameObject g2)
    {
        float g1loca_turn = g1.GetComponent<Shikimanager>().curshiki.loca_turn;
        float g2loca_turn = g2.GetComponent<Shikimanager>().curshiki.loca_turn;
        return g2loca_turn.CompareTo(g1loca_turn);
    }
    // Start is called before the first frame update
    void Awake()
    {
        int min_turn_size = 0;
        int tempsize = 0;
        int[] cnts = new int[arrobjes.Length];
        worldcamera.enabled=true;
        System.Array.Sort(arrobjes,Cmp);
        List<GameObject>arrobjes_temp=new List<GameObject>();//临时;
        for(int i = 0; i < arrobjes.Length; i++)
        {   
            arrobjes_temp.Add(arrobjes[i]);
        }
        float minspeed = arrobjes[arrobjes.Length-1].GetComponent<Shikimanager>().curshiki.stspeed;
        for(int i = 0; i < arrobjes.Length; i++)
        {
            shikigamiDatas curshiki = arrobjes[i].GetComponent<Shikimanager>().curshiki;
            curshiki.loca_turn= (float)(curshiki.stspeed / minspeed);//各单位的行动条占比
        }
        while(min_turn_size< arrobjes.Length)
        {   int curid = arrobjes_temp[0].GetComponent<Shikimanager>().curshiki.shikigamiId;
            arrobjes_pub[tempsize] = arrobjes_temp[0];
            arrobjes_temp[0].GetComponent<Shikimanager>().curshiki.loca_turn-=1;
            if (arrobjes_temp[0].GetComponent<Shikimanager>().curshiki.loca_turn < 1)
            {
                arrobjes_temp.RemoveAt(0);
            }
            if (cnts[curid] == 0) min_turn_size++;
            cnts[curid]++;
            arrobjes_temp.Sort(Cmp_locaturn);
            tempsize++;
        }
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
