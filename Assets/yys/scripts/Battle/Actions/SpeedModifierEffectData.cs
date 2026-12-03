using UnityEngine;

public sealed class SpeedModifierEffectData : SkillEffectData
{
    public int speedDelta;

    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target == null || speedDelta == 0) return;
        BattleEffectResolver.Resolve(new SpeedModifierBattleEffect(
            context.Actor, context.Target, speedDelta, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Speed " + (speedDelta >= 0 ? "+" : string.Empty) + speedDelta;
}
