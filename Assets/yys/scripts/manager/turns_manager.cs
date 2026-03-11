using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class turns_manager : MonoBehaviour
{
    GameObject[] arrobjes;
    public List<Image> fills=new List<Image>();
    public float spacing = 20f;
    public float stx = 100f;
    public int maxsize = 15;
    // Start is called before the first frame update
    void Start()
    {
        GameObject[] arrobjes = whole_speed.arrobjes_pub;
        for (int i = 0; i < maxsize; i++)
        {
            Sprite curimage_sp = arrobjes[i%arrobjes.Length].GetComponent<Shikimanager>().curshiki.icon;
            fills[i].sprite = curimage_sp;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!skills_active.nowactskill) return;
        int curturn = whole_speed.curturn;
        for (int i = 0; i < maxsize; i++)
        {
            
        }
    }
}
