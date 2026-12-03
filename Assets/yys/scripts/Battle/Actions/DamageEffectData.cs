using UnityEngine;

public sealed class DamageEffectData : SkillEffectData
{
    [Min(0)] public int amount;
    [Min(0f)] public float multiplier = 1f;

    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new DamageBattleEffect(
            context.Actor,
            context.Target,
            Mathf.Max(0, Mathf.RoundToInt(amount * Mathf.Max(0f, multiplier))),
            context.Skill,
            passive: context.Passive,
            config: this,
            triggerEvent: context.TriggerEvent));
    }

    public override string GetSummary() => "Damage " + amount + " x" + multiplier;
}
