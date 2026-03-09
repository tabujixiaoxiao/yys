using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;

public class skills_active : MonoBehaviour
{
    public skill curskill;
    public GameObject curobje;
    public static bool chosebool = false;//是否选择了技能
    public static bool nowactskill = false;//是否完成释放
    public int curind;//点击的哪个技能
    // Start is called before the first frame update    
    public void Start()
    {
        chosebool = false;
        nowactskill = false;
    }
    public void clickskill()
    {   if (chosebool) return;
        int curturn = whole_speed.curturn;
        shikigamiDatas own = whole_speed.arrobjes_pub[curturn].GetComponent<Shikimanager>().curshiki;
        bool own_friend = whole_speed.arrobjes_pub[curturn].GetComponent<Shikimanager>().friend;
        SkillData curskill = own.shikskill[curind];
        if (curskill.range == "Self")
        {
            return;
        }
        else if (curskill.range == "Enemy")
        {
            int size = whole_speed.arrobjes_pub.Length;
            for (int i = 0; i < size; i++)
            {
                GameObject next = whole_speed.arrobjes_pub[i];
                shikigamiDatas next_shiki = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().curshiki;
                bool  next_friend = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().friend;
                if (next_friend != own_friend)
                {
                    Light curli = next.GetComponentInChildren<Light>();
                    curli.enabled = true;
                }
            }
            //技能为敌人
        }
        else if (curskill.range == "All")
        {
            int size = whole_speed.arrobjes_pub.Length;
            for (int i = 0; i < size; i++)
            {
                GameObject next = whole_speed.arrobjes_pub[i];
                shikigamiDatas next_shiki = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().curshiki;
                Light curli = next.GetComponentInChildren<Light>();
                curli.enabled = true;
            }

        }//全体
        else if (curskill.range == "Friendly")
        {
            int size = whole_speed.arrobjes_pub.Length;
            for (int i = 0; i < size; i++)
            {
                GameObject next = whole_speed.arrobjes_pub[i];
                shikigamiDatas next_shiki = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().curshiki;
                bool next_friend = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().friend;
                if (next_friend == own_friend)
                {
                    Light curli = next.GetComponentInChildren<Light>();
                    curli.enabled = true;
                }
            }
        }//友方
        chosebool = true;


    }
    // Update is called once per frame
    void Update()
    {
        if (chosebool)
        {
            int curturn = whole_speed.curturn;
            shikigamiDatas own = whole_speed.arrobjes_pub[curturn].GetComponent<Shikimanager>().curshiki;
            SkillData curskill = own.shikskill[curind];
            if (Input.GetMouseButtonDown(0))
            {
                Debug.Log(1);
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit))
                {
                    GameObject obj = hit.collider.gameObject;
                    Light boolobj = obj.GetComponentInChildren<Light>();
                    if(boolobj==null||obj==null) return;
                    if (boolobj.enabled)
                    {

                        Debug.Log("点击了技能范围内的对象");
                        //执行效果

                        for (int i = 0; i < whole_speed.arrobjes_pub.Length; i++)
                        {
                            GameObject next = whole_speed.arrobjes_pub[i];
                            shikigamiDatas next_shiki = whole_speed.arrobjes_pub[i].GetComponent<Shikimanager>().curshiki;
                            Light curli = next.GetComponentInChildren<Light>();
                            curli.enabled = false;
                        }//灭灯
                        chosebool = false;
                        nowactskill = true;
                    }
                    else
                    {
                        return;
                    }
                }
            }
        }
    }
}
