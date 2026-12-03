using UnityEngine;

public enum EffectTargetMode
{
    SelectedTargets,
    Self,
    EventActor,
    EventTarget,
    LowestHpAlly,
    RandomEnemy
}

public abstract class SkillEffectData : ScriptableObject
{
    [Tooltip("Lower values resolve first.")]
    public int executionOrder;
    public EffectTargetMode targetMode = EffectTargetMode.SelectedTargets;

    public abstract void Resolve(BattleEffectContext context);
    public virtual string GetSummary() => GetType().Name;
}
