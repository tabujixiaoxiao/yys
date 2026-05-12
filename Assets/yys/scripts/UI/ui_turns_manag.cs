using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Cur_Turn_Id
{
    public int turn_id;
    public float cur_percent;

    public Cur_Turn_Id(int turn_id, float cur_percent)
    {
        this.turn_id = turn_id;
        this.cur_percent = cur_percent;
    }
}

public class ui_turns_manag : MonoBehaviour
{
    public Button[] btns;

    void Update()
    {
        List<Cur_Turn_Id> curTurns = whole_speed.cur_turns_ids;
        Dictionary<int, Shikimanager> shikiMap = ShikiRegistry.shikiMap;
        int showCount = Mathf.Min(btns.Length, curTurns.Count);

        for (int i = 0; i < showCount; i++)
        {
            Image curimage = btns[i].GetComponent<Image>();
            int turnId = curTurns[i].turn_id;
            if (!shikiMap.TryGetValue(turnId, out Shikimanager shikiManager) ||
                shikiManager == null ||
                !shikiManager.IsAlive ||
                shikiManager.curshiki == null)
            {
                curimage.sprite = null;
                continue;
            }

            curimage.sprite = shikiManager.curshiki.icon;
        }
        for (int i = showCount; i < btns.Length; i++)
        {
            Image curimage = btns[i].GetComponent<Image>();
            curimage.sprite = null;
        }
    }
}
