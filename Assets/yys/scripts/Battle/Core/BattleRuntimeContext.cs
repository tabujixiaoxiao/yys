// 保存本局的单位、行动队列和鬼火模型，协调它们的更新。
using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleRuntimeContext
{
    // 性能采样标记，RefreshTurnQueue 中的 using 区间对应 Profiler 里的 YYS.Battle.TurnQueue.Refresh。
    static readonly ProfilerMarker QueueRefreshMarker = new ProfilerMarker("YYS.Battle.TurnQueue.Refresh");
    // 静态字段，全局保存当前这一局的引用。Create 替换它，ResetCurrent 将它清空。
    static BattleRuntimeContext current;

    // 按单位 ID 找场景中的角色组件。readonly 固定字典引用，ReplaceUnits 仍可清空并重新填入成员。
    readonly Dictionary<int, Shikimanager> units = new Dictionary<int, Shikimanager>();
    // 速度等属性变化时先置为 true，CompleteTurn 消耗当前排期后再同步快照并清除此标记。
    bool turnQueueRebuildRequested;

    // 事件 CurrentChanged：原生 C# 事件，用 += 订阅、-= 退订。Create 传入新上下文，ResetCurrent 传入 null，回调要处理两种情况。
    public static event Action<BattleRuntimeContext> CurrentChanged;

    // 外部通过类名读取 current，只有 get。开局创建前及清理后都可能读到 null。
    public static BattleRuntimeContext Current
    {
        get { return current; }
    }

    // 保存本局未来的行动排期。构造时创建一次，后续通过队列方法调整顺序，外部不能换掉队列对象。
    public BattleTurnQueue TurnQueue { get; }
    // 我方共享的鬼火模型。private set 限制谁能替换模型，拿到引用后仍能调用 TrySpend 扣火。
    public BattleFireModel Fire { get; private set; }
    // 敌方独立的鬼火模型。行动结束时按 actor.friend 选池，两边分别累计回火进度。
    public BattleFireModel EnemyFire { get; private set; }

    // 向外提供同一份字典的只读视图。调用者能按 ID 找角色，仍可修改角色自身的属性。
    public IReadOnlyDictionary<int, Shikimanager> Units
    {
        get { return units; }
    }

    BattleRuntimeContext(IEnumerable<Shikimanager> battleUnits, int maxQueueEntries)
    {
        TurnQueue = new BattleTurnQueue(maxQueueEntries);
        Fire = new BattleFireModel();
        EnemyFire = new BattleFireModel();
        ReplaceUnits(battleUnits);
        TurnQueue.Reset(BuildSnapshots());
    }

    // 重置上一局的事件与结算状态，建立本局数据，再注册表现、状态和被动监听。
    // 涉及的调用：BattleEffectResolver.Reset()、BattleEventBus.Reset()。
    public static BattleRuntimeContext Create(IEnumerable<Shikimanager> battleUnits, int maxQueueEntries = 80)
    {
        BattleEffectResolver.Reset();
        BattleEventBus.Reset();
        BattleEventBus.ExceptionSink = Debug.LogException;
        current = new BattleRuntimeContext(battleUnits, maxQueueEntries);
        BattleEnemyAI.Reset();
        // 事件总线重置后要为本局重新订阅。看到状态机 Publish 时，可以从下面三个入口分别追踪界面反馈、Buff 处理和被动入队。
        // 例如 TurnStartEvent 的 CanAct 在 BuffController 中被修改，状态机会在回合开始的反应处理完后再读取它。
        BattleFeedbackController.InitializeEventSubscriptions();
        BuffController.InitializeEventSubscriptions();
        BattleTriggerDispatcher.InitializeEventSubscriptions();
        CurrentChanged?.Invoke(current);
        return current;
    }

    // 主要调用：BattleEffectResolver.Reset()、BattleEventBus.Reset()。
    public static void ResetCurrent()
    {
        BattleEffectResolver.Reset();
        BattleEventBus.Reset();
        current = null;
        CurrentChanged?.Invoke(null);
    }

    public void SetFireModel(BattleFireModel fireModel)
    {
        if (fireModel != null)
        {
            Fire = fireModel;
        }
    }

    public Shikimanager GetUnit(int unitId)
    {
        // unit：通过编号或遍历取得的角色引用，可能因查找失败或场景销毁而为空。
        units.TryGetValue(unitId, out Shikimanager unit);
        return unit;
    }

    public Shikimanager GetCurrentActor()
    {
        return GetUnit(TurnQueue.CurrentUnitId);
    }

    public IReadOnlyList<Shikimanager> GetLivingUnits()
    {
        // result：本次查询新建的列表，只收集仍存活的单位。列表中的元素仍指向场景里的角色。
        List<Shikimanager> result = new List<Shikimanager>();
        // unit：通过编号或遍历取得的角色引用，可能因查找失败或场景销毁而为空。
        foreach (Shikimanager unit in units.Values)
        {
            if (unit != null && unit.IsAlive)
            {
                result.Add(unit);
            }
        }

        return result;
    }

    public void RequestTurnQueueRebuild()
    {
        turnQueueRebuildRequested = true;
    }

    // 让行动队列消费本次出手，再同步单位状态。
    // 涉及的调用：BattleTurnQueue.CompleteTurn()、BattleTurnQueue.SyncUnits()。
    public void CompleteTurn(int actorId)
    {
        // 本次行动结束只消耗该单位的一次排期。若速度或成员发生变化，后面的同步还要结合最新快照处理，不能把同一单位的未来回合全部删掉。
        TurnQueue.CompleteTurn(actorId);
        if (turnQueueRebuildRequested)
        {
            TurnQueue.SyncUnits(BuildSnapshots(), true);
            turnQueueRebuildRequested = false;
        }
    }

    // 把现有单位转换为队列模型能读取的快照。
    // 涉及的调用：BattleTurnQueue.SyncUnits()。
    public void RefreshTurnQueue(bool preserveProgress = true)
    {
        using (QueueRefreshMarker.Auto())
        {
            RemoveMissingUnits();
            TurnQueue.SyncUnits(BuildSnapshots(), preserveProgress);
            turnQueueRebuildRequested = false;
        }
    }

    // 从行动队列删除指定单位，不负责销毁场景对象。
    // 涉及的调用：BattleTurnQueue.RemoveUnit()。
    public void RemoveUnit(int unitId)
    {
        TurnQueue.RemoveUnit(unitId);
    }

    // 主要调用：BattleTurnQueue.AdjustProgress()。
    public bool AdjustTurnProgress(int unitId, float delta)
    {
        return TurnQueue.AdjustProgress(unitId, delta);
    }

    // 根据完成行动的单位处理鬼火恢复进度。
    // 涉及的调用：BattleFireModel.CompleteAllyTurn()。
    public int NotifyActionCompleted(Shikimanager actor)
    {
        if (actor == null)
        {
            return 0;
        }

        // resource：这次行动所属阵营的鬼火池，只有这一方的回火进度会前进一步。
        BattleFireModel resource = actor.friend ? Fire : EnemyFire;
        if (resource == null) return 0;
        // recovered：受鬼火上限限制后实际增加的点数，可能小于配置的奖励。
        int recovered = resource.CompleteAllyTurn();
        if (recovered > 0)
        {
            BattleLogUI.Log((actor.friend ? "我方" : "敌方") + "鬼火恢复 +" + recovered +
                "，当前 " + resource.CurrentFire + "/" + resource.MaxFire);
            BattleEventLog.Record(BattleEventType.FireRecovered, actor: actor, value: recovered,
                details: resource.CurrentFire + "/" + resource.MaxFire);
        }

        return recovered;
    }

    public BattleFireModel GetFireModel(Shikimanager actor)
    {
        return actor != null && actor.friend ? Fire : EnemyFire;
    }

    void ReplaceUnits(IEnumerable<Shikimanager> battleUnits)
    {
        units.Clear();
        if (battleUnits == null)
        {
            return;
        }

        // unit：通过编号或遍历取得的角色引用，可能因查找失败或场景销毁而为空。
        foreach (Shikimanager unit in battleUnits)
        {
            if (unit != null)
            {
                units[unit.Id] = unit;
            }
        }
    }

    void RemoveMissingUnits()
    {
        // missingIds：先记下已失效引用的键，遍历结束后再删除，避免一边枚举字典一边改动它。
        List<int> missingIds = new List<int>();
        // pair：字典里的一组单位 ID 和角色引用，Value 失效时暂存它的 Key。
        foreach (KeyValuePair<int, Shikimanager> pair in units)
        {
            if (pair.Value == null)
            {
                missingIds.Add(pair.Key);
            }
        }

        // i：遍历 missingIds 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < missingIds.Count; i++)
        {
            units.Remove(missingIds[i]);
        }
    }

    IEnumerable<BattleUnitSnapshot> BuildSnapshots()
    {
        // unit：通过编号或遍历取得的角色引用，可能因查找失败或场景销毁而为空。
        foreach (Shikimanager unit in units.Values)
        {
            if (unit != null)
            {
                yield return new BattleUnitSnapshot(unit.Id, unit.EffectiveSpeed, unit.IsAlive);
            }
        }
    }
}
