using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class skills_active : MonoBehaviour
{
    public skill curskill;
    public GameObject curobje;
    public static bool chosebool = false;
    public static bool nowactskill = false;
    public static int curind;//当前选择的第几个技能

    private static readonly List<GameObject> highlightedTargets = new List<GameObject>();
    private List<GameObject> activeTargets = new List<GameObject>();//存放选择的目标

    public void Start()
    {
        chosebool = false;
        nowactskill = false;
        ClearHighlights();
    }

    public void clickskill(int index)
    {
        curind = index;
        int currentTurn = whole_speed.curturn;
        GameObject currentObj = whole_speed.arrobjes_pub[currentTurn];
        Shikimanager currentManager = currentObj.GetComponent<Shikimanager>();
        if (currentManager == null || currentManager.curshiki == null)
        {
            return;
        }

        SkillData currentSkill = currentManager.curshiki.shikskill[curind];
        if (currentSkill == null)
        {
            return;
        }

        if (currentSkill.range == "Self")
        {
            ClearSelection();
            return;
        }

        chosebool = true;
        RefreshHighlights(currentManager.friend, currentSkill.range);
    }

    void Update()
    {
        if (!chosebool)
        {
            return;
        }
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return;
        }

        Shikimanager targetManager = hit.collider.GetComponentInParent<Shikimanager>();
        if (targetManager == null)
        {
            return;
        }

        Light targetLight = targetManager.GetComponentInChildren<Light>();
        if (targetLight == null || !targetLight.enabled)
        {
            return;
        }
        ChoseTargets(whole_speed.arrobjes_pub[whole_speed.curturn], targetManager.gameObject);
        Settleskill(whole_speed.arrobjes_pub[whole_speed.curturn]);
        ClearSelection();
        nowactskill = true;
    }

     void Settleskill(GameObject g1)
    {
        SkillData curskill = g1.GetComponent<Shikimanager>().curshiki.shikskill[curind];
        int damage = curskill.damage;
        int heal = curskill.heal;
        float pullBarPercent = curskill.pullBarPercent;
        float pushBarPercent = curskill.pushBarPercent;
        if (damage != 0)
        {
            for (int i = 0; i < activeTargets.Count; i++)
            {
                GameObject target = activeTargets[i];
                Shikimanager targetManager = target.GetComponent<Shikimanager>();
                if (targetManager != null)
                {
                    targetManager.HP = Mathf.Max(targetManager.HP - damage, targetManager.maxHP);
                }
            }
        }

        if (heal != 0)
        {
            for (int i = 0; i < activeTargets.Count; i++)
            {
                GameObject target = activeTargets[i];
                Shikimanager targetManager = target.GetComponent<Shikimanager>();
                if (targetManager != null)
                {
                    targetManager.HP = Mathf.Min(heal + targetManager.HP, targetManager.maxHP);
                }
            }
        }

        if (pullBarPercent != 0 || pushBarPercent != 0)
        {
            for (int i = 0; i < activeTargets.Count; i++)
            {
                
                GameObject target = activeTargets[i];
                Shikimanager targetManager = target.GetComponent<Shikimanager>();
                if (targetManager != null)
                {
                    int stcuturn = whole_speed.curturn;//出手者
                    Debug.Log(ShikiRegistry.shikiMap[whole_speed.cur_turns_ids[stcuturn].turn_id]);
                    int vcuturn = targetManager.Id;
                    List<Cur_Turn_Id> cur_turns_ids = whole_speed.cur_turns_ids;
                    int curid = cur_turns_ids[stcuturn].turn_id;
                    Debug.Log(ShikiRegistry.shikiMap[vcuturn]);
                    while (vcuturn != cur_turns_ids[stcuturn].turn_id)
                    {
                        stcuturn++;
                    }
                    //找到后一个
                    cur_turns_ids[stcuturn].cur_percent = Mathf.Min(cur_turns_ids[stcuturn].cur_percent + pullBarPercent - pushBarPercent,
                        cur_turns_ids[whole_speed.curturn].cur_percent);
                    Debug.Log(ShikiRegistry.shikiMap[cur_turns_ids[stcuturn].turn_id]);
                    cur_turns_ids.Sort(whole_speed.CompareTurnOrder);
                }

            }
        }
    }

    void ChoseTargets(GameObject g1, GameObject g2)
    {
        activeTargets.Clear();
        SkillData curskill = g1.GetComponent<Shikimanager>().curshiki.shikskill[curind];
        if (curskill.counts == 1)
        {
            activeTargets.Add(g2);
            return;
        }

        for (int i = 0; i < whole_speed.arrobjes_pub.Length; i++)
        {
            GameObject target = whole_speed.arrobjes_pub[i];
            Light targetLight = target.GetComponentInChildren<Light>();
            if (targetLight != null || targetLight.enabled)
            {
                continue;
            }

            activeTargets.Add(target);
        }
    }

    void RefreshHighlights(bool ownFriend, string range)
    {
        ClearHighlights();
        if (whole_speed.arrobjes_pub == null)
        {
            return;
        }

        for (int i = 0; i < whole_speed.arrobjes_pub.Length; i++)
        {
            GameObject target = whole_speed.arrobjes_pub[i];
            if (!ShouldHighlight(target, ownFriend, range))
            {
                continue;
            }

            Light targetLight = target.GetComponentInChildren<Light>();
            if (targetLight == null)
            {
                continue;
            }

            targetLight.enabled = true;
            highlightedTargets.Add(target);
        }
    }

    bool ShouldHighlight(GameObject target, bool ownFriend, string range)
    {
        Shikimanager targetManager = target.GetComponent<Shikimanager>();
        if (targetManager == null)
        {
            return false;
        }

        if (range == "All")
        {
            return true;
        }

        if (range == "Enemy")
        {
            return targetManager.friend != ownFriend;
        }

        if (range == "Friendly")
        {
            return targetManager.friend == ownFriend;
        }

        return false;
    }

    void ClearSelection()
    {
        chosebool = false;
        ClearHighlights();
    }

    static void ClearHighlights()
    {
        for (int i = 0; i < highlightedTargets.Count; i++)
        {
            GameObject target = highlightedTargets[i];
            if (target == null)
            {
                continue;
            }

            Light targetLight = target.GetComponentInChildren<Light>();
            if (targetLight != null)
            {
                targetLight.enabled = false;
            }
        }

        highlightedTargets.Clear();
    }
}
