using UnityEngine;

public sealed class DispelEffectData : SkillEffectData
{
    public bool removeDebuffs = true;
    [Min(1)] public int maxCount = 1;

    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target != null)
            BattleEffectResolver.Resolve(new DispelBattleEffect(
                context.Actor, context.Target, removeDebuffs, maxCount, context.Skill,
                context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => removeDebuffs ? "Cleanse " + maxCount : "Dispel " + maxCount;
}
