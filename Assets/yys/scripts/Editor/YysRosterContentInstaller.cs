// 在编辑器创建或更新式神、技能、被动与相关界面资源。
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class YysRosterContentInstaller
{
    // 角色配置根目录。
    const string DataRoot = "Assets/yys/GameData/ShikigamiData";
    // 美术资源根目录。
    const string ArtRoot = "Assets/yys/art/ui/characters";
    // 界面主题资源根目录。
    const string ThemeResourceRoot = "Assets/yys/Resources/UI";
    // 保存内容安装版本的键。
    const string InstallVersionKey = "YYS.RosterContentInstallVersion";
    // 当前内容安装版本。
    const int InstallVersion = 1;

    static YysRosterContentInstaller()
    {
        EditorApplication.delayCall += AutoInstallOnce;
    }

    // 已有角色名，用于匹配现有配置。
    static readonly string[] ExistingShikiNames =
    {
        "樱铃狐", "月兔祭司", "鹤羽巫女", "桃铃猫姬", "锦鲤水姬", "枫狸乐姬",
        "幽蝶灯使", "花火鼓姬", "雪铃狐", "紫藤巫女", "焚狱鬼王"
    };

    // 已有技能名，用于匹配现有配置。
    static readonly string[][] ExistingSkillNames =
    {
        new[] { "樱伞轻击", "花狐祝舞", "千樱流转" },
        new[] { "月杖轻敲", "兔灵跃击", "月华疗愈" },
        new[] { "鹤羽落", "祈羽阵", "鹤鸣天降" },
        new[] { "桃扇击", "招福铃", "百花猫舞" },
        new[] { "水珠", "锦鲤祈潮", "沧澜游鱼" },
        new[] { "枫叶击", "狸鼓催行", "秋祭百乐" },
        new[] { "蝶影", "幽灯缚", "千蝶夜行" },
        new[] { "火花", "祭鼓鸣", "烟火大会" },
        new[] { "雪爪", "冰铃障", "风雪结界" },
        new[] { "藤枝", "紫藤缠", "花雨梦境" },
        new[] { "魔焰爪", "焚狱障", "鬼王归烬" }
    };

    // 主要调用：AddressablesProjectSetup.Configure()。
    [MenuItem("YYS/Content/Install UI Theme And Shikis 12-16")]
    public static void Install()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureSpriteImports();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EnsureThemeAsset();
        RenameExistingRoster();
        CreateNewRoster();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AddressablesProjectSetup.Configure();
        Debug.Log("YYS roster install complete: 16 shikis / 48 skills configured.");
    }

    static void AutoInstallOnce()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetInt(InstallVersionKey, 0) >= InstallVersion) return;
        Install();
        EditorPrefs.SetInt(InstallVersionKey, InstallVersion);
    }

    public static void InstallBatch()
    {
        try
        {
            Install();
            EditorApplication.Exit(0);
        }
        // exception：当前捕获的异常。
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    static void RenameExistingRoster()
    {
        // i：遍历 ExistingShikiNames 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < ExistingShikiNames.Length; i++)
        {
            // id：用于查找当前对象的标识。
            string id = "name" + (i + 1);
            // shiki：正在读取或显示的角色。
            shikigamiDatas shiki = FindByName<shikigamiDatas>(id);
            if (shiki != null)
            {
                shiki.shikigamiName = ExistingShikiNames[i];
                EditorUtility.SetDirty(shiki);
            }

            // skillIndex：技能在角色技能数组中的下标，系统效果可能用 -1 表示不占技能槽。
            for (int skillIndex = 0; skillIndex < 3; skillIndex++)
            {
                // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
                SkillData skill = FindByName<SkillData>(id + "_skill" + (skillIndex + 1));
                if (skill == null) continue;
                skill.skillName = ExistingSkillNames[i][skillIndex];
                if (string.IsNullOrWhiteSpace(skill.skillDescription) || skill.skillDescription.StartsWith("name"))
                {
                    skill.skillDescription = ExistingSkillNames[i][skillIndex];
                }
                EditorUtility.SetDirty(skill);
            }
        }
    }

    static void CreateNewRoster()
    {
        // speedDown：减速状态配置。
        BuffData speedDown = FindByName<BuffData>("speed_down");
        // dizzy：眩晕状态配置。
        BuffData dizzy = FindByName<BuffData>("dizzy");
        // poison：中毒状态配置。
        BuffData poison = FindByName<BuffData>("poison");
        // shield：护盾数值。
        BuffData shield = FindByName<BuffData>("shield");
        // moonHot：持续治疗相关配置。
        BuffData moonHot = EnsureMoonHot();

        // name12：角色 12 的技能配置数组。
        SkillData[] name12 =
        {
            CreateSkill("name12", 1, "雷引", "引下一道紫雷攻击敌人。", 0, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddDamage(e, 35)),
            CreateSkill("name12", 2, "叠鼓惊雷", "三次鼓击造成总计 72 点伤害，并有概率施加减速。", 2, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddMultiHit(e, 72, 3); AddBuff(e, speedDown, 0.7f); }),
            CreateSkill("name12", 3, "万鼓天鸣", "攻击全体敌人、击退行动条，并有 35% 概率眩晕。", 3, 3, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddDamage(e, 48); AddTurn(e, -0.15f); AddBuff(e, dizzy, 0.35f); })
        };
        // name12Passive：角色 12 的被动配置。
        PassiveData name12Passive = CreatePassive("name12_thunder_robe", "雷衣", BattleTriggerType.DamageTaken,
            0.5f, EffectTargetMode.Self, p => AddTurn(p, 0.1f, EffectTargetMode.Self));
        CreateShiki("name12", "15", "紫霆鼓姬", 160, 12, name12, name12Passive);

        // name13：角色 13 的技能配置数组。
        SkillData[] name13 =
        {
            CreateSkill("name13", 1, "镜光", "以镜光切割敌人。", 0, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddDamage(e, 30)),
            CreateSkill("name13", 2, "风镜守", "为一名友方提供 45 点护盾，并驱散一个减益。", 2, 1, SkillRange.Friendly, TargetType.AllySingle,
                e => { AddShield(e, shield, 45); AddDispel(e, true, 1); }),
            CreateSkill("name13", 3, "青岚回响", "攻击全体敌人并施加减速，自身获得速度提升。", 3, 3, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddDamage(e, 42); AddBuff(e, speedDown, 0.7f); AddSpeed(e, 4, EffectTargetMode.Self); })
        };
        // name13Passive：角色 13 的被动配置。
        PassiveData name13Passive = CreatePassive("name13_mirror_return", "镜返", BattleTriggerType.HpBelow,
            1f, EffectTargetMode.Self, p => AddShield(p, shield, 35, EffectTargetMode.Self), 0.35f);
        CreateShiki("name13", "16", "青岚镜姬", 175, 10, name13, name13Passive);

        // name14：角色 14 的技能配置数组。
        SkillData[] name14 =
        {
            CreateSkill("name14", 1, "枫切", "挥刀斩击一名敌人。", 0, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddDamage(e, 38)),
            CreateSkill("name14", 2, "连叶斩", "连续三斩造成总计 78 点伤害。", 2, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddMultiHit(e, 78, 3)),
            CreateSkill("name14", 3, "一闪红莲", "造成 105 点伤害，并使自身行动条前进 25%。", 3, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddDamage(e, 105); AddTurn(e, 0.25f, EffectTargetMode.Self); })
        };
        // name14Passive：角色 14 的被动配置。
        PassiveData name14Passive = CreatePassive("name14_shadow_step", "逐影", BattleTriggerType.SkillUsed,
            1f, EffectTargetMode.Self, p => AddTurn(p, 0.08f, EffectTargetMode.Self));
        CreateShiki("name14", "17", "赤枫剑侍", 155, 13, name14, name14Passive);

        // name15：角色 15 的技能配置数组。
        SkillData[] name15 =
        {
            CreateSkill("name15", 1, "潮汐击", "凝聚潮汐攻击一名敌人。", 0, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddDamage(e, 28)),
            CreateSkill("name15", 2, "潮生祈", "治疗一名友方 55 点，并附加持续治疗。", 2, 1, SkillRange.Friendly, TargetType.AllySingle,
                e => { AddHeal(e, 55); AddBuff(e, moonHot, 1f); }),
            CreateSkill("name15", 3, "月满祝祭", "治疗全体友方 40 点，并恢复 1 点鬼火。", 3, 3, SkillRange.Friendly, TargetType.AllySingle,
                e => { AddHeal(e, 40); AddFire(e, 1, EffectTargetMode.Self); })
        };
        // name15Passive：角色 15 的被动配置。
        PassiveData name15Passive = CreatePassive("name15_moon_blessing", "月佑", BattleTriggerType.TurnEnded,
            1f, EffectTargetMode.LowestHpAlly, p => AddHeal(p, 12, EffectTargetMode.LowestHpAlly));
        CreateShiki("name15", "18", "月潮祝司", 185, 9, name15, name15Passive);

        // name16：角色 16 的技能配置数组。
        SkillData[] name16 =
        {
            CreateSkill("name16", 1, "墨羽", "以墨羽斩击一名敌人。", 0, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => AddDamage(e, 32)),
            CreateSkill("name16", 2, "破印", "驱散一个敌方增益，并施加减速。", 2, 1, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddDispel(e, false, 1); AddBuff(e, speedDown, 1f); }),
            CreateSkill("name16", 3, "夜鸦禁卷", "攻击全体敌人，施加中毒并击退行动条。", 3, 3, SkillRange.Enemy, TargetType.EnemySingle,
                e => { AddDamage(e, 38); AddBuff(e, poison, 1f); AddTurn(e, -0.12f); })
        };
        // name16Passive：角色 16 的被动配置。
        PassiveData name16Passive = CreatePassive("name16_curse_return", "咒返", BattleTriggerType.BuffAdded,
            1f, EffectTargetMode.RandomEnemy, p => AddTurn(p, -0.08f, EffectTargetMode.RandomEnemy));
        CreateShiki("name16", "19", "墨羽咒师", 150, 11, name16, name16Passive);
    }

    static SkillData CreateSkill(string ownerId, int index, string displayName, string description,
        int cost, int counts, SkillRange range, TargetType targetType, Action<UnityEngine.Object> configure)
    {
        // folder：存放配置或美术资源的文件夹。
        string folder = DataRoot + "/SkillData/" + ownerId;
        EnsureFolder(folder);
        // path：读取或保存对象的位置。
        string path = folder + "/" + ownerId + "_skill" + index + ".asset";
        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
        SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        if (skill == null)
        {
            skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = ownerId + "_skill" + index;
            AssetDatabase.CreateAsset(skill, path);
        }
        ClearEffectSubAssets(path, skill.effects);
        skill.skillId = ownerId + "_skill" + index;
        skill.skillName = displayName;
        skill.skillDescription = description;
        skill.icon = LoadSprite(ArtRoot + "/" + ownerId + "/skills/" + ownerId + "_skill" + index + ".png");
        skill.cost = cost;
        skill.counts = counts;
        skill.effectRange = range;
        skill.targetType = targetType;
        skill.range = range.ToString();
        skill.damage = 0;
        skill.heal = 0;
        skill.damageMultiplier = 1f;
        skill.healMultiplier = 1f;
        skill.buffsToApply = Array.Empty<BuffData>();
        skill.buffHitRate = 1f;
        skill.allowLegacyEffects = false;
        configure(skill);
        EditorUtility.SetDirty(skill);
        return skill;
    }

    static PassiveData CreatePassive(string id, string displayName, BattleTriggerType trigger,
        float chance, EffectTargetMode targetMode, Action<UnityEngine.Object> configure, float hpThreshold = 0.3f)
    {
        EnsureFolder(DataRoot + "/PassiveData");
        // path：读取或保存对象的位置。
        string path = DataRoot + "/PassiveData/" + id + ".asset";
        // passive：本次检查或触发的被动配置。
        PassiveData passive = AssetDatabase.LoadAssetAtPath<PassiveData>(path);
        if (passive == null)
        {
            passive = ScriptableObject.CreateInstance<PassiveData>();
            passive.name = id;
            AssetDatabase.CreateAsset(passive, path);
        }
        ClearEffectSubAssets(path, passive.effects);
        passive.passiveId = id;
        passive.passiveName = displayName;
        passive.triggerType = trigger;
        passive.chance = chance;
        passive.hpThreshold = hpThreshold;
        passive.targetMode = targetMode;
        passive.reactionSkill = null;
        configure(passive);
        EditorUtility.SetDirty(passive);
        return passive;
    }

    static void CreateShiki(string internalName, string id, string displayName, int hp, int speed,
        SkillData[] skills, PassiveData passive)
    {
        EnsureFolder(DataRoot + "/Shikis");
        // path：读取或保存对象的位置。
        string path = DataRoot + "/Shikis/" + internalName + ".asset";
        // shiki：正在读取或显示的角色。
        shikigamiDatas shiki = AssetDatabase.LoadAssetAtPath<shikigamiDatas>(path);
        if (shiki == null)
        {
            shiki = ScriptableObject.CreateInstance<shikigamiDatas>();
            shiki.name = internalName;
            AssetDatabase.CreateAsset(shiki, path);
        }
        shiki.shikigamiId = id;
        shiki.shikigamiName = displayName;
        shiki.maxHP = hp;
        shiki.stspeed = speed;
        shiki.icon = LoadSprite(ArtRoot + "/" + internalName + "/avatar_round.png");
        shiki.lihui = LoadSprite(ArtRoot + "/" + internalName + "/portrait.png");
        shiki.shikskill = skills;
        shiki.passives = new[] { passive };
        EditorUtility.SetDirty(shiki);
    }

    static BuffData EnsureMoonHot()
    {
        // path：读取或保存对象的位置。
        string path = DataRoot + "/buffdata/moon_tide_hot.asset";
        // buff：本次处理的状态或状态配置。
        BuffData buff = AssetDatabase.LoadAssetAtPath<BuffData>(path);
        if (buff == null)
        {
            buff = ScriptableObject.CreateInstance<BuffData>();
            buff.name = "moon_tide_hot";
            AssetDatabase.CreateAsset(buff, path);
        }
        buff.buffId = "moon_tide_hot";
        buff.buffName = "潮生";
        buff.buffType = BuffType.HealOverTime;
        buff.isDebuff = false;
        buff.dispellable = true;
        buff.value = 12;
        buff.durationTurns = 2;
        buff.maxStacks = 1;
        buff.stackPolicy = BuffStackPolicy.RefreshDuration;
        buff.icon = LoadSprite(ArtRoot + "/name15/skills/name15_skill2.png");
        EditorUtility.SetDirty(buff);
        return buff;
    }

    static void AddDamage(UnityEngine.Object owner, int amount, EffectTargetMode mode = EffectTargetMode.SelectedTargets)
    {
        // effect：当前要解析或记录的单项效果。
        DamageEffectData effect = AddEffect<DamageEffectData>(owner, mode);
        effect.amount = amount;
        effect.multiplier = 1f;
    }

    static void AddMultiHit(UnityEngine.Object owner, int total, int hits)
    {
        // effect：当前要解析或记录的单项效果。
        MultiHitDamageEffectData effect = AddEffect<MultiHitDamageEffectData>(owner);
        effect.totalDamage = total;
        effect.hitCount = hits;
    }

    static void AddHeal(UnityEngine.Object owner, int amount, EffectTargetMode mode = EffectTargetMode.SelectedTargets)
    {
        // effect：当前要解析或记录的单项效果。
        HealEffectData effect = AddEffect<HealEffectData>(owner, mode);
        effect.amount = amount;
        effect.multiplier = 1f;
    }

    static void AddBuff(UnityEngine.Object owner, BuffData buff, float hitRate)
    {
        // effect：当前要解析或记录的单项效果。
        ApplyBuffEffectData effect = AddEffect<ApplyBuffEffectData>(owner);
        effect.buff = buff;
        effect.hitRate = hitRate;
    }

    static void AddTurn(UnityEngine.Object owner, float delta, EffectTargetMode mode = EffectTargetMode.SelectedTargets)
    {
        // effect：当前要解析或记录的单项效果。
        TurnProgressEffectData effect = AddEffect<TurnProgressEffectData>(owner, mode);
        effect.progressDelta = delta;
    }

    static void AddSpeed(UnityEngine.Object owner, int delta, EffectTargetMode mode)
    {
        // effect：当前要解析或记录的单项效果。
        SpeedModifierEffectData effect = AddEffect<SpeedModifierEffectData>(owner, mode);
        effect.speedDelta = delta;
    }

    static void AddShield(UnityEngine.Object owner, BuffData buff, int amount,
        EffectTargetMode mode = EffectTargetMode.SelectedTargets)
    {
        // effect：当前要解析或记录的单项效果。
        ShieldEffectData effect = AddEffect<ShieldEffectData>(owner, mode);
        effect.shieldBuff = buff;
        effect.shieldAmount = amount;
    }

    static void AddDispel(UnityEngine.Object owner, bool debuffs, int count)
    {
        // effect：当前要解析或记录的单项效果。
        DispelEffectData effect = AddEffect<DispelEffectData>(owner);
        effect.removeDebuffs = debuffs;
        effect.maxCount = count;
    }

    static void AddFire(UnityEngine.Object owner, int delta, EffectTargetMode mode)
    {
        // effect：当前要解析或记录的单项效果。
        ModifyFireEffectData effect = AddEffect<ModifyFireEffectData>(owner, mode);
        effect.fireDelta = delta;
    }

    static T AddEffect<T>(UnityEngine.Object owner, EffectTargetMode mode = EffectTargetMode.SelectedTargets)
        where T : SkillEffectData
    {
        // effects：按配置组合的效果列表，执行时由解析器按顺序逐项处理。
        List<SkillEffectData> effects = owner is SkillData skill ? skill.effects : ((PassiveData)owner).effects;
        // effect：当前要解析或记录的单项效果。
        T effect = ScriptableObject.CreateInstance<T>();
        effect.name = owner.name + "_" + typeof(T).Name.Replace("EffectData", string.Empty) + effects.Count;
        effect.executionOrder = effects.Count * 10;
        effect.targetMode = mode;
        effect.hideFlags = HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(effect, owner);
        effects.Add(effect);
        EditorUtility.SetDirty(effect);
        return effect;
    }

    static void ClearEffectSubAssets(string path, List<SkillEffectData> effects)
    {
        // assets：测试或检查涉及的资源。
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        // i：遍历 assets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is SkillEffectData)
            {
                UnityEngine.Object.DestroyImmediate(assets[i], true);
            }
        }
        if (effects == null) return;
        effects.Clear();
    }

    static void ConfigureSpriteImports()
    {
        // number：解析出的编号。
        for (int number = 12; number <= 16; number++)
        {
            // id：用于查找当前对象的标识。
            string id = "name" + number;
            ConfigureSprite(ArtRoot + "/" + id + "/portrait.png", 2048);
            ConfigureSprite(ArtRoot + "/" + id + "/avatar_round.png", 1024);
            // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
            for (int skill = 1; skill <= 3; skill++)
            {
                ConfigureSprite(ArtRoot + "/" + id + "/skills/" + id + "_skill" + skill + ".png", 1024);
            }
        }
        ConfigureSprite(ThemeResourceRoot + "/loading_shrine_dawn.png", 2048);
    }

    static void ConfigureSprite(string path, int maxSize)
    {
        // importer：控制资源导入选项的对象。
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = maxSize;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    static void EnsureThemeAsset()
    {
        EnsureFolder(ThemeResourceRoot);
        // path：读取或保存对象的位置。
        string path = ThemeResourceRoot + "/YysUiTheme.asset";
        // theme：当前界面主题配置。
        YysUiThemeSettings theme = AssetDatabase.LoadAssetAtPath<YysUiThemeSettings>(path);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<YysUiThemeSettings>();
            AssetDatabase.CreateAsset(theme, path);
        }
        theme.tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/yys/fonts/MSYH SDF.asset");
        EditorUtility.SetDirty(theme);
    }

    static Sprite LoadSprite(string path)
    {
        // sprite：本次加载或显示的图片资源。
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("Missing generated sprite: " + path);
        return sprite;
    }

    static T FindByName<T>(string name) where T : UnityEngine.Object
    {
        // guids：搜索得到的资源唯一标识集合。
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        // i：遍历 guids 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < guids.Length; i++)
        {
            // path：读取或保存对象的位置。
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            // asset：被检查的资源对象。
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && asset.name == name) return asset;
        }
        return null;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        // parent：新建对象或资源所属的上级节点。
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent)) return;
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
