// 定义 SkillData 技能配置，并提供伤害、治疗和目标范围的查询方法。
using UnityEngine;

using System.Collections.Generic;

public enum TargetType
{
    EnemySingle,
    AllySingle,
    Self,
    Frinedsingle,
    zero
}

public enum SkillRange
{
    Auto,
    Enemy,
    Friendly,
    Self,
    All
}

[CreateAssetMenu(fileName = "NewSkill", menuName = "YYS/Skill Data")]
public class SkillData : ScriptableObject
{
    [Header("Basic Config")]
    public string skillId;
    public string skillName;
    [TextArea] public string skillDescription;
    public Sprite icon;
    public int counts = 1;
    public int cost;
    public TargetType targetType;

    [Header("Target Config")]
    public SkillRange effectRange = SkillRange.Auto;
    [Tooltip("Legacy range field. Keep it for existing assets; effectRange is preferred when not Auto.")]
    public string range;

    [Header("Effect Values")]
    public int damage;
    [Min(0f)] public float damageMultiplier = 1f;
    public int heal;
    [Min(0f)] public float healMultiplier = 1f;
    [Range(0f, 1f)] public float pullBarPercent;
    [Range(0f, 1f)] public float pushBarPercent;
    public int speedBuffValue;

    [Header("Buff Config")]
    public BuffData[] buffsToApply;
    [Range(0f, 1f)] public float buffHitRate = 1f;

    [Header("Effect Pipeline")]
    [Tooltip("Ordered effect sub-assets used by the battle runtime.")]
    public List<SkillEffectData> effects = new List<SkillEffectData>();
    [Tooltip("Explicit compatibility switch for old test assets. Production skills keep this disabled.")]
    public bool allowLegacyEffects;

    public bool HasEffectPipeline
    {
        get { return effects != null && effects.Exists(effect => effect != null); }
    }

    public string DisplayName
    {
        get { return string.IsNullOrEmpty(skillName) ? name : skillName; }
    }

    public int TargetCount
    {
        get { return Mathf.Max(1, counts); }
    }

    public int GetDamageValue()
    {
        float multiplier = damageMultiplier <= 0f ? 1f : damageMultiplier;
        return Mathf.RoundToInt(damage * multiplier);
    }

    public int GetHealValue()
    {
        float multiplier = healMultiplier <= 0f ? 1f : healMultiplier;
        return Mathf.RoundToInt(heal * multiplier);
    }

    public string GetRangeKey()
    {
        if (effectRange != SkillRange.Auto)
        {
            return effectRange.ToString();
        }

        if (!string.IsNullOrEmpty(range))
        {
            return range.Trim();
        }

        if (targetType == TargetType.Self)
        {
            return "Self";
        }

        if (targetType == TargetType.AllySingle ||
            targetType == TargetType.Frinedsingle)
        {
            return "Friendly";
        }

        if (targetType == TargetType.EnemySingle)
        {
            return "Enemy";
        }

        return "All";
    }
}
