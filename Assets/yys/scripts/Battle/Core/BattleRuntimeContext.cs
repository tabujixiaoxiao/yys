// 保存本局的单位、行动队列和鬼火模型，协调它们的更新。
using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleRuntimeContext
{
    static readonly ProfilerMarker QueueRefreshMarker = new ProfilerMarker("YYS.Battle.TurnQueue.Refresh");
    static BattleRuntimeContext current;

    readonly Dictionary<int, Shikimanager> units = new Dictionary<int, Shikimanager>();
    bool turnQueueRebuildRequested;

    public static event Action<BattleRuntimeContext> CurrentChanged;

    public static BattleRuntimeContext Current
    {
        get { return current; }
    }

    public BattleTurnQueue TurnQueue { get; }
    public BattleFireModel Fire { get; private set; }
    public BattleFireModel EnemyFire { get; private set; }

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
        units.TryGetValue(unitId, out Shikimanager unit);
        return unit;
    }

    public Shikimanager GetCurrentActor()
    {
        return GetUnit(TurnQueue.CurrentUnitId);
    }

    public IReadOnlyList<Shikimanager> GetLivingUnits()
    {
        List<Shikimanager> result = new List<Shikimanager>();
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

        BattleFireModel resource = actor.friend ? Fire : EnemyFire;
        if (resource == null) return 0;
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
        List<int> missingIds = new List<int>();
        foreach (KeyValuePair<int, Shikimanager> pair in units)
        {
            if (pair.Value == null)
            {
                missingIds.Add(pair.Key);
            }
        }

        for (int i = 0; i < missingIds.Count; i++)
        {
            units.Remove(missingIds[i]);
        }
    }

    IEnumerable<BattleUnitSnapshot> BuildSnapshots()
    {
        foreach (Shikimanager unit in units.Values)
        {
            if (unit != null)
            {
                yield return new BattleUnitSnapshot(unit.Id, unit.EffectiveSpeed, unit.IsAlive);
            }
        }
    }
}
