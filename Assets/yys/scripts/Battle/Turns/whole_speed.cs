// 作为战斗场景入口装载阵容、初始化本局数据并同步旧版行动队列。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public class whole_speed : MonoBehaviour
{
    static whole_speed instance;

    public Camera worldcamera;
    public static int curturn;
    public GameObject[] arrobjes;
    public static int[] arrobjes_uipub;
    public static GameObject[] arrobjes_pub;
    public static int maxsize_queue = 80;
    public int cursize;
    public Dictionary<int, Shikimanager> shikiMap;
    public static List<Cur_Turn_Id> cur_turns_ids = new List<Cur_Turn_Id>();

    BattleRuntimeContext context;
    readonly LegacyTurnFlow legacyTurnFlow = new LegacyTurnFlow();

    public int Cmp(GameObject left, GameObject right)
    {
        Shikimanager leftManager = left == null ? null : left.GetComponent<Shikimanager>();
        Shikimanager rightManager = right == null ? null : right.GetComponent<Shikimanager>();
        bool leftAlive = leftManager != null && leftManager.IsAlive;
        bool rightAlive = rightManager != null && rightManager.IsAlive;
        if (leftAlive != rightAlive)
        {
            return rightAlive.CompareTo(leftAlive);
        }

        float leftSpeed = leftManager == null ? 0f : leftManager.EffectiveSpeed;
        float rightSpeed = rightManager == null ? 0f : rightManager.EffectiveSpeed;
        return rightSpeed.CompareTo(leftSpeed);
    }

    // 先填充双方槽位，再注册单位、创建上下文，最后交给状态机推进回合。
    // 调用 BattleTeamLoader.LoadPlayerTeamIntoBattle() 和 LoadSelectedStageEnemies()；用 BattleRuntimeContext.Create() 创建本局数据，再调用 BattleStateMachine.EnsureExists()。
    void Awake()
    {
        instance = this;
        ResetBattleState();
        instance = this;
        cursize = 0;

        if (worldcamera != null)
        {
            worldcamera.enabled = true;
        }

        if (arrobjes == null)
        {
            arrobjes = new GameObject[0];
        }

        BattleTeamLoader.LoadPlayerTeamIntoBattle(arrobjes);
        BattleTeamLoader.LoadSelectedStageEnemies(arrobjes);
        System.Array.Sort(arrobjes, Cmp);
        arrobjes_pub = arrobjes;
        arrobjes_uipub = new int[maxsize_queue];
        ShikiRegistry.Register(arrobjes_pub);
        shikiMap = ShikiRegistry.shikiMap;

        context = BattleRuntimeContext.Create(CollectUnits(), maxsize_queue);
        context.TurnQueue.Changed += SyncCompatibilityState;
        SyncCompatibilityState();
        BattleStateMachine.EnsureExists(context);
    }

    // 只有新状态机未运行时才进入旧版回合处理。
    // 涉及的调用：LegacyTurnFlow.Tick()。
    void Update()
    {
        if (!BattleStateMachine.IsRunning)
        {
            legacyTurnFlow.Tick();
        }
    }

    // 主要调用：BattleRuntimeContext.ResetCurrent()。
    void OnDestroy()
    {
        if (context != null)
        {
            context.TurnQueue.Changed -= SyncCompatibilityState;
        }

        if (instance == this)
        {
            instance = null;
            BattleRuntimeContext.ResetCurrent();
        }
    }

    // 主要调用：BattleStateMachine.ResetBattleState()、BattleRuntimeContext.ResetCurrent()。
    public static void ResetBattleState()
    {
        curturn = 0;
        arrobjes_uipub = null;
        arrobjes_pub = null;
        cur_turns_ids.Clear();
        BattleStateMachine.ResetBattleState();
        BattleRuntimeContext.ResetCurrent();
    }

    // 主要调用：BattleRuntimeContext.RequestTurnQueueRebuild()。
    public static void RequestTurnQueueRebuild()
    {
        BattleRuntimeContext.Current?.RequestTurnQueueRebuild();
    }

    // 主要调用：BattleRuntimeContext.GetCurrentActor()。
    public static Shikimanager GetCurrentActor()
    {
        return BattleRuntimeContext.Current?.GetCurrentActor();
    }

    // 主要调用：BattleRuntimeContext.GetLivingUnits()。
    public static IReadOnlyList<Shikimanager> GetLivingUnits()
    {
        return BattleRuntimeContext.Current == null
            ? new List<Shikimanager>()
            : BattleRuntimeContext.Current.GetLivingUnits();
    }

    // 主要调用：BattleRuntimeContext.CompleteTurn()。
    public static void CompleteTurn(int actorId)
    {
        BattleRuntimeContext.Current?.CompleteTurn(actorId);
    }

    // 主要调用：BattleRuntimeContext.RefreshTurnQueue()。
    public static void RefreshTurnQueue()
    {
        BattleRuntimeContext.Current?.RefreshTurnQueue(true);
    }

    // 主要调用：BattleRuntimeContext.RemoveUnit()。
    public static void RemoveUnitFromTurnQueue(int unitId)
    {
        BattleRuntimeContext.Current?.RemoveUnit(unitId);
    }

    // 把新队列的结果同步给仍读取旧字段的界面。
    void SyncCompatibilityState()
    {
        cur_turns_ids.Clear();
        BattleTurnQueue queue = context == null ? null : context.TurnQueue;
        if (queue == null)
        {
            curturn = 0;
            return;
        }

        for (int i = 0; i < queue.Entries.Count; i++)
        {
            TurnEntry entry = queue.Entries[i];
            cur_turns_ids.Add(new Cur_Turn_Id(entry.UnitId, entry.Progress));
            if (arrobjes_uipub != null && i < arrobjes_uipub.Length)
            {
                arrobjes_uipub[i] = entry.UnitId;
            }
        }

        if (arrobjes_uipub != null)
        {
            for (int i = queue.Entries.Count; i < arrobjes_uipub.Length; i++)
            {
                arrobjes_uipub[i] = 0;
            }
        }

        int currentId = queue.CurrentUnitId;
        curturn = 0;
        if (arrobjes_pub == null)
        {
            return;
        }

        for (int i = 0; i < arrobjes_pub.Length; i++)
        {
            Shikimanager manager = arrobjes_pub[i] == null ? null : arrobjes_pub[i].GetComponent<Shikimanager>();
            if (manager != null && manager.IsAlive && manager.Id == currentId)
            {
                curturn = i;
                return;
            }
        }
    }

    IEnumerable<Shikimanager> CollectUnits()
    {
        for (int i = 0; i < arrobjes.Length; i++)
        {
            Shikimanager manager = arrobjes[i] == null ? null : arrobjes[i].GetComponent<Shikimanager>();
            if (manager != null)
            {
                yield return manager;
            }
        }
    }
}
