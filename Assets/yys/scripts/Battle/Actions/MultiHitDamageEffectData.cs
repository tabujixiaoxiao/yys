// 将连击配置转换为多段伤害请求。
using UnityEngine;

public sealed class MultiHitDamageEffectData : SkillEffectData
{
    // 多段攻击要分配的总伤害。
    [Min(0)] public int totalDamage = 30;
    // 一次技能要结算的命中段数。
    [Min(1)] public int hitCount = 3;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new MultiHitDamageBattleEffect(
            context.Actor, context.Target, totalDamage, hitCount, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Multi-hit " + totalDamage + " / " + Mathf.Max(1, hitCount);
}
