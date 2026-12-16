// 维护单位的状态列表，结算回合效果、护盾吸收、驱散与持续时间。
using System;
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public class BuffController : MonoBehaviour
{
    public static event Action<BuffController> BuffsChanged;

    public Shikimanager owner;
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public IReadOnlyList<ActiveBuff> ActiveBuffs => activeBuffs;
    static IDisposable turnStartSubscription;

    // 主要调用：BattleEventBus.Subscribe()。
    public static void InitializeEventSubscriptions()
    {
        turnStartSubscription?.Dispose();
        turnStartSubscription = BattleEventBus.Subscribe<TurnStartEvent>(OnTurnStart, 100);
    }

    // 在回合开始事件中处理当前单位身上的状态。
    static void OnTurnStart(TurnStartEvent battleEvent)
    {
        if (battleEvent == null || battleEvent.Actor == null) return;
        BuffController controller = battleEvent.Actor.GetComponent<BuffController>();
        if (controller != null) battleEvent.CanAct &= controller.HandleTurnStart();
    }

    void Awake()
    {
        EnsureOwner();
    }

    // 尝试给单位添加状态，具体处理取决于状态配置。
    public void AddBuff(BuffData data, Shikimanager source)
    {
        AddBuff(data, source, 0);
    }

    // 尝试给单位添加状态，具体处理取决于状态配置。
    // 涉及的调用：BattleEventBus.Publish()。
    public void AddBuff(BuffData data, Shikimanager source, int valueOverride)
    {
        EnsureOwner();
        if (data == null || owner == null || !owner.IsAlive)
        {
            return;
        }

        ActiveBuff existing = FindBuff(data);
        if (existing == null)
        {
            ActiveBuff created = new ActiveBuff(data, source, owner, valueOverride);
            activeBuffs.Add(created);
            LogApplied(created, false);
            BattleEventBus.Publish(new BuffAddedEvent(source, owner, data, false,
                created.stackCount, created.value));
            RequestQueueRebuildIfSpeed(data);
            NotifyBuffsChanged();
            return;
        }

        existing.data = data;
        existing.source = source;
        existing.target = owner;
        int incomingValue = valueOverride > 0 ? valueOverride : data.value;
        switch (data.stackPolicy)
        {
            case BuffStackPolicy.AddStacks:
                existing.stackCount = Mathf.Min(Mathf.Max(1, data.maxStacks), existing.stackCount + 1);
                existing.value = incomingValue * existing.stackCount;
                if (data.buffType == BuffType.Shield)
                {
                    existing.shieldRemaining += Mathf.Max(0, incomingValue);
                }
                existing.remainingTurns = Mathf.Max(existing.remainingTurns, Mathf.Max(1, data.durationTurns));
                break;
            case BuffStackPolicy.Replace:
                existing.stackCount = 1;
                existing.value = incomingValue;
                existing.shieldRemaining = data.buffType == BuffType.Shield ? Mathf.Max(0, incomingValue) : 0;
                existing.remainingTurns = Mathf.Max(1, data.durationTurns);
                break;
            default:
                existing.value = incomingValue;
                existing.remainingTurns = Mathf.Max(1, data.durationTurns);
                if (data.buffType == BuffType.Shield)
                {
                    existing.shieldRemaining = Mathf.Max(existing.shieldRemaining, Mathf.Max(0, incomingValue));
                }
                break;
        }

        LogApplied(existing, true);
        BattleEventBus.Publish(new BuffAddedEvent(source, owner, data, true,
            existing.stackCount, existing.value));
        RequestQueueRebuildIfSpeed(data);
        NotifyBuffsChanged();
    }

    // 逐项抵扣护盾，返回仍需扣除的生命伤害。
    // 涉及的调用：BattleEventBus.Publish()。
    public int AbsorbDamage(int incomingDamage)
    {
        int remaining = Mathf.Max(0, incomingDamage);
        for (int i = activeBuffs.Count - 1; i >= 0 && remaining > 0; i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null || buff.data.buffType != BuffType.Shield || buff.shieldRemaining <= 0)
            {
                continue;
            }

            int absorbed = Mathf.Min(remaining, buff.shieldRemaining);
            remaining -= absorbed;
            buff.shieldRemaining -= absorbed;
            BattleLogUI.Log(owner.GetDisplayName() + " 的护盾吸收 " + absorbed + " 点伤害");
            if (buff.shieldRemaining <= 0)
            {
                BattleEventLog.Record(BattleEventType.BuffExpired, buff.source, owner, null, 0, buff.DisplayName);
                BattleEventBus.Publish(new BuffRemovedEvent(buff.source, owner, buff.data, "shield depleted"));
                activeBuffs.RemoveAt(i);
            }
        }

        if (remaining != incomingDamage)
        {
            NotifyBuffsChanged();
        }
        return remaining;
    }

    // 主要调用：BattleEventBus.Publish()。
    public int Dispel(bool removeDebuffs, int maxCount)
    {
        int removed = 0;
        for (int i = activeBuffs.Count - 1; i >= 0 && removed < Mathf.Max(1, maxCount); i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null || !buff.data.dispellable || buff.data.isDebuff != removeDebuffs)
            {
                continue;
            }

            RequestQueueRebuildIfSpeed(buff.data);
            BattleLogUI.Log(owner.GetDisplayName() + " 移除了状态：" + buff.DisplayName);
            BattleEventBus.Publish(new BuffRemovedEvent(buff.source, owner, buff.data, "dispelled"));
            activeBuffs.RemoveAt(i);
            removed++;
        }

        if (removed > 0)
        {
            NotifyBuffsChanged();
        }
        return removed;
    }

    public int GetSpeedModifier()
    {
        int modifier = 0;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                continue;
            }

            if (buff.data.buffType == BuffType.Speed)
            {
                modifier += buff.value;
            }
            else if (buff.data.buffType == BuffType.SpeedUp)
            {
                modifier += Mathf.Abs(buff.value);
            }
            else if (buff.data.buffType == BuffType.SpeedDown)
            {
                modifier -= Mathf.Abs(buff.value);
            }
        }
        return modifier;
    }

    // 处理持续伤害、治疗或控制，并更新状态剩余回合。
    // 涉及的调用：BattleEffectResolver.Resolve()。
    public bool HandleTurnStart()
    {
        EnsureOwner();
        if (owner == null || !owner.IsAlive)
        {
            return false;
        }

        bool canAct = true;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            if (buff.data.buffType == BuffType.DamageOverTime)
            {
                BattleEffectResolver.Resolve(new DamageBattleEffect(
                    buff.source, owner, Mathf.Max(0, buff.value), buff: buff.data));
            }
            else if (buff.data.buffType == BuffType.HealOverTime)
            {
                BattleEffectResolver.Resolve(new HealBattleEffect(
                    buff.source, owner, Mathf.Max(0, buff.value), buff: buff.data));
            }
            else if (buff.data.buffType == BuffType.Stun)
            {
                canAct = false;
                BattleLogUI.Log(owner.GetDisplayName() + " 受到 " + buff.DisplayName + " 影响，无法行动");
            }
        }

        TickDurations();
        return canAct && owner.IsAlive;
    }

    ActiveBuff FindBuff(BuffData data)
    {
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                continue;
            }

            bool sameId = !string.IsNullOrEmpty(data.buffId) && data.buffId == buff.data.buffId;
            if (sameId || (string.IsNullOrEmpty(data.buffId) && buff.data.buffType == data.buffType))
            {
                return buff;
            }
        }
        return null;
    }

    // 更新剩余回合并清理到期状态。
    // 涉及的调用：BattleEventBus.Publish()。
    void TickDurations()
    {
        bool changed = false;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                activeBuffs.RemoveAt(i);
                changed = true;
                continue;
            }

            buff.remainingTurns--;
            changed = true;
            if (buff.remainingTurns <= 0)
            {
                BattleLogUI.Log(owner.GetDisplayName() + " 的 " + buff.DisplayName + " 结束");
                BattleEventLog.Record(BattleEventType.BuffExpired, buff.source, owner, null, 0, buff.DisplayName);
                RequestQueueRebuildIfSpeed(buff.data);
                BattleEventBus.Publish(new BuffRemovedEvent(buff.source, owner, buff.data, "expired"));
                activeBuffs.RemoveAt(i);
            }
        }

        if (changed)
        {
            NotifyBuffsChanged();
        }
    }

    void LogApplied(ActiveBuff buff, bool refreshed)
    {
        string action = refreshed ? "刷新状态：" : "获得状态：";
        BattleLogUI.Log(owner.GetDisplayName() + " " + action + buff.DisplayName);
        BattleEventLog.Record(BattleEventType.BuffApplied, buff.source, owner, null, buff.value,
            buff.DisplayName + (buff.stackCount > 1 ? " x" + buff.stackCount : string.Empty));
    }

    // 主要调用：BattleRuntimeContext.RequestTurnQueueRebuild()、whole_speed.RequestTurnQueueRebuild()。
    void RequestQueueRebuildIfSpeed(BuffData data)
    {
        if (data == null || (data.buffType != BuffType.Speed && data.buffType != BuffType.SpeedUp && data.buffType != BuffType.SpeedDown))
        {
            return;
        }

        if (BattleRuntimeContext.Current != null)
        {
            BattleRuntimeContext.Current.RequestTurnQueueRebuild();
        }
        else
        {
            whole_speed.RequestTurnQueueRebuild();
        }
    }

    void EnsureOwner()
    {
        if (owner == null)
        {
            owner = GetComponent<Shikimanager>();
        }
    }

    void NotifyBuffsChanged()
    {
        BuffsChanged?.Invoke(this);
    }
}
