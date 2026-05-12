using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class button_manager : MonoBehaviour
{
    public Button[] btn;
    public int ind;
    // Update is called once per frame
    void Update()
    {
        int curturn = whole_speed.curturn;

        for(int i = 0; i < 3; i++)
        {
            Image curimage = btn[i].GetComponent<Image>();
            shikigamiDatas s1 = whole_speed.arrobjes_pub[curturn].GetComponent<Shikimanager>().curshiki;
            curimage.sprite = s1.shikskill[i].icon;
        }
    }
}
