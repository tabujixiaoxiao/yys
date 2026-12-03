using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BattleDataMigrationUtility
{
    const string DemoRoot = "Assets/yys/GameData/ShikigamiData";
    const string MigrationVersionKey = "YYS.BattleDataMigrationVersion";
    const int CurrentMigrationVersion = 4;

    static BattleDataMigrationUtility()
    {
        EditorApplication.delayCall += AutoMigrateOnce;
    }

    [MenuItem("YYS/Battle Data/Preview Legacy Skill Migration")]
    public static void PreviewMigration()
    {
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
        List<string> report = new List<string>();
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
        int migrated = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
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

    public static bool MigrateSkill(SkillData skill)
    {
        if (skill == null || skill.HasEffectPipeline)
        {
            return false;
        }

        bool changed = false;
        if (skill.damage != 0)
        {
            DamageEffectData effect = AddEffect<DamageEffectData>(skill, "Damage");
            effect.amount = Mathf.Max(0, skill.damage);
            effect.multiplier = skill.damageMultiplier <= 0f ? 1f : skill.damageMultiplier;
            changed = true;
        }
        if (skill.heal != 0)
        {
            HealEffectData effect = AddEffect<HealEffectData>(skill, "Heal");
            effect.amount = Mathf.Max(0, skill.heal);
            effect.multiplier = skill.healMultiplier <= 0f ? 1f : skill.healMultiplier;
            changed = true;
        }

        float progress = skill.pullBarPercent - skill.pushBarPercent;
        if (!Mathf.Approximately(progress, 0f))
        {
            TurnProgressEffectData effect = AddEffect<TurnProgressEffectData>(skill, "TurnProgress");
            effect.progressDelta = progress;
            changed = true;
        }
        if (skill.speedBuffValue != 0)
        {
            SpeedModifierEffectData effect = AddEffect<SpeedModifierEffectData>(skill, "Speed");
            effect.speedDelta = skill.speedBuffValue;
            changed = true;
        }
        if (skill.buffsToApply != null)
        {
            for (int i = 0; i < skill.buffsToApply.Length; i++)
            {
                if (skill.buffsToApply[i] == null)
                {
                    continue;
                }
                ApplyBuffEffectData effect = AddEffect<ApplyBuffEffectData>(skill, "Buff" + i);
                effect.buff = skill.buffsToApply[i];
                effect.hitRate = skill.buffHitRate;
                changed = true;
            }
        }

        // Preserve the behavior of historically empty skills while making the
        // explicit effect pipeline authoritative. Demo skills are configured below.
        if (!changed && skill.name != "name10_skill2" && skill.name != "name10_skill3")
        {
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
        foreach (SkillData skill in FindAssets<SkillData>())
        {
            if (skill == null) continue;
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(skill));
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

    static void ConfigureDemoContent()
    {
        SkillData name10Skill1 = FindByName<SkillData>("name10_skill1");
        SkillData name10Skill2 = FindByName<SkillData>("name10_skill2");
        SkillData name10Skill3 = FindByName<SkillData>("name10_skill3");
        SkillData name11Skill1 = FindByName<SkillData>("name11_skill1");
        SkillData name11Skill2 = FindByName<SkillData>("name11_skill2");
        SkillData name11Skill3 = FindByName<SkillData>("name11_skill3");
        shikigamiDatas name10 = FindByName<shikigamiDatas>("name10");

        EnsureDamage(name10Skill1, 24);
        EnsureDamage(name11Skill1, 20);

        if (name10Skill2 != null && !HasEffect<MultiHitDamageEffectData>(name10Skill2))
        {
            name10Skill2.effectRange = SkillRange.Enemy;
            name10Skill2.targetType = TargetType.EnemySingle;
            MultiHitDamageEffectData multiHit = AddEffect<MultiHitDamageEffectData>(name10Skill2, "MultiHit");
            multiHit.totalDamage = Mathf.Max(30, name10Skill2.GetDamageValue());
            multiHit.hitCount = 3;
        }
        if (name10Skill3 != null && !HasEffect<AssistAttackEffectData>(name10Skill3))
        {
            name10Skill3.effectRange = SkillRange.Enemy;
            name10Skill3.targetType = TargetType.EnemySingle;
            AssistAttackEffectData assist = AddEffect<AssistAttackEffectData>(name10Skill3, "Assist");
            assist.executionOrder = 0;
        }

        BuffData shieldBuff = EnsureShieldBuff(name11Skill2);
        if (name11Skill2 != null && !HasEffect<ShieldEffectData>(name11Skill2))
        {
            name11Skill2.effectRange = SkillRange.Friendly;
            name11Skill2.targetType = TargetType.AllySingle;
            name11Skill2.cost = 2;
            ShieldEffectData shield = AddEffect<ShieldEffectData>(name11Skill2, "Shield");
            shield.shieldBuff = shieldBuff;
            shield.shieldAmount = 45;
        }
        if (name11Skill3 != null)
        {
            name11Skill3.effectRange = SkillRange.Friendly;
            name11Skill3.targetType = TargetType.AllySingle;
            DispelEffectData dispel = GetEffect<DispelEffectData>(name11Skill3);
            if (dispel == null) dispel = AddEffect<DispelEffectData>(name11Skill3, "Dispel");
            dispel.removeDebuffs = true;
            dispel.maxCount = 2;
            if (!HasEffect<ReviveEffectData>(name11Skill3))
            {
                ReviveEffectData revive = AddEffect<ReviveEffectData>(name11Skill3, "Revive");
                revive.maxHpRatio = 0.3f;
            }
        }

        SetLegacyDisabled(name10Skill1, name10Skill2, name10Skill3, name11Skill1, name11Skill2, name11Skill3);

        if (name10 != null && name10Skill1 != null && (name10.passives == null || name10.passives.Length == 0))
        {
            Directory.CreateDirectory(DemoRoot + "/PassiveData");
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
        DamageEffectData damage = AddEffect<DamageEffectData>(skill, "Damage");
        damage.amount = amount;
        damage.multiplier = 1f;
    }

    static BuffData EnsureShieldBuff(SkillData iconSource)
    {
        BuffData existing = FindByName<BuffData>("shield");
        if (existing != null)
        {
            return existing;
        }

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
        for (int i = 0; i < skill.effects.Count; i++)
        {
            if (skill.effects[i] is T effect) return effect;
        }
        return null;
    }

    static void SetLegacyDisabled(params SkillData[] skills)
    {
        for (int i = 0; i < skills.Length; i++)
        {
            if (skills[i] == null) continue;
            skills[i].allowLegacyEffects = false;
            EditorUtility.SetDirty(skills[i]);
        }
    }

    static string DescribeLegacyEffects(SkillData skill)
    {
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
        List<T> result = new List<T>();
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        for (int i = 0; i < guids.Length; i++)
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (asset != null) result.Add(asset);
        }
        return result;
    }

    static T FindByName<T>(string assetName) where T : Object
    {
        List<T> assets = FindAssets<T>();
        return assets.Find(asset => asset != null && asset.name == assetName);
    }
}
