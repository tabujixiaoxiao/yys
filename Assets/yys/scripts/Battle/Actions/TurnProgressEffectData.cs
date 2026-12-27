// 按配置调整目标的行动进度。
using UnityEngine;

public sealed class TurnProgressEffectData : SkillEffectData
{
    // 本次对行动进度施加的偏移。
    [Range(-1f, 1f)] public float progressDelta;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target != null)
            BattleEffectResolver.Resolve(new TurnProgressBattleEffect(
                context.Actor, context.Target, progressDelta, context.Skill,
                context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Turn progress " + progressDelta;
}
