// 将协战配置转换为请求，由结算器寻找协战者。
public sealed class AssistAttackEffectData : SkillEffectData
{
    // 主要调用：BattleEffectResolver.Resolve()。
    // 参数 context 携带本次行动者和目标。this 保留这份协战配置，具体由谁出手留给结算器选择。
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new AssistAttackBattleEffect(
            context.Actor, context.Target, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Random ally assist";
}
