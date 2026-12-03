using UnityEngine;

public sealed class ReviveEffectData : SkillEffectData
{
    [Range(0.01f, 1f)] public float maxHpRatio = 0.3f;

    public override void Resolve(BattleEffectContext context)
    {
        BattleEffectResolver.Resolve(new ReviveBattleEffect(
            context.Actor, context.Target, maxHpRatio, context.Skill,
            context.Passive, this, context.TriggerEvent));
    }

    public override string GetSummary() => "Revive " + Mathf.RoundToInt(maxHpRatio * 100f) + "% Max HP";
}
