using UnityEngine;
using Yys.Battle.Core;

public static class BattleDamageService
{
    // Compatibility entry points. New battle code submits BattleEffect directly.
    public static int DealDamage(Shikimanager source, Shikimanager target, SkillData skill, int amount)
    {
        return BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, amount, skill)).AppliedValue;
    }

    public static int Heal(Shikimanager source, Shikimanager target, SkillData skill, int amount)
    {
        return BattleEffectResolver.Resolve(new HealBattleEffect(source, target, amount, skill)).AppliedValue;
    }

    internal static BattleEffectResult ResolveDamage(DamageBattleEffect effect)
    {
        Shikimanager target = effect.Target;
        int requested = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        if (target == null || !target.IsAlive || requested <= 0)
            return BattleEffectResult.Failed(effect, "Damage target or value is invalid.");

        BeforeDamageEvent beforeEvent = new BeforeDamageEvent(effect, requested);
        BattleEventBus.Publish(beforeEvent);
        int modified = beforeEvent.Cancelled ? 0 : Mathf.Max(0, beforeEvent.Value);
        int hpBefore = target.HP;
        int remaining = modified;
        BuffController buffs = target.GetComponent<BuffController>();
        if (remaining > 0 && buffs != null) remaining = buffs.AbsorbDamage(remaining);
        int absorbed = modified - remaining;
        int actualDamage = remaining <= 0 ? 0 : Mathf.Max(0, -target.ApplyHpChange(-remaining));
        bool wasDefeated = hpBefore > 0 && !target.IsAlive;

        if (actualDamage > 0)
        {
            BattleEventLog.Record(BattleEventType.Damage, effect.Source, target, effect.SkillSource, actualDamage);
            BattleLogUI.Log(GetName(effect.Source) + " 对 " + target.GetDisplayName() + " 造成 " + actualDamage + " 点伤害");
        }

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

    internal static BattleEffectResult ResolveHeal(HealBattleEffect effect)
    {
        Shikimanager target = effect.Target;
        int amount = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        if (target == null || !target.IsAlive || amount <= 0)
            return BattleEffectResult.Failed(effect, "Heal target or value is invalid.");

        int hpBefore = target.HP;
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
