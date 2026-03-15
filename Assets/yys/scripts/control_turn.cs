using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

public class myturn0 : MonoBehaviour
{
    public float speed = 120f;
    public bool flag = true;
    public static Dictionary<int, Shikimanager> shikiMap;
    public static List<Cur_Turn_Id> cur_turns_ids = new List<Cur_Turn_Id>();
    public static GameObject[] arrobjes_pub;
    // Update is called once per frame
    void Start()
    {
        shikiMap = ShikiRegistry.shikiMap;
        cur_turns_ids = whole_speed.cur_turns_ids;
        arrobjes_pub = whole_speed.arrobjes_pub;
    }
    void Update()
    {  
        int curid = cur_turns_ids[whole_speed.curturn].turn_id;
        GameObject target=null;
        for (int i = 0; i < arrobjes_pub.Length; i++)
        {
            target = arrobjes_pub[i];
            Shikimanager targetManager = target.GetComponent<Shikimanager>();
            int vid = targetManager.Id;
            if (curid == vid)
            {
                break;
            }
        }
        Vector3 v= target.transform.position;
        transform.position =v+new Vector3(0,-1.482f,-0.5f);
        Vector3 e = transform.localEulerAngles;
        e.y += speed * Time.deltaTime;
        transform.localEulerAngles = e;
    }
}
