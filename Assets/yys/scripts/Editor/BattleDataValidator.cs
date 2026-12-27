// 检查技能、式神、状态和被动配置，并在构建前执行校验。
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public enum BattleDataIssueSeverity
{
    Warning,
    Error
}

public sealed class BattleDataIssue
{
    // 校验问题的严重程度。
    public BattleDataIssueSeverity Severity;
    // 被检查的资源对象。
    public UnityEngine.Object Asset;
    // 用于反馈结果或失败原因的文字。
    public string Message;

    public override string ToString()
    {
        return Severity + ": " + (Asset == null ? "<missing>" : Asset.name) + " - " + Message;
    }
}

public static class BattleDataValidator
{
    [MenuItem("YYS/Battle Data/Validate All %&v")]
    public static void ValidateMenu()
    {
        // issues：校验发现的问题集合。
        List<BattleDataIssue> issues = ValidateAll();
        // errors：运行中收集的错误信息。
        int errors = issues.FindAll(issue => issue.Severity == BattleDataIssueSeverity.Error).Count;
        // warnings：检查中收集或统计的警告。
        int warnings = issues.Count - errors;
        // issue：当前展示或处理的校验问题。
        foreach (BattleDataIssue issue in issues)
        {
            if (issue.Severity == BattleDataIssueSeverity.Error)
                Debug.LogError(issue.ToString(), issue.Asset);
            else
                Debug.LogWarning(issue.ToString(), issue.Asset);
        }
        EditorUtility.DisplayDialog("Battle Data Validation",
            "Errors: " + errors + "\nWarnings: " + warnings + "\nAssets checked: 11 shikigami / 33 skills expected.", "OK");
    }

    public static List<BattleDataIssue> ValidateAll()
    {
        // issues：校验发现的问题集合。
        List<BattleDataIssue> issues = new List<BattleDataIssue>();
        ValidateSkills(issues);
        ValidateShikis(issues);
        ValidateBuffs(issues);
        ValidatePassives(issues);
        return issues;
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void ValidateSkills(List<BattleDataIssue> issues)
    {
        // ids：用于查找或去重的编号集合。
        HashSet<string> ids = new HashSet<string>();
        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
        foreach (SkillData skill in BattleDataMigrationUtility.FindAssets<SkillData>())
        {
            if (string.IsNullOrWhiteSpace(skill.skillId)) Add(issues, BattleDataIssueSeverity.Error, skill, "Skill ID is empty.");
            else if (!ids.Add(skill.skillId)) Add(issues, BattleDataIssueSeverity.Error, skill, "Duplicate Skill ID: " + skill.skillId);
            if (skill.icon == null) Add(issues, BattleDataIssueSeverity.Warning, skill, "Icon is missing.");
            if (string.IsNullOrWhiteSpace(skill.skillDescription)) Add(issues, BattleDataIssueSeverity.Warning, skill, "Description is empty.");
            if (!skill.HasEffectPipeline) Add(issues, BattleDataIssueSeverity.Error, skill, "Production skill has no Effects.");
            if (skill.allowLegacyEffects) Add(issues, BattleDataIssueSeverity.Error, skill, "Production skill still enables Legacy fallback.");
            if (skill.cost < 0 || skill.TargetCount < 1) Add(issues, BattleDataIssueSeverity.Error, skill, "Invalid cost or target count.");
            if (skill.effects == null) continue;
            // i：遍历 skill.effects 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < skill.effects.Count; i++)
            {
                if (skill.effects[i] == null) Add(issues, BattleDataIssueSeverity.Error, skill, "Effect slot " + i + " is missing.");
                if (skill.effects[i] is ApplyBuffEffectData apply && apply.buff == null) Add(issues, BattleDataIssueSeverity.Error, skill, "ApplyBuff effect has no BuffData.");
                if (skill.effects[i] is ShieldEffectData shield && shield.shieldBuff == null) Add(issues, BattleDataIssueSeverity.Error, skill, "Shield effect has no shield BuffData.");
                if (skill.effects[i] is MultiHitDamageEffectData multi && (multi.hitCount < 1 || multi.totalDamage < 0)) Add(issues, BattleDataIssueSeverity.Error, skill, "Invalid multi-hit configuration.");
                if (skill.effects[i] is ReviveEffectData revive && revive.maxHpRatio <= 0f) Add(issues, BattleDataIssueSeverity.Error, skill, "Revive ratio must be positive.");
            }
        }
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void ValidateShikis(List<BattleDataIssue> issues)
    {
        // ids：用于查找或去重的编号集合。
        HashSet<string> ids = new HashSet<string>();
        // shiki：正在读取或显示的角色。
        foreach (shikigamiDatas shiki in BattleDataMigrationUtility.FindAssets<shikigamiDatas>())
        {
            if (string.IsNullOrWhiteSpace(shiki.shikigamiId)) Add(issues, BattleDataIssueSeverity.Error, shiki, "Shikigami ID is empty.");
            else if (!ids.Add(shiki.shikigamiId)) Add(issues, BattleDataIssueSeverity.Error, shiki, "Duplicate shikigami ID: " + shiki.shikigamiId);
            if (shiki.icon == null || shiki.lihui == null) Add(issues, BattleDataIssueSeverity.Warning, shiki, "Icon or portrait is missing.");
            if (shiki.shikskill == null || shiki.shikskill.Length != 3) Add(issues, BattleDataIssueSeverity.Error, shiki, "Exactly three skills are required.");
            // i：遍历 shiki.shikskill 时的下标，从当前位置取出本轮要处理的元素。
            else for (int i = 0; i < shiki.shikskill.Length; i++) if (shiki.shikskill[i] == null) Add(issues, BattleDataIssueSeverity.Error, shiki, "Skill slot " + i + " is missing.");
        }
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void ValidateBuffs(List<BattleDataIssue> issues)
    {
        // ids：用于查找或去重的编号集合。
        HashSet<string> ids = new HashSet<string>();
        // buff：本次处理的状态或状态配置。
        foreach (BuffData buff in BattleDataMigrationUtility.FindAssets<BuffData>())
        {
            if (string.IsNullOrWhiteSpace(buff.buffId)) Add(issues, BattleDataIssueSeverity.Error, buff, "Buff ID is empty.");
            else if (!ids.Add(buff.buffId)) Add(issues, BattleDataIssueSeverity.Error, buff, "Duplicate Buff ID: " + buff.buffId);
            if (buff.durationTurns < 1 || buff.maxStacks < 1) Add(issues, BattleDataIssueSeverity.Error, buff, "Duration and max stacks must be positive.");
            if (buff.icon == null) Add(issues, BattleDataIssueSeverity.Warning, buff, "Icon is missing.");
        }
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void ValidatePassives(List<BattleDataIssue> issues)
    {
        // ids：用于查找或去重的编号集合。
        HashSet<string> ids = new HashSet<string>();
        // passive：本次检查或触发的被动配置。
        foreach (PassiveData passive in BattleDataMigrationUtility.FindAssets<PassiveData>())
        {
            if (string.IsNullOrWhiteSpace(passive.passiveId)) Add(issues, BattleDataIssueSeverity.Error, passive, "Passive ID is empty.");
            else if (!ids.Add(passive.passiveId)) Add(issues, BattleDataIssueSeverity.Error, passive, "Duplicate Passive ID: " + passive.passiveId);
            // hasEffects：是否已为技能配置效果。
            bool hasEffects = passive.effects != null && passive.effects.Exists(effect => effect != null);
            if (passive.reactionSkill == null && !hasEffects) Add(issues, BattleDataIssueSeverity.Error, passive, "Passive has no reaction skill or effects.");
            if (passive.triggerType == BattleTriggerType.SkillUsed && passive.reactionSkill != null)
                Add(issues, BattleDataIssueSeverity.Warning, passive, "SkillUsed reaction may create a cycle; runtime chain guard will stop repeats.");
        }
    }

    static void Add(List<BattleDataIssue> issues, BattleDataIssueSeverity severity, UnityEngine.Object asset, string message)
    {
        issues.Add(new BattleDataIssue { Severity = severity, Asset = asset, Message = message });
    }
}

public sealed class BattleDataBuildValidator : IPreprocessBuildWithReport
{
    // 构建回调的执行顺序。
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        // issues：校验发现的问题集合。
        List<BattleDataIssue> issues = BattleDataValidator.ValidateAll();
        // error：调用失败时返回的具体原因。
        BattleDataIssue error = issues.Find(issue => issue.Severity == BattleDataIssueSeverity.Error);
        if (error != null)
        {
            throw new BuildFailedException("Battle data validation failed: " + error);
        }
    }
}
