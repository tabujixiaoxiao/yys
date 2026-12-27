// 结算伤害与治疗：处理伤害前事件、护盾和实际生命变化。
using UnityEngine;
using Yys.Battle.Core;

public static class BattleDamageService
{
    // 兼容旧伤害入口，把参数封装成伤害效果后交给统一结算器。
    // 涉及的调用：BattleEffectResolver.Resolve()。
    public static int DealDamage(Shikimanager source, Shikimanager target, SkillData skill, int amount)
    {
        return BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, amount, skill)).AppliedValue;
    }

    // 主要调用：BattleEffectResolver.Resolve()。
    public static int Heal(Shikimanager source, Shikimanager target, SkillData skill, int amount)
    {
        return BattleEffectResolver.Resolve(new HealBattleEffect(source, target, amount, skill)).AppliedValue;
    }

    // 先发布伤害前事件，再让护盾抵扣；剩余伤害才会扣血，最后发布结果和死亡事件。
    // 调用 BuffController.AbsorbDamage() 计算剩余伤害，再由 Shikimanager.ApplyHpChange() 修改生命。
    internal static BattleEffectResult ResolveDamage(DamageBattleEffect effect)
    {
        // target：当前操作指向的目标。
        Shikimanager target = effect.Target;
        // requested：进入伤害或治疗结算时请求的原始数量，用来与实际生命变化比较。
        int requested = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        if (target == null || !target.IsAlive || requested <= 0)
            return BattleEffectResult.Failed(effect, "Damage target or value is invalid.");

        // beforeEvent：扣血前交给监听者修改或取消的事件。
        BeforeDamageEvent beforeEvent = new BeforeDamageEvent(effect, requested);
        // 【跟踪一次伤害】先让监听者修改或取消伤害，再用修改后的数值抵扣护盾，最后才调用 ApplyHpChange。
        // 例如修改后伤害为 100、护盾吸收 30、目标剩余 50 点生命，remaining 是 70，actualDamage 只有 50。
        // wasDefeated 检查这一次是否从存活变成死亡。下方先发布伤害结果，再按这个标记决定是否发布死亡事件。
        BattleEventBus.Publish(beforeEvent);
        // modified：处理取消标记并限制负数后的伤害。
        int modified = beforeEvent.Cancelled ? 0 : Mathf.Max(0, beforeEvent.Value);
        // hpBefore：结算前的生命值。
        int hpBefore = target.HP;
        // remaining：护盾结算前先放入修正后的伤害，AbsorbDamage 返回后只剩需要扣血的部分。
        int remaining = modified;
        // buffs：涉及的状态集合。
        BuffController buffs = target.GetComponent<BuffController>();
        if (remaining > 0 && buffs != null) remaining = buffs.AbsorbDamage(remaining);
        // absorbed：这次由护盾抵消的伤害。
        int absorbed = modified - remaining;
        // actualDamage：根据生命值实际减少量计算的伤害，排除溢出部分。
        int actualDamage = remaining <= 0 ? 0 : Mathf.Max(0, -target.ApplyHpChange(-remaining));
        // wasDefeated：这次伤害是否让存活目标倒下。
        bool wasDefeated = hpBefore > 0 && !target.IsAlive;

        if (actualDamage > 0)
        {
            BattleEventLog.Record(BattleEventType.Damage, effect.Source, target, effect.SkillSource, actualDamage);
            BattleLogUI.Log(GetName(effect.Source) + " 对 " + target.GetDisplayName() + " 造成 " + actualDamage + " 点伤害");
        }

        // afterEvent：带有结算结果的事件，供后续被动读取。
        AfterDamageEvent afterEvent = new AfterDamageEvent(
            effect, requested, actualDamage, absorbed, hpBefore, target.HP, wasDefeated);
        BattleEffectResolver.RecordDamageEvents(beforeEvent, afterEvent);
        BattleEventBus.Publish(afterEvent);
        if (wasDefeated)
        {
            BattleEventBus.Publish(new UnitDeathEvent(
                effect.Source, target, effect.SkillSource, actualDamage));
        }
        return new BattleEffectResult(effect, true, requested, actualDamage, absorbed);
    }

    // 以目标实际恢复的生命值记录治疗结果，溢出的部分不计入治疗量。
    // 涉及的调用：Shikimanager.ApplyHpChange()、BattleEventBus.Publish()。
    internal static BattleEffectResult ResolveHeal(HealBattleEffect effect)
    {
        // target：当前操作指向的目标。
        Shikimanager target = effect.Target;
        // amount：这项配置或操作使用的数量。
        int amount = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        if (target == null || !target.IsAlive || amount <= 0)
            return BattleEffectResult.Failed(effect, "Heal target or value is invalid.");

        // hpBefore：结算前的生命值。
        int hpBefore = target.HP;
        // actualHeal：扣除溢出部分后实际恢复的生命值。
        int actualHeal = Mathf.Max(0, target.ApplyHpChange(amount));
        if (actualHeal > 0)
        {
            BattleEventLog.Record(BattleEventType.Heal, effect.Source, target, effect.SkillSource, actualHeal);
            BattleLogUI.Log(GetName(effect.Source) + " 为 " + target.GetDisplayName() + " 恢复 " + actualHeal + " 点生命");
        }
        BattleEventBus.Publish(new AfterHealEvent(effect, amount, actualHeal, hpBefore, target.HP));
        return new BattleEffectResult(effect, true, amount, actualHeal);
    }

    static string GetName(Shikimanager unit)
    {
        return unit == null ? "未知单位" : unit.GetDisplayName();
    }
}
