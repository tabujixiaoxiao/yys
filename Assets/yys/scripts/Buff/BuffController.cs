using System;
using System.Collections.Generic;
using UnityEngine;

// 挂在每个战斗单位上，统一管理该单位身上的 Buff/Debuff。
public class BuffController : MonoBehaviour
{
    public static event Action<BuffController> BuffsChanged;

    public Shikimanager owner;
    public List<ActiveBuff> activeBuffs = new List<ActiveBuff>();

    public IReadOnlyList<ActiveBuff> ActiveBuffs
    {
        get { return activeBuffs; }
    }

    void Awake()
    {
        EnsureOwner();
    }

    public void AddBuff(BuffData data, Shikimanager source)
    {
        if (data == null)
        {
            return;
        }

        EnsureOwner();
        if (owner == null || !owner.IsAlive)
        {
            return;
        }

        // 第一版同类型不叠层：再次获得同类型 Buff 时刷新持续时间和数值。
        ActiveBuff existing = FindBuff(data.buffType);
        if (existing != null)
        {
            existing.data = data;
            existing.source = source;
            existing.target = owner;
            existing.remainingTurns = Mathf.Max(1, data.durationTurns);
            existing.value = data.value;
            BattleLogUI.Log(owner.GetDisplayName() + " 的 " + existing.DisplayName + " 已刷新");
            RequestQueueRebuildIfSpeed(data);
            NotifyBuffsChanged();
            return;
        }

        ActiveBuff activeBuff = new ActiveBuff(data, source, owner);
        activeBuff.remainingTurns = Mathf.Max(1, activeBuff.remainingTurns);
        activeBuffs.Add(activeBuff);
        BattleLogUI.Log(owner.GetDisplayName() + " 获得状态：" + activeBuff.DisplayName);
        RequestQueueRebuildIfSpeed(data);
        NotifyBuffsChanged();
    }

    public int GetSpeedModifier()
    {
        int modifier = 0;
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff != null && buff.data != null)
            {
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
        }

        return modifier;
    }

    // 返回 false 表示本回合被控制，需要跳过行动。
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
                ApplyDamage(buff);
            }
            else if (buff.data.buffType == BuffType.HealOverTime)
            {
                ApplyHeal(buff);
            }
            else if (buff.data.buffType == BuffType.Stun)
            {
                canAct = false;
                BattleLogUI.Log(owner.GetDisplayName() + " 受到 " + buff.DisplayName + " 影响，无法行动");
            }
        }

        // 持续时间按“目标自己的行动回合”递减，所以在行动开始结算后统一扣 1。
        TickDurations();
        return canAct && owner.IsAlive;
    }

    ActiveBuff FindBuff(BuffType buffType)
    {
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff != null && buff.data != null && buff.data.buffType == buffType)
            {
                return buff;
            }
        }

        return null;
    }

    void ApplyDamage(ActiveBuff buff)
    {
        int damage = Mathf.Max(0, buff.value);
        if (damage <= 0)
        {
            return;
        }

        int actualDamage = Mathf.Max(0, -owner.ApplyHpChange(-damage));
        if (actualDamage > 0)
        {
            BattleLogUI.Log(owner.GetDisplayName() + " 受到 " + buff.DisplayName + "，损失 " + actualDamage + " 点生命");
        }

        CheckBattleResult();
    }

    void ApplyHeal(ActiveBuff buff)
    {
        int heal = Mathf.Max(0, buff.value);
        if (heal <= 0)
        {
            return;
        }

        int actualHeal = Mathf.Max(0, owner.ApplyHpChange(heal));
        if (actualHeal > 0)
        {
            BattleLogUI.Log(owner.GetDisplayName() + " 受到 " + buff.DisplayName + "，恢复 " + actualHeal + " 点生命");
        }
    }

    void TickDurations()
    {
        bool changed = activeBuffs.Count > 0;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff buff = activeBuffs[i];
            if (buff == null || buff.data == null)
            {
                activeBuffs.RemoveAt(i);
                continue;
            }

            buff.remainingTurns--;
            if (buff.remainingTurns <= 0)
            {
                BattleLogUI.Log(owner.GetDisplayName() + " 的 " + buff.DisplayName + " 结束");
                RequestQueueRebuildIfSpeed(buff.data);
                activeBuffs.RemoveAt(i);
            }
        }

        if (changed)
        {
            NotifyBuffsChanged();
        }
    }

    void RequestQueueRebuildIfSpeed(BuffData data)
    {
        if (data != null && IsSpeedBuff(data.buffType))
        {
            whole_speed.RequestTurnQueueRebuild();
        }
    }

    bool IsSpeedBuff(BuffType buffType)
    {
        return buffType == BuffType.Speed ||
            buffType == BuffType.SpeedUp ||
            buffType == BuffType.SpeedDown;
    }

    void CheckBattleResult()
    {
        if (skills_active.battleEnded)
        {
            return;
        }

        if (BattleResultController.CheckBattleResult(out bool allyVictory))
        {
            skills_active.EndBattle(allyVictory ? "我方胜利" : "敌方胜利");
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
