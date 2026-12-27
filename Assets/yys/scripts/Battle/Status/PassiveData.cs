// 描述被动效果的触发条件和触发后执行的效果。
using System.Collections.Generic;
using UnityEngine;

public enum BattleTriggerType
{
    SkillUsed,
    DamageTaken,
    HpBelow,
    UnitDefeated,
    TurnStarted,
    TurnEnded,
    BuffAdded
}

[CreateAssetMenu(fileName = "NewPassive", menuName = "YYS/Passive Data")]
public class PassiveData : ScriptableObject
{
    // 标识被动配置的编号。
    public string passiveId;
    // 界面展示的被动名称。
    public string passiveName;
    // 哪些战斗事件能够触发这个被动。
    public BattleTriggerType triggerType;
    // 满足条件后触发被动的概率。
    [Range(0f, 1f)] public float chance = 1f;
    // 用于比较生命比例的触发阈值。
    [Range(0f, 1f)] public float hpThreshold = 0.3f;
    // 决定本项效果从谁身上取目标。
    public EffectTargetMode targetMode = EffectTargetMode.Self;
    // 被动触发后追加施放的技能。
    [Tooltip("Optional free skill used by reactions such as counterattacks.")]
    public SkillData reactionSkill;
    // 按配置组合的效果列表，执行时由解析器按顺序逐项处理。
    public List<SkillEffectData> effects = new List<SkillEffectData>();

    // 供界面和日志使用的名称。
    public string DisplayName => string.IsNullOrEmpty(passiveName) ? name : passiveName;
}
