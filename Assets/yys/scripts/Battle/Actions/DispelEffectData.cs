// 把驱散方向与数量上限转换为驱散请求。
using UnityEngine;

public sealed class DispelEffectData : SkillEffectData
{
    public bool removeDebuffs = true;
    [Min(1)] public int maxCount = 1;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target != null)
            BattleEffectResolver.Resolve(new DispelBattleEffect(
                context.Actor, context.Target, removeDebuffs, maxCount, context.Skill,
                context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => removeDebuffs ? "Cleanse " + maxCount : "Dispel " + maxCount;
}
