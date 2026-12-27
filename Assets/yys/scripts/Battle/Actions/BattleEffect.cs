// 定义一次战斗效果携带的数据，例如来源、目标、伤害或治疗量。
using UnityEngine;

public enum BattleEffectType
{
    Damage,
    Heal,
    ApplyBuff,
    SpeedModifier,
    TurnProgress,
    ModifyFire,
    Shield,
    Dispel,
    Revive,
    AssistAttack,
    MultiHitDamage
}

public abstract class BattleEffect
{
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public Shikimanager Source { get; }
    // 当前操作指向的目标。
    public Shikimanager Target { get; }
    // 解析器据此选择具体的效果处理分支。
    public BattleEffectType EffectType { get; }
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public float Value { get; }
    // 产生效果的技能配置。
    public SkillData SkillSource { get; }
    // 产生效果的状态配置。
    public BuffData BuffSource { get; }
    // 产生效果的被动配置。
    public PassiveData PassiveSource { get; }
    // 产生效果的原始配置对象。
    public SkillEffectData ConfigSource { get; }
    // 触发这次被动的原始事件，供效果选择目标和读取触发条件。
    public BattleTriggerEvent TriggerEvent { get; }

    protected BattleEffect(
        Shikimanager source,
        Shikimanager target,
        BattleEffectType effectType,
        float value,
        SkillData skillSource = null,
        BuffData buffSource = null,
        PassiveData passiveSource = null,
        SkillEffectData configSource = null,
        BattleTriggerEvent triggerEvent = null)
    {
        Source = source;
        Target = target;
        EffectType = effectType;
        Value = value;
        SkillSource = skillSource;
        BuffSource = buffSource;
        PassiveSource = passiveSource;
        ConfigSource = configSource;
        TriggerEvent = triggerEvent;
    }
}

public sealed class DamageBattleEffect : BattleEffect
{
    public DamageBattleEffect(Shikimanager source, Shikimanager target, int amount,
        SkillData skill = null, BuffData buff = null, PassiveData passive = null,
        SkillEffectData config = null, BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.Damage, Mathf.Max(0, amount), skill, buff, passive, config, triggerEvent) { }
}

public sealed class HealBattleEffect : BattleEffect
{
    public HealBattleEffect(Shikimanager source, Shikimanager target, int amount,
        SkillData skill = null, BuffData buff = null, PassiveData passive = null,
        SkillEffectData config = null, BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.Heal, Mathf.Max(0, amount), skill, buff, passive, config, triggerEvent) { }
}

public sealed class ApplyBuffBattleEffect : BattleEffect
{
    // 本次处理的状态或状态配置。
    public BuffData Buff { get; }
    // 本次效果指定的替代数值。
    public int ValueOverride { get; }

    public ApplyBuffBattleEffect(Shikimanager source, Shikimanager target, BuffData buff, int valueOverride = 0,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.ApplyBuff, valueOverride, skill, buff, passive, config, triggerEvent)
    {
        Buff = buff;
        ValueOverride = valueOverride;
    }
}

public sealed class SpeedModifierBattleEffect : BattleEffect
{
    public SpeedModifierBattleEffect(Shikimanager source, Shikimanager target, int delta,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.SpeedModifier, delta, skill, null, passive, config, triggerEvent) { }
}

public sealed class TurnProgressBattleEffect : BattleEffect
{
    public TurnProgressBattleEffect(Shikimanager source, Shikimanager target, float delta,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.TurnProgress, delta, skill, null, passive, config, triggerEvent) { }
}

public sealed class ModifyFireBattleEffect : BattleEffect
{
    public ModifyFireBattleEffect(Shikimanager source, int delta, SkillData skill = null,
        PassiveData passive = null, SkillEffectData config = null, BattleTriggerEvent triggerEvent = null)
        : base(source, source, BattleEffectType.ModifyFire, delta, skill, null, passive, config, triggerEvent) { }
}

public sealed class ShieldBattleEffect : BattleEffect
{
    // 用作护盾的状态配置。
    public BuffData ShieldBuff { get; }

    public ShieldBattleEffect(Shikimanager source, Shikimanager target, BuffData shieldBuff, int amount,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.Shield, Mathf.Max(0, amount), skill, shieldBuff, passive, config, triggerEvent)
    {
        ShieldBuff = shieldBuff;
    }
}

public sealed class DispelBattleEffect : BattleEffect
{
    // 控制驱散时是否移除减益。
    public bool RemoveDebuffs { get; }
    // 单次允许处理的数量上限。
    public int MaxCount { get; }

    public DispelBattleEffect(Shikimanager source, Shikimanager target, bool removeDebuffs, int maxCount,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.Dispel, Mathf.Max(1, maxCount), skill, null, passive, config, triggerEvent)
    {
        RemoveDebuffs = removeDebuffs;
        MaxCount = Mathf.Max(1, maxCount);
    }
}

public sealed class ReviveBattleEffect : BattleEffect
{
    // 以最大生命为基准的比例。
    public float MaxHpRatio { get; }

    public ReviveBattleEffect(Shikimanager source, Shikimanager target, float maxHpRatio,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.Revive, Mathf.Clamp01(maxHpRatio), skill, null, passive, config, triggerEvent)
    {
        MaxHpRatio = Mathf.Clamp01(maxHpRatio);
    }
}

public sealed class MultiHitDamageBattleEffect : BattleEffect
{
    // 一次技能要结算的命中段数。
    public int HitCount { get; }

    public MultiHitDamageBattleEffect(Shikimanager source, Shikimanager target, int totalDamage, int hitCount,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.MultiHitDamage, Mathf.Max(0, totalDamage), skill, null, passive, config, triggerEvent)
    {
        HitCount = Mathf.Max(1, hitCount);
    }
}

public sealed class AssistAttackBattleEffect : BattleEffect
{
    public AssistAttackBattleEffect(Shikimanager source, Shikimanager target,
        SkillData skill = null, PassiveData passive = null, SkillEffectData config = null,
        BattleTriggerEvent triggerEvent = null)
        : base(source, target, BattleEffectType.AssistAttack, 0f, skill, null, passive, config, triggerEvent) { }
}
