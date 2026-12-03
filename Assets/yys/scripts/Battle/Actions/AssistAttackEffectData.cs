public sealed class AssistAttackEffectData : SkillEffectData
{
    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new AssistAttackBattleEffect(
            context.Actor, context.Target, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Random ally assist";
}
