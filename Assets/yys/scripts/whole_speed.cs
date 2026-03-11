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
    public static GameObject[] arrobjes_uipub;
    public static GameObject[] arrobjes_pub;
    public List<GameObject> temp_objes;
    public static int maxsize_queue = 10;
    public int Cmp(GameObject g1,GameObject g2)
    {
        float g1speed = g1.GetComponent<Shikimanager>().stspeed;
        float g2speed = g2.GetComponent<Shikimanager>().stspeed;
        return g2speed.CompareTo(g1speed);
    }
    public int Cmppercent(GameObject g1, GameObject g2)
    {
        float g1speed = g1.GetComponent<Shikimanager>().percent_turn;
        float g2speed = g2.GetComponent<Shikimanager>().percent_turn;
        return g2speed.CompareTo(g1speed);
    }
    // Start is called before the first frame update
    void Awake()
    {
        worldcamera.enabled=true;
        System.Array.Sort(arrobjes,Cmp);//排序
        arrobjes_uipub = new GameObject[maxsize_queue];
        float minn_speed = arrobjes[arrobjes.Length - 1].GetComponent<Shikimanager>().stspeed;
        Debug.Log(minn_speed);
        arrobjes_pub = arrobjes;
        for (int i = 0; i < arrobjes.Length; i++)
        {
            Shikimanager curs1 = arrobjes[i].GetComponent<Shikimanager>();
            arrobjes[i].GetComponent<Shikimanager>().percent_turn =curs1.stspeed / minn_speed;//比例算出来
            //Debug.Log(arrobjes[i].GetComponent<Shikimanager>().percent_turn);
            curs1.percent_turn += 80;//加个常数避免负数
            temp_objes.Add(arrobjes[i]);
        }
        temp_objes.Sort(Cmppercent);
        for(int i = 0; i < arrobjes.Length; i++)
        {
            arrobjes_uipub[i] = arrobjes[i];
        }//浅拷贝
        int cursize = 0;
        while (cursize < maxsize_queue)
        {
            arrobjes_uipub[cursize] = temp_objes[0];
            cursize++;
            temp_objes[0].GetComponent<Shikimanager>().percent_turn -= 1;//每次出队列的对象的百分比都要减去1
            temp_objes.Sort(Cmppercent);
        }
    }
    // Update is called once per frame
    void Update()
    {   
        shikigamiDatas curshiki = arrobjes[curturn].GetComponent<Shikimanager>().curshiki;
        if (skills_active.nowactskill)
        {
            int cursize = 0;
            while (cursize < maxsize_queue)
            {
                arrobjes_uipub[cursize] = temp_objes[0];
                cursize++;
                temp_objes[0].GetComponent<Shikimanager>().percent_turn -= 1;//每次出队列的对象的百分比都要减去1
                temp_objes.Sort(Cmppercent);
            }//释放完技能更新当前队列的队员
            int w = curturn;
            curturn++;
            curturn %= arrobjes.Length;
            skills_active.nowactskill = false;

        }
    }
}
