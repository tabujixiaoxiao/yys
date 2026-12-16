// 把治疗基础值和倍率换算成本次恢复请求。
using UnityEngine;

public sealed class HealEffectData : SkillEffectData
{
    [Min(0)] public int amount;
    [Min(0f)] public float multiplier = 1f;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new HealBattleEffect(
            context.Actor,
            context.Target,
            Mathf.Max(0, Mathf.RoundToInt(amount * Mathf.Max(0f, multiplier))),
            context.Skill,
            passive: context.Passive,
            config: this,
            triggerEvent: context.TriggerEvent));
    }

    public override string GetSummary() => "Heal " + amount + " x" + multiplier;
}
