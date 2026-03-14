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
    public static int[] arrobjes_uipub;
    public static GameObject[] arrobjes_pub;
    public static int maxsize_queue = 80;
    public int cursize = 0;
    public  Dictionary<int, Shikimanager> shikiMap;
    public static List<Cur_Turn_Id>cur_turns_ids;
    public int Cmp(GameObject g1,GameObject g2)
    {
        float g1speed = g1.GetComponent<Shikimanager>().stspeed;
        float g2speed = g2.GetComponent<Shikimanager>().stspeed;
        return g2speed.CompareTo(g1speed);
    }
    public int Cmppercent(Cur_Turn_Id g1, Cur_Turn_Id g2)
    {  
        float g1speed = g1.cur_percent;
        float g2speed = g2.cur_percent;
        return g2speed.CompareTo(g1speed);
    }
    // Start is called before the first frame update
    void Awake()
    {
        curturn = 0;
        cursize = 0;
        shikiMap = ShikiRegistry.shikiMap;
        worldcamera.enabled=true;
        System.Array.Sort(arrobjes,Cmp);//排序
        arrobjes_uipub = new int[maxsize_queue];
        float minn_speed = arrobjes[arrobjes.Length - 1].GetComponent<Shikimanager>().stspeed;
        arrobjes_pub = arrobjes;
        for(int i = 0; i < arrobjes.Length; i++)
        {
            Shikimanager curs1 = arrobjes[i].GetComponent<Shikimanager>();
            arrobjes[i].GetComponent<Shikimanager>().percent_turn = curs1.stspeed / minn_speed;//比例算出来
            curs1.percent_turn += 80;//加个常数避免负数
        }
        for (int i = 0; i < maxsize_queue; i++)
        {
            Shikimanager curs1 = arrobjes[i%arrobjes.Length].GetComponent<Shikimanager>();
            Cur_Turn_Id curturnid =new Cur_Turn_Id(curs1.Id, curs1.percent_turn);
            cur_turns_ids.Add(curturnid);
            curs1.percent_turn -= 1;
        }
        cur_turns_ids.Sort(Cmppercent);
    }
    // Update is called once per frame
    void Update()
    {   
        shikigamiDatas curshiki = arrobjes[curturn].GetComponent<Shikimanager>().curshiki;
        if (skills_active.nowactskill)
        {   
            cursize=0;
            curturn++;
            curturn %= arrobjes.Length;
            skills_active.nowactskill = false;

        }
    }
}
