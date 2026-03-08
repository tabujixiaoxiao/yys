using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class skills_active : MonoBehaviour
{
    public skill curskill;
    public GameObject curobje;
    public static bool nowactskill = false;
    // Start is called before the first frame update
    public void clickskill()
    {   
        int curturn = whole_speed.curturn;
        unitdata own = whole_speed.arrunits[curturn];
        curskill = own.skills;
        curskill = whole_speed.arrunits[curturn].skills;
        curobje = whole_speed.arrunits[curturn].model;
        if (curskill.obje == 0)
        {
             Light curli=curobje.GetComponentInChildren<Light>();
            Debug.Log(curli);
            curli.enabled = true;
            //技能为自己
        }
        else if (curskill.obje == 1)
        {   int size = whole_speed.arrunits.Length;
            for (int i = 0; i < size; i++)
            {   unitdata next= whole_speed.arrunits[i];
                if (next.friend != own.friend)
                {
                    Light curli = next.model.GetComponentInChildren<Light>();
                    curli.enabled = true;
                }
            }
            //技能为敌人
        }
        else if (curskill.obje == 2)
        {
            int size = whole_speed.arrunits.Length;
            for (int i = 0; i < size; i++)
            {
                unitdata next = whole_speed.arrunits[i];
                Light curli = next.model.GetComponentInChildren<Light>();
                curli.enabled = true;
            }

        }
        else if (curskill.obje == 3)
        {
            int size = whole_speed.arrunits.Length;
            for (int i = 0; i < size; i++)
            {
                unitdata next = whole_speed.arrunits[i];
                if (next.friend == own.friend)
                {
                    Light curli = next.model.GetComponentInChildren<Light>();
                    curli.enabled = true;
                }
            }
        }
        nowactskill = true;

    }
    // Update is called once per frame
    void Update()
    {

    }
}
