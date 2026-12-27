// 把驱散方向与数量上限转换为驱散请求。
using UnityEngine;

public sealed class DispelEffectData : SkillEffectData
{
    // 控制驱散时是否移除减益。
    public bool removeDebuffs = true;
    // 单次允许处理的数量上限。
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
