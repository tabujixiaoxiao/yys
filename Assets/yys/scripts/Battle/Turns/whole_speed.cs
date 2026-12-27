// 作为战斗场景入口装载阵容、初始化本局数据并同步旧版行动队列。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public class whole_speed : MonoBehaviour
{
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static whole_speed instance;

    // 显示战斗单位的世界相机。
    public Camera worldcamera;
    // 当前显示或处理到的序号。
    public static int curturn;
    // 场景中准备接收双方角色数据的单位槽位。
    public GameObject[] arrobjes;
    // 为旧行动条界面保存的排期数据。
    public static int[] arrobjes_uipub;
    // 供旧脚本读取的单位对象数组。
    public static GameObject[] arrobjes_pub;
    // 预先计算的未来行动条目上限。
    public static int maxsize_queue = 80;
    // 兼容队列当前的有效条目数。
    public int cursize;
    // 按战斗单位 ID 查找对应的角色组件。
    public Dictionary<int, Shikimanager> shikiMap;
    // 把新行动队列转换给旧界面读取的列表。
    public static List<Cur_Turn_Id> cur_turns_ids = new List<Cur_Turn_Id>();

    // 当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
    BattleRuntimeContext context;
    // 保留旧回合逻辑的兼容入口。
    readonly LegacyTurnFlow legacyTurnFlow = new LegacyTurnFlow();

    public int Cmp(GameObject left, GameObject right)
    {
        // leftManager：左侧待比较角色的组件。
        Shikimanager leftManager = left == null ? null : left.GetComponent<Shikimanager>();
        // rightManager：右侧待比较角色的组件。
        Shikimanager rightManager = right == null ? null : right.GetComponent<Shikimanager>();
        // leftAlive：左侧角色是否存活。
        bool leftAlive = leftManager != null && leftManager.IsAlive;
        // rightAlive：右侧角色是否存活。
        bool rightAlive = rightManager != null && rightManager.IsAlive;
        if (leftAlive != rightAlive)
        {
            return rightAlive.CompareTo(leftAlive);
        }

        // leftSpeed：左侧单位的速度。
        float leftSpeed = leftManager == null ? 0f : leftManager.EffectiveSpeed;
        // rightSpeed：右侧单位的速度。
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

        // 【主线 5 · 战斗场景装配】arrobjes 是场景里的单位槽位。先从存档填我方，再从关卡填敌方，等双方属性就绪后才按存活状态和有效速度排序。
        // 排序改变数组位置。后续跟踪同一个单位要看注册表中的单位 ID，不能把数组下标一直当成行动顺序。
        BattleTeamLoader.LoadPlayerTeamIntoBattle(arrobjes);
        BattleTeamLoader.LoadSelectedStageEnemies(arrobjes);
        System.Array.Sort(arrobjes, Cmp);
        arrobjes_pub = arrobjes;
        arrobjes_uipub = new int[maxsize_queue];
        ShikiRegistry.Register(arrobjes_pub);
        shikiMap = ShikiRegistry.shikiMap;

        // Create 建立本局的单位索引和行动队列。先订阅 Changed 以接收后续变化，再主动同步一次，让旧界面也能读到开局队列。
        // EnsureExists 把同一份 context 传给状态机。Awake 到此结束，下一步由 Unity 驱动 BattleStateMachine.Update。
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
        // queue：当前操作的行动队列。
        BattleTurnQueue queue = context == null ? null : context.TurnQueue;
        if (queue == null)
        {
            curturn = 0;
            return;
        }

        // i：遍历 queue.Entries 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < queue.Entries.Count; i++)
        {
            // entry：当前遍历的条目。
            TurnEntry entry = queue.Entries[i];
            cur_turns_ids.Add(new Cur_Turn_Id(entry.UnitId, entry.Progress));
            if (arrobjes_uipub != null && i < arrobjes_uipub.Length)
            {
                arrobjes_uipub[i] = entry.UnitId;
            }
        }

        if (arrobjes_uipub != null)
        {
            // i：遍历 arrobjes_uipub 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = queue.Entries.Count; i < arrobjes_uipub.Length; i++)
            {
                arrobjes_uipub[i] = 0;
            }
        }

        // currentId：当前单位的战斗编号。
        int currentId = queue.CurrentUnitId;
        curturn = 0;
        if (arrobjes_pub == null)
        {
            return;
        }

        // i：遍历 arrobjes_pub 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < arrobjes_pub.Length; i++)
        {
            // manager：当前要读取或修改的管理组件。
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
        // i：遍历 arrobjes 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < arrobjes.Length; i++)
        {
            // manager：当前要读取或修改的管理组件。
            Shikimanager manager = arrobjes[i] == null ? null : arrobjes[i].GetComponent<Shikimanager>();
            if (manager != null)
            {
                yield return manager;
            }
        }
    }
}
