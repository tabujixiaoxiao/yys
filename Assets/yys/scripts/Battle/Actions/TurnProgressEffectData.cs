using UnityEngine;

public sealed class TurnProgressEffectData : SkillEffectData
{
    [Range(-1f, 1f)] public float progressDelta;

    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target != null)
            BattleEffectResolver.Resolve(new TurnProgressBattleEffect(
                context.Actor, context.Target, progressDelta, context.Skill,
                context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Turn progress " + progressDelta;
}
