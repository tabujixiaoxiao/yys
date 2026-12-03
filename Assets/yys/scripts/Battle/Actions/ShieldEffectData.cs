using UnityEngine;

public sealed class ShieldEffectData : SkillEffectData
{
    public BuffData shieldBuff;
    [Min(1)] public int shieldAmount = 30;

    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target == null || shieldBuff == null) return;
        BattleEffectResolver.Resolve(new ShieldBattleEffect(
            context.Actor, context.Target, shieldBuff, shieldAmount, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Shield " + shieldAmount;
}
