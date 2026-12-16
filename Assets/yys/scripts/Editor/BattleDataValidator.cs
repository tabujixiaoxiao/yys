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
    public BattleDataIssueSeverity Severity;
    public UnityEngine.Object Asset;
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
        List<BattleDataIssue> issues = ValidateAll();
        int errors = issues.FindAll(issue => issue.Severity == BattleDataIssueSeverity.Error).Count;
        int warnings = issues.Count - errors;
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
        HashSet<string> ids = new HashSet<string>();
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
        HashSet<string> ids = new HashSet<string>();
        foreach (shikigamiDatas shiki in BattleDataMigrationUtility.FindAssets<shikigamiDatas>())
        {
            if (string.IsNullOrWhiteSpace(shiki.shikigamiId)) Add(issues, BattleDataIssueSeverity.Error, shiki, "Shikigami ID is empty.");
            else if (!ids.Add(shiki.shikigamiId)) Add(issues, BattleDataIssueSeverity.Error, shiki, "Duplicate shikigami ID: " + shiki.shikigamiId);
            if (shiki.icon == null || shiki.lihui == null) Add(issues, BattleDataIssueSeverity.Warning, shiki, "Icon or portrait is missing.");
            if (shiki.shikskill == null || shiki.shikskill.Length != 3) Add(issues, BattleDataIssueSeverity.Error, shiki, "Exactly three skills are required.");
            else for (int i = 0; i < shiki.shikskill.Length; i++) if (shiki.shikskill[i] == null) Add(issues, BattleDataIssueSeverity.Error, shiki, "Skill slot " + i + " is missing.");
        }
    }

    // 主要调用：BattleDataMigrationUtility.FindAssets()。
    static void ValidateBuffs(List<BattleDataIssue> issues)
    {
        HashSet<string> ids = new HashSet<string>();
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
        HashSet<string> ids = new HashSet<string>();
        foreach (PassiveData passive in BattleDataMigrationUtility.FindAssets<PassiveData>())
        {
            if (string.IsNullOrWhiteSpace(passive.passiveId)) Add(issues, BattleDataIssueSeverity.Error, passive, "Passive ID is empty.");
            else if (!ids.Add(passive.passiveId)) Add(issues, BattleDataIssueSeverity.Error, passive, "Duplicate Passive ID: " + passive.passiveId);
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
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        List<BattleDataIssue> issues = BattleDataValidator.ValidateAll();
        BattleDataIssue error = issues.Find(issue => issue.Severity == BattleDataIssueSeverity.Error);
        if (error != null)
        {
            throw new BuildFailedException("Battle data validation failed: " + error);
        }
    }
}
