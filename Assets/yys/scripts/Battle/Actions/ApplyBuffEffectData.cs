// 把技能配置中的状态效果转换为本次施加状态的请求。
using UnityEngine;

public sealed class ApplyBuffEffectData : SkillEffectData
{
    public BuffData buff;
    [Range(0f, 1f)] public float hitRate = 1f;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target == null || buff == null || BattleRandom.Value > Mathf.Clamp01(hitRate)) return;
        BattleEffectResolver.Resolve(new ApplyBuffBattleEffect(
            context.Actor, context.Target, buff, skill: context.Skill,
            passive: context.Passive, config: this, triggerEvent: context.TriggerEvent));
    }

    public override string GetSummary() => "Apply " + (buff == null ? "<missing>" : buff.DisplayName);
}
