using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ui_turns_manag : MonoBehaviour
{
    public GameObject[] turns_objes;
    public Button[] btns;
    public int max_turnsize = whole_speed.maxsize_queue;
    // Update is called once per frame
    void Update()
    {   turns_objes = whole_speed.arrobjes_uipub;
        for (int i = 0; i < max_turnsize; i++)
        {
            Image curimage = btns[i].GetComponent<Image>();
            curimage.sprite = turns_objes[i].GetComponent<Shikimanager>().curshiki.icon;
        }
    }
}
