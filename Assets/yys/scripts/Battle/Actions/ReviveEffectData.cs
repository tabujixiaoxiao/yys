// 根据复活配置生成让阵亡目标重新参战的请求。
using UnityEngine;

public sealed class ReviveEffectData : SkillEffectData
{
    // 以最大生命为基准的比例。
    [Range(0.01f, 1f)] public float maxHpRatio = 0.3f;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new ReviveBattleEffect(
            context.Actor, context.Target, maxHpRatio, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Revive " + Mathf.RoundToInt(maxHpRatio * 100f) + "% Max HP";
}
