// 预览或迁移旧技能配置，将旧字段转换为效果子资源。
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BattleDataMigrationUtility
{
    // 演示数据所在的根目录。
    const string DemoRoot = "Assets/yys/GameData/ShikigamiData";
    // 记录上次迁移版本的键。
    const string MigrationVersionKey = "YYS.BattleDataMigrationVersion";
    // 当前工具支持的数据迁移版本。
    const int CurrentMigrationVersion = 4;

    static BattleDataMigrationUtility()
    {
        EditorApplication.delayCall += AutoMigrateOnce;
    }

    [MenuItem("YYS/Battle Data/Preview Legacy Skill Migration")]
    public static void PreviewMigration()
    {
        // report：本次验证收集的报告。
        List<string> report = BuildMigrationReport();
        Debug.Log("Skill migration preview\n" + string.Join("\n", report));
        EditorUtility.DisplayDialog("Skill Migration Preview",
            report.Count == 0 ? "All skills already use the effect pipeline." : string.Join("\n", report), "OK");
    }

    [MenuItem("YYS/Battle Data/Migrate Legacy Skills")]
    public static void MigrateAllMenu()
    {
        MigrateAll(true);
    }

    public static List<string> BuildMigrationReport()
    {
        // report：本次验证收集的报告。
        List<string> report = new List<string>();
        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
        foreach (SkillData skill in FindAssets<SkillData>())
        {
            if (skill != null && !skill.HasEffectPipeline)
            {
                report.Add(skill.name + ": " + DescribeLegacyEffects(skill));
            }
        }
        return report;
    }

    public static int MigrateAll(bool configureDemo)
    {
        // migrated：迁移操作的处理结果。
        int migrated = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
            foreach (SkillData skill in FindAssets<SkillData>())
            {
                if (skill == null)
                {
                    continue;
                }
                if (string.IsNullOrEmpty(skill.skillId))
                {
                    skill.skillId = skill.name;
                    EditorUtility.SetDirty(skill);
                }
                if (string.IsNullOrWhiteSpace(skill.skillDescription))
                {
                    skill.skillDescription = skill.DisplayName;
                    EditorUtility.SetDirty(skill);
                }
                if (!skill.HasEffectPipeline && MigrateSkill(skill))
                {
                    migrated++;
                }
            }

            // buff：本次处理的状态或状态配置。
            foreach (BuffData buff in FindAssets<BuffData>())
            {
                if (buff != null && string.IsNullOrEmpty(buff.buffId))
                {
                    buff.buffId = buff.name;
                    EditorUtility.SetDirty(buff);
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        if (configureDemo)
        {
            ConfigureDemoContent();
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Migrated " + migrated + " legacy skills to the effect pipeline.");
        return migrated;
    }

    // 将旧技能字段迁入显式效果列表，保留空技能原有的行为。
    public static bool MigrateSkill(SkillData skill)
    {
        if (skill == null || skill.HasEffectPipeline)
        {
            return false;
        }

        // changed：记录变化或通知订阅者刷新。
        bool changed = false;
        if (skill.damage != 0)
        {
            // effect：当前要解析或记录的单项效果。
            DamageEffectData effect = AddEffect<DamageEffectData>(skill, "Damage");
            effect.amount = Mathf.Max(0, skill.damage);
            effect.multiplier = skill.damageMultiplier <= 0f ? 1f : skill.damageMultiplier;
            changed = true;
        }
        if (skill.heal != 0)
        {
            // effect：当前要解析或记录的单项效果。
            HealEffectData effect = AddEffect<HealEffectData>(skill, "Heal");
            effect.amount = Mathf.Max(0, skill.heal);
            effect.multiplier = skill.healMultiplier <= 0f ? 1f : skill.healMultiplier;
            changed = true;
        }

        // progress：当前进度值。
        float progress = skill.pullBarPercent - skill.pushBarPercent;
        if (!Mathf.Approximately(progress, 0f))
        {
            // effect：当前要解析或记录的单项效果。
            TurnProgressEffectData effect = AddEffect<TurnProgressEffectData>(skill, "TurnProgress");
            effect.progressDelta = progress;
            changed = true;
        }
        if (skill.speedBuffValue != 0)
        {
            // effect：当前要解析或记录的单项效果。
            SpeedModifierEffectData effect = AddEffect<SpeedModifierEffectData>(skill, "Speed");
            effect.speedDelta = skill.speedBuffValue;
            changed = true;
        }
        if (skill.buffsToApply != null)
        {
            // i：遍历 skill.buffsToApply 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < skill.buffsToApply.Length; i++)
            {
                if (skill.buffsToApply[i] == null)
                {
                    continue;
                }
                // effect：当前要解析或记录的单项效果。
                ApplyBuffEffectData effect = AddEffect<ApplyBuffEffectData>(skill, "Buff" + i);
                effect.buff = skill.buffsToApply[i];
                effect.hitRate = skill.buffHitRate;
                changed = true;
            }
        }

        // 没有可迁移效果的普通空技能使用零伤害占位，避免改变结算结果。
        if (!changed && skill.name != "name10_skill2" && skill.name != "name10_skill3")
        {
            // effect：当前要解析或记录的单项效果。
            DamageEffectData effect = AddEffect<DamageEffectData>(skill, "Damage");
            effect.amount = 0;
            effect.multiplier = 1f;
            changed = true;
        }

        if (changed)
        {
            skill.allowLegacyEffects = false;
            EditorUtility.SetDirty(skill);
        }
        return changed;
    }

    public static T AddEffect<T>(SkillData skill, string suffix) where T : SkillEffectData
    {
        // effect：当前要解析或记录的单项效果。
        T effect = ScriptableObject.CreateInstance<T>();
        effect.name = skill.name + "_" + suffix;
        effect.executionOrder = skill.effects == null ? 0 : skill.effects.Count * 10;
        effect.hideFlags = HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(effect, skill);
        if (skill.effects == null)
        {
            skill.effects = new List<SkillEffectData>();
        }
        skill.effects.Add(effect);
        EditorUtility.SetDirty(effect);
        EditorUtility.SetDirty(skill);
        return effect;
    }

    public static SkillEffectData DuplicateEffect(SkillData skill, SkillEffectData source)
    {
        if (skill == null || source == null)
        {
            return null;
        }
        // copy：从原始配置复制出的对象。
        SkillEffectData copy = Object.Instantiate(source);
        copy.name = source.name + "_Copy";
        copy.hideFlags = HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(copy, skill);
        skill.effects.Add(copy);
        EditorUtility.SetDirty(copy);
        EditorUtility.SetDirty(skill);
        AssetDatabase.SaveAssets();
        return copy;
    }

    public static void RemoveEffect(SkillData skill, SkillEffectData effect)
    {
        if (skill == null || effect == null)
        {
            return;
        }
        skill.effects.Remove(effect);
        Object.DestroyImmediate(effect, true);
        EditorUtility.SetDirty(skill);
        AssetDatabase.SaveAssets();
    }

    static void AutoMigrateOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            return;
        }
        if (EditorPrefs.GetInt(MigrationVersionKey, 0) < CurrentMigrationVersion)
        {
            MigrateAll(true);
            EditorPrefs.SetInt(MigrationVersionKey, CurrentMigrationVersion);
        }
    }

    [MenuItem("YYS/Battle Data/Rebuild Effect Sub-assets")]
    public static void RebuildAllEffectSubAssets()
    {
        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
        foreach (SkillData skill in FindAssets<SkillData>())
        {
            if (skill == null) continue;
            // subAssets：主资源文件内包含的子资源。
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(skill));
            // i：遍历 subAssets 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is SkillEffectData effect)
                {
                    Object.DestroyImmediate(effect, true);
                }
            }
            if (skill.effects == null) skill.effects = new List<SkillEffectData>();
            else skill.effects.Clear();
            EditorUtility.SetDirty(skill);
        }
        AssetDatabase.SaveAssets();
        MigrateAll(true);
    }

    // 主要调用：skilldata.cs 中的 SkillData.GetDamageValue()。
    static void ConfigureDemoContent()
    {
        // name10Skill1：角色 10 的技能槽 1 配置。
        SkillData name10Skill1 = FindByName<SkillData>("name10_skill1");
        // name10Skill2：角色 10 的技能槽 2 配置。
        SkillData name10Skill2 = FindByName<SkillData>("name10_skill2");
        // name10Skill3：角色 10 的技能槽 3 配置。
        SkillData name10Skill3 = FindByName<SkillData>("name10_skill3");
        // name11Skill1：角色 11 的技能槽 1 配置。
        SkillData name11Skill1 = FindByName<SkillData>("name11_skill1");
        // name11Skill2：角色 11 的技能槽 2 配置。
        SkillData name11Skill2 = FindByName<SkillData>("name11_skill2");
        // name11Skill3：角色 11 的技能槽 3 配置。
        SkillData name11Skill3 = FindByName<SkillData>("name11_skill3");
        // name10：迁移时按资源名找到的第 10 号角色配置。
        shikigamiDatas name10 = FindByName<shikigamiDatas>("name10");

        EnsureDamage(name10Skill1, 24);
        EnsureDamage(name11Skill1, 20);

        if (name10Skill2 != null && !HasEffect<MultiHitDamageEffectData>(name10Skill2))
        {
            name10Skill2.effectRange = SkillRange.Enemy;
            name10Skill2.targetType = TargetType.EnemySingle;
            // multiHit：配置多段伤害的效果对象。
            MultiHitDamageEffectData multiHit = AddEffect<MultiHitDamageEffectData>(name10Skill2, "MultiHit");
            multiHit.totalDamage = Mathf.Max(30, name10Skill2.GetDamageValue());
            multiHit.hitCount = 3;
        }
        if (name10Skill3 != null && !HasEffect<AssistAttackEffectData>(name10Skill3))
        {
            name10Skill3.effectRange = SkillRange.Enemy;
            name10Skill3.targetType = TargetType.EnemySingle;
            // assist：本次验证使用的协战效果。
            AssistAttackEffectData assist = AddEffect<AssistAttackEffectData>(name10Skill3, "Assist");
            assist.executionOrder = 0;
        }

        // shieldBuff：用作护盾的状态配置。
        BuffData shieldBuff = EnsureShieldBuff(name11Skill2);
        if (name11Skill2 != null && !HasEffect<ShieldEffectData>(name11Skill2))
        {
            name11Skill2.effectRange = SkillRange.Friendly;
            name11Skill2.targetType = TargetType.AllySingle;
            name11Skill2.cost = 2;
            // shield：护盾数值。
            ShieldEffectData shield = AddEffect<ShieldEffectData>(name11Skill2, "Shield");
            shield.shieldBuff = shieldBuff;
            shield.shieldAmount = 45;
        }
        if (name11Skill3 != null)
        {
            name11Skill3.effectRange = SkillRange.Friendly;
            name11Skill3.targetType = TargetType.AllySingle;
            // dispel：移除增益的效果记录。
            DispelEffectData dispel = GetEffect<DispelEffectData>(name11Skill3);
            if (dispel == null) dispel = AddEffect<DispelEffectData>(name11Skill3, "Dispel");
            dispel.removeDebuffs = true;
            dispel.maxCount = 2;
            if (!HasEffect<ReviveEffectData>(name11Skill3))
            {
                // revive：复活相关的效果记录。
                ReviveEffectData revive = AddEffect<ReviveEffectData>(name11Skill3, "Revive");
                revive.maxHpRatio = 0.3f;
            }
        }

        SetLegacyDisabled(name10Skill1, name10Skill2, name10Skill3, name11Skill1, name11Skill2, name11Skill3);

        if (name10 != null && name10Skill1 != null && (name10.passives == null || name10.passives.Length == 0))
        {
            Directory.CreateDirectory(DemoRoot + "/PassiveData");
            // passive：本次检查或触发的被动配置。
            PassiveData passive = ScriptableObject.CreateInstance<PassiveData>();
            passive.name = "name10_counter";
            passive.passiveId = "name10_counter";
            passive.passiveName = "受击反击";
            passive.triggerType = BattleTriggerType.DamageTaken;
            passive.targetMode = EffectTargetMode.EventActor;
            passive.reactionSkill = name10Skill1;
            AssetDatabase.CreateAsset(passive, DemoRoot + "/PassiveData/name10_counter.asset");
            name10.passives = new[] { passive };
            EditorUtility.SetDirty(name10);
        }
    }

    static void EnsureDamage(SkillData skill, int amount)
    {
        if (skill == null || HasEffect<DamageEffectData>(skill))
        {
            return;
        }
        // damage：伤害数值。
        DamageEffectData damage = AddEffect<DamageEffectData>(skill, "Damage");
        damage.amount = amount;
        damage.multiplier = 1f;
    }

    static BuffData EnsureShieldBuff(SkillData iconSource)
    {
        // existing：已经存在、可检查或复用的项。
        BuffData existing = FindByName<BuffData>("shield");
        if (existing != null)
        {
            return existing;
        }

        // shield：护盾数值。
        BuffData shield = ScriptableObject.CreateInstance<BuffData>();
        shield.name = "shield";
        shield.buffId = "shield";
        shield.buffName = "护盾";
        shield.buffType = BuffType.Shield;
        shield.icon = iconSource == null ? null : iconSource.icon;
        shield.value = 45;
        shield.durationTurns = 2;
        shield.maxStacks = 1;
        shield.stackPolicy = BuffStackPolicy.RefreshDuration;
        shield.dispellable = true;
        AssetDatabase.CreateAsset(shield, DemoRoot + "/buffdata/shield.asset");
        return shield;
    }

    static bool HasEffect<T>(SkillData skill) where T : SkillEffectData
    {
        if (skill == null || skill.effects == null)
        {
            return false;
        }
        // i：遍历 skill.effects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skill.effects.Count; i++)
        {
            if (skill.effects[i] is T)
            {
                return true;
            }
        }
        return false;
    }

    static T GetEffect<T>(SkillData skill) where T : SkillEffectData
    {
        if (skill == null || skill.effects == null) return null;
        // i：遍历 skill.effects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skill.effects.Count; i++)
        {
            if (skill.effects[i] is T effect) return effect;
        }
        return null;
    }

    static void SetLegacyDisabled(params SkillData[] skills)
    {
        // i：遍历 skills 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skills.Length; i++)
        {
            if (skills[i] == null) continue;
            skills[i].allowLegacyEffects = false;
            EditorUtility.SetDirty(skills[i]);
        }
    }

    static string DescribeLegacyEffects(SkillData skill)
    {
        // parts：拆分后待逐项处理的片段。
        List<string> parts = new List<string>();
        if (skill.damage != 0) parts.Add("damage");
        if (skill.heal != 0) parts.Add("heal");
        if (!Mathf.Approximately(skill.pullBarPercent - skill.pushBarPercent, 0f)) parts.Add("turn progress");
        if (skill.speedBuffValue != 0) parts.Add("speed");
        if (skill.buffsToApply != null && skill.buffsToApply.Length > 0) parts.Add("buffs");
        return parts.Count == 0 ? "no legacy effects" : string.Join(", ", parts);
    }

    public static List<T> FindAssets<T>() where T : Object
    {
        // result：当前方法要返回或进一步检查的结果。
        List<T> result = new List<T>();
        // guids：搜索得到的资源唯一标识集合。
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        // i：遍历 guids 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < guids.Length; i++)
        {
            // asset：被检查的资源对象。
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (asset != null) result.Add(asset);
        }
        return result;
    }

    static T FindByName<T>(string assetName) where T : Object
    {
        // assets：测试或检查涉及的资源。
        List<T> assets = FindAssets<T>();
        return assets.Find(asset => asset != null && asset.name == assetName);
    }
}
