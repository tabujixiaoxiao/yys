using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class lihui_manager : MonoBehaviour
{
    // Start is called before the first frame update
    public Button btn;

    // Update is called once per frame
    void Update()
    {
        int curturn = whole_speed.curturn;
        Image curimage = btn.GetComponent<Image>();
        shikigamiDatas s1 = whole_speed.arrobjes_pub[curturn].GetComponent<Shikimanager>().curshiki;
        curimage.sprite = s1.lihui;

    }
}
