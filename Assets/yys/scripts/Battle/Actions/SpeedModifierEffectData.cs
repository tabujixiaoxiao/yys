// 根据配置生成速度修正请求，影响后续出手顺序。
using UnityEngine;

public sealed class SpeedModifierEffectData : SkillEffectData
{
    // 本次速度的增减量。
    public int speedDelta;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target == null || speedDelta == 0) return;
        BattleEffectResolver.Resolve(new SpeedModifierBattleEffect(
            context.Actor, context.Target, speedDelta, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Speed " + (speedDelta >= 0 ? "+" : string.Empty) + speedDelta;
}
