// 把配置的鬼火增减量转换为资源变更请求。
using UnityEngine;

public sealed class ModifyFireEffectData : SkillEffectData
{
    // 本次增加或扣除的鬼火点数。
    public int fireDelta;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new ModifyFireBattleEffect(
            context.Actor, fireDelta, context.Skill, context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary()
    {
        return "Fire " + (fireDelta >= 0 ? "+" : string.Empty) + fireDelta;
    }
}
