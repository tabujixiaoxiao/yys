// 定义各类技能效果共用的目标模式、执行顺序和 Resolve 入口。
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
    // 同一技能内的效果排序值，较小的先执行。
    [Tooltip("Lower values resolve first.")]
    public int executionOrder;
    // 决定本项效果从谁身上取目标。
    public EffectTargetMode targetMode = EffectTargetMode.SelectedTargets;

    public abstract void Resolve(BattleEffectContext context);
    public virtual string GetSummary() => GetType().Name;
}
