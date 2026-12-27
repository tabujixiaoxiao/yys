// 根据配置生成给目标附加护盾的请求。
using UnityEngine;

public sealed class ShieldEffectData : SkillEffectData
{
    // 用作护盾的状态配置。
    public BuffData shieldBuff;
    // 护盾可吸收的伤害额度。
    [Min(1)] public int shieldAmount = 30;

    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        if (context.Target == null || shieldBuff == null) return;
        BattleEffectResolver.Resolve(new ShieldBattleEffect(
            context.Actor, context.Target, shieldBuff, shieldAmount, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Shield " + shieldAmount;
}
