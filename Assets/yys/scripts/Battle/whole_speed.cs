using System.Collections.Generic;
using UnityEngine;

// Owns the battle turn queue, speed ordering, and current actor advancement.
public class whole_speed : MonoBehaviour
{
    static whole_speed instance;

    public Camera worldcamera;
    public static int curturn = 0;
    public GameObject[] arrobjes;
    public static int[] arrobjes_uipub;
    public static GameObject[] arrobjes_pub;
    public static int maxsize_queue = 80;
    public int cursize = 0;
    public Dictionary<int, Shikimanager> shikiMap;
    public static List<Cur_Turn_Id> cur_turns_ids = new List<Cur_Turn_Id>();

    public int Cmp(GameObject g1, GameObject g2)
    {
        Shikimanager g1Manager = g1 == null ? null : g1.GetComponent<Shikimanager>();
        Shikimanager g2Manager = g2 == null ? null : g2.GetComponent<Shikimanager>();
        bool g1Alive = g1Manager != null && g1Manager.IsAlive;
        bool g2Alive = g2Manager != null && g2Manager.IsAlive;
        if (g1Alive != g2Alive)
        {
            return g2Alive.CompareTo(g1Alive);
        }

        float g1speed = g1Manager == null ? 0f : g1Manager.stspeed;
        float g2speed = g2Manager == null ? 0f : g2Manager.stspeed;
        return g2speed.CompareTo(g1speed);
    }

    void Awake()
    {
        instance = this;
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

        float minSpeed = GetMinAliveSpeed();
        List<Cur_Turn_Id> generatedTurns = new List<Cur_Turn_Id>(maxsize_queue * arrobjes.Length);
        for (int i = 0; i < arrobjes.Length; i++)
        {
            if (arrobjes[i] == null)
            {
                continue;
            }

            Shikimanager shikiManager = arrobjes[i].GetComponent<Shikimanager>();
            if (shikiManager == null || !shikiManager.IsAlive)
            {
                continue;
            }

            float speed = Mathf.Max(1f, shikiManager.stspeed);
            float turnInterval = speed / minSpeed;
            shikiManager.percent_turn = turnInterval + 40f;

            for (int turnIndex = 0; turnIndex < maxsize_queue; turnIndex++)
            {
                generatedTurns.Add(new Cur_Turn_Id(shikiManager.Id, shikiManager.percent_turn - turnIndex));
            }
        }

        generatedTurns.Sort(CompareTurnOrder);

        for (int i = 0; i < Mathf.Min(maxsize_queue, generatedTurns.Count); i++)
        {
            cur_turns_ids.Add(generatedTurns[i]);
            arrobjes_uipub[i] = generatedTurns[i].turn_id;
        }
    }

    int CompareTurnOrder(Cur_Turn_Id left, Cur_Turn_Id right)
    {
        bool leftAlive = IsUnitAlive(left.turn_id);
        bool rightAlive = IsUnitAlive(right.turn_id);
        if (leftAlive != rightAlive)
        {
            return rightAlive.CompareTo(leftAlive);
        }

        int compare = right.cur_percent.CompareTo(left.cur_percent);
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
        RemoveDeadTurns();
        cur_turns_ids.Sort(CompareTurnOrder);
        if (cur_turns_ids.Count == 0 || arrobjes_pub == null)
        {
            curturn = 0;
            return;
        }

        int currentId = cur_turns_ids[0].turn_id;
        for (int i = 0; i < arrobjes_pub.Length; i++)
        {
            Shikimanager shikiManager = arrobjes_pub[i].GetComponent<Shikimanager>();
            if (shikiManager != null && shikiManager.IsAlive && shikiManager.Id == currentId)
            {
                curturn = i;
                return;
            }
        }

        curturn = 0;
    }

    void Update()
    {
        if (arrobjes_pub != null)
        {
            System.Array.Sort(arrobjes_pub, Cmp);
        }

        if (skills_active.battleEnded)
        {
            return;
        }

        RemoveDeadTurns();
        if (skills_active.nowactskill)
        {
            cursize = 0;
            RemoveNextTurnForActor(skills_active.completedActorId);

            SyncCurrentTurnWithQueue();
            skills_active.nowactskill = false;
            skills_active.completedActorId = -1;
        }
    }

    public static void RemoveUnitFromTurnQueue(int unitId)
    {
        if (unitId == 0 && instance == null)
        {
            return;
        }

        cur_turns_ids.RemoveAll(item => item.turn_id == unitId);
        SyncTurnIdCache();
        if (instance != null)
        {
            instance.SyncCurrentTurnWithQueue();
        }
    }

    static void RemoveNextTurnForActor(int actorId)
    {
        if (cur_turns_ids.Count == 0)
        {
            return;
        }

        if (actorId >= 0)
        {
            for (int i = 0; i < cur_turns_ids.Count; i++)
            {
                if (cur_turns_ids[i].turn_id == actorId)
                {
                    cur_turns_ids.RemoveAt(i);
                    SyncTurnIdCache();
                    return;
                }
            }
        }

        cur_turns_ids.RemoveAt(0);
        SyncTurnIdCache();
    }

    void RemoveDeadTurns()
    {
        cur_turns_ids.RemoveAll(item => !IsUnitAlive(item.turn_id));
        SyncTurnIdCache();
    }

    static void SyncTurnIdCache()
    {
        if (arrobjes_uipub == null)
        {
            return;
        }

        for (int i = 0; i < arrobjes_uipub.Length; i++)
        {
            arrobjes_uipub[i] = i < cur_turns_ids.Count ? cur_turns_ids[i].turn_id : 0;
        }
    }

    bool IsUnitAlive(int unitId)
    {
        if (shikiMap == null)
        {
            return false;
        }

        return shikiMap.TryGetValue(unitId, out Shikimanager shikiManager) &&
            shikiManager != null &&
            shikiManager.IsAlive;
    }

    float GetMinAliveSpeed()
    {
        float minSpeed = float.MaxValue;
        for (int i = 0; i < arrobjes.Length; i++)
        {
            if (arrobjes[i] == null)
            {
                continue;
            }

            Shikimanager shikiManager = arrobjes[i].GetComponent<Shikimanager>();
            if (shikiManager == null || !shikiManager.IsAlive)
            {
                continue;
            }

            minSpeed = Mathf.Min(minSpeed, Mathf.Max(1f, shikiManager.stspeed));
        }

        return minSpeed == float.MaxValue ? 1f : minSpeed;
    }
}
