using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class Cur_Turn_Id :MonoBehaviour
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
    public int max_turnsize = whole_speed.maxsize_queue;
    public Dictionary<int, Shikimanager> shikiMap = ShikiRegistry.shikiMap;
    public static List<Cur_Turn_Id> cur_turns_ids = whole_speed.cur_turns_ids;
    // Update is called once per frame
    void Update()
    {  
        for (int i = 0; i < 10; i++)
        {
            Image curimage = btns[i].GetComponent<Image>();
            curimage.sprite = shikiMap[cur_turns_ids[i].turn_id].GetComponent<Shikimanager>().curshiki.icon;
        }
    }
}
