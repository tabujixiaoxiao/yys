// 将协战配置转换为请求，由结算器寻找协战者。
public sealed class AssistAttackEffectData : SkillEffectData
{
    // 主要调用：BattleEffectResolver.Resolve()。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new AssistAttackBattleEffect(
            context.Actor, context.Target, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Random ally assist";
}
