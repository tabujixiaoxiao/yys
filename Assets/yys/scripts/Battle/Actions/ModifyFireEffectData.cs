using UnityEngine;

public sealed class ModifyFireEffectData : SkillEffectData
{
    public int fireDelta;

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
