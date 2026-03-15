using System.Collections.Generic;
using UnityEngine;

public class whole_speed : MonoBehaviour
{
    public Camera worldcamera;
    public static int curturn = 0;
    public GameObject[] arrobjes;
    public static int[] arrobjes_uipub;
    public static GameObject[] arrobjes_pub;
    public static int maxsize_queue = 80;
    public int cursize = 0;
    public static Dictionary<int, Shikimanager> shikiMap;
    public static List<Cur_Turn_Id> cur_turns_ids = new List<Cur_Turn_Id>();

    public int Cmp(GameObject g1, GameObject g2)
    {
        float g1speed = g1.GetComponent<Shikimanager>().stspeed;
        float g2speed = g2.GetComponent<Shikimanager>().stspeed;
        return g2speed.CompareTo(g1speed);
    }

    void Awake()
    {
        curturn = 0;
        cursize = 0;
        worldcamera.enabled = true;
        System.Array.Sort(arrobjes, Cmp);
        arrobjes_uipub = new int[maxsize_queue];
        arrobjes_pub = arrobjes;
        ShikiRegistry.Register(arrobjes_pub);
        shikiMap = ShikiRegistry.shikiMap;
        BuildTurnQueue();
        SyncCurrentTurnWithQueue();
    }

    void BuildTurnQueue()
    {
        cur_turns_ids.Clear();
        if (arrobjes == null || arrobjes.Length == 0)
        {
            return;
        }

        float minSpeed = Mathf.Max(1f, arrobjes[arrobjes.Length - 1].GetComponent<Shikimanager>().stspeed);
        List<Cur_Turn_Id> generatedTurns = new List<Cur_Turn_Id>(maxsize_queue * arrobjes.Length);
        for (int i = 0; i < arrobjes.Length; i++)
        {
            Shikimanager shikiManager = arrobjes[i].GetComponent<Shikimanager>();
            if (shikiManager == null)
            {
                continue;
            }

            float speed = Mathf.Max(1f, shikiManager.stspeed);
            float turnInterval = minSpeed / speed;
            shikiManager.percent_turn = turnInterval;

            for (int turnIndex = 0; turnIndex < maxsize_queue; turnIndex++)
            {
                float absoluteOrder = turnInterval * (turnIndex + 1);
                generatedTurns.Add(new Cur_Turn_Id(shikiManager.Id, absoluteOrder));
            }
        }

        generatedTurns.Sort(CompareTurnOrder);

        for (int i = 0; i < Mathf.Min(maxsize_queue, generatedTurns.Count); i++)
        {
            cur_turns_ids.Add(generatedTurns[i]);
            arrobjes_uipub[i] = generatedTurns[i].turn_id;
        }
    }

    static public int CompareTurnOrder(Cur_Turn_Id left, Cur_Turn_Id right)
    {
        int compare = left.cur_percent.CompareTo(right.cur_percent);
        if (compare != 0)
        {
            return compare;
        }

        if (shikiMap != null &&
            shikiMap.TryGetValue(left.turn_id, out Shikimanager leftShiki) &&
            shikiMap.TryGetValue(right.turn_id, out Shikimanager rightShiki))
        {
            compare = rightShiki.stspeed.CompareTo(leftShiki.stspeed);
            if (compare != 0)
            {
                return compare;
            }
        }

        return left.turn_id.CompareTo(right.turn_id);
    }

    void SyncCurrentTurnWithQueue()
    {
        if (cur_turns_ids.Count == 0 || arrobjes_pub == null)
        {
            curturn = 0;
            return;
        }

        int currentId = cur_turns_ids[0].turn_id;
        for (int i = 0; i < arrobjes_pub.Length; i++)
        {
            Shikimanager shikiManager = shikiMap[cur_turns_ids[0].turn_id].GetComponent<Shikimanager>();
            if (shikiManager != null && shikiManager.Id == currentId)
            {
                return;
            }
        }
    }

    void Update()
    {
        if (skills_active.nowactskill)
        {
            cursize = 0;
            if (cur_turns_ids.Count > 0)
            {
                cur_turns_ids.RemoveAt(0);
            }
            Debug.Log(cur_turns_ids.Count);
            SyncCurrentTurnWithQueue();
            cur_turns_ids.Sort(CompareTurnOrder);
            skills_active.nowactskill = false;
            curturn++;
        }
    }
}
