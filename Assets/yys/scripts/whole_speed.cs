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
    public Transform[] arrTrans;//传入
    public int[] speeds;
    public string[] names;
    public bool[] friends;
    public skill[] arrskills;
    public static unitdata[] arrunits;
    public GameObject[] arrobjes;
    int Cmp(int x,int y)
    {
        return y.CompareTo(x);
    }
    // Start is called before the first frame update
    void Start()
    {
        arrskills=new skill[arrTrans.Length];
        arrunits = new unitdata[arrTrans.Length];
        /*for(int i = 0; i < arrunits.Length; i++)
        {
            skill s1 = new skill(names[i] + "技能", 2, false, false);
            arrskills[i] = s1;
        }*/
        for(int i = 0; i < SkillManager.Instance.skillDict.Count;i++)
        {
            arrskills[i] = SkillManager.Instance.skills[i.ToString()];
        }
        for(int i = 0; i < arrTrans.Length; i++)
        {
            unitdata p1 = new unitdata(names[i],speeds[i],friends[i],arrskills[i], arrTrans[i], arrobjes[i]);
            arrunits[i] = p1;
        }
        System.Array.Sort(arrunits, (a, b) => b.speed.CompareTo(a.speed));
        arrcas = arrcameras;
        arrcameras[curturn].gameObject.SetActive(true);

    }
    // Update is called once per frame
    void Update()
    {   bool actskill=skills_active.nowactskill;
        if (actskill)
        {
            if(Input.GetMouseButtonDown(0))
            {
                Ray ray = arrcameras[curturn].ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if(Physics.Raycast(ray, out hit))
                {
                   
                }
            }
        }
        if (Input.GetKeyDown(KeyCode.Space))
        {   int w = curturn;
            curturn++;
            curturn %= arrunits.Length;
            arrcameras[w].gameObject.SetActive(false);
            arrcameras[curturn].gameObject.SetActive(true);
        }
    }
}
