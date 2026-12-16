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
    public string passiveId;
    public string passiveName;
    public BattleTriggerType triggerType;
    [Range(0f, 1f)] public float chance = 1f;
    [Range(0f, 1f)] public float hpThreshold = 0.3f;
    public EffectTargetMode targetMode = EffectTargetMode.Self;
    [Tooltip("Optional free skill used by reactions such as counterattacks.")]
    public SkillData reactionSkill;
    public List<SkillEffectData> effects = new List<SkillEffectData>();

    public string DisplayName => string.IsNullOrEmpty(passiveName) ? name : passiveName;
}
