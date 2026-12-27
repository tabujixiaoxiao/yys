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
    // 技能配置编号。
    [Header("Basic Config")]
    public string skillId;
    // 技能显示名。
    public string skillName;
    // 界面展示的技能说明。
    [TextArea] public string skillDescription;
    // 界面展示该配置时使用的图标。
    public Sprite icon;
    // 技能配置中的数量参数。
    public int counts = 1;
    // 施放技能要消耗的鬼火。
    public int cost;
    // 技能允许选取的目标类别。
    public TargetType targetType;

    // 效果作用的范围配置。
    [Header("Target Config")]
    public SkillRange effectRange = SkillRange.Auto;
    // 技能选择目标的范围。
    [Tooltip("Legacy range field. Keep it for existing assets; effectRange is preferred when not Auto.")]
    public string range;

    // 伤害数值。
    [Header("Effect Values")]
    public int damage;
    // 计算伤害使用的倍率。
    [Min(0f)] public float damageMultiplier = 1f;
    // 治疗量。
    public int heal;
    // 计算治疗使用的倍率。
    [Min(0f)] public float healMultiplier = 1f;
    // 向前推进行动条的比例。
    [Range(0f, 1f)] public float pullBarPercent;
    // 使目标行动延后的比例。
    [Range(0f, 1f)] public float pushBarPercent;
    // 速度状态提供的修正值。
    public int speedBuffValue;

    // 使用技能时要附加的状态列表。
    [Header("Buff Config")]
    public BuffData[] buffsToApply;
    // 附加状态的命中概率。
    [Range(0f, 1f)] public float buffHitRate = 1f;

    // 按配置组合的效果列表，执行时由解析器按顺序逐项处理。
    [Header("Effect Pipeline")]
    [Tooltip("Ordered effect sub-assets used by the battle runtime.")]
    public List<SkillEffectData> effects = new List<SkillEffectData>();
    // 没有配置效果列表时是否允许运行旧版逻辑。
    [Tooltip("Explicit compatibility switch for old test assets. Production skills keep this disabled.")]
    public bool allowLegacyEffects;

    // 解析技能时是否走效果列表分支。
    public bool HasEffectPipeline
    {
        get { return effects != null && effects.Exists(effect => effect != null); }
    }

    // 供界面和日志使用的名称。
    public string DisplayName
    {
        get { return string.IsNullOrEmpty(skillName) ? name : skillName; }
    }

    // 本次技能最多选取的目标数量。
    public int TargetCount
    {
        get { return Mathf.Max(1, counts); }
    }

    public int GetDamageValue()
    {
        // multiplier：基础数值参与结算时使用的倍率。
        float multiplier = damageMultiplier <= 0f ? 1f : damageMultiplier;
        // multiplier：基础数值参与结算时使用的倍率。
        return Mathf.RoundToInt(damage * multiplier);
    }

    public int GetHealValue()
    {
        // multiplier：基础数值参与结算时使用的倍率。
        float multiplier = healMultiplier <= 0f ? 1f : healMultiplier;
        // multiplier：基础数值参与结算时使用的倍率。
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
