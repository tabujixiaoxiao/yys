// 构造八种 AI 决策情境，检查候选动作是否符合预期。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[Serializable]
public sealed class BattleAIValidationCase
{
    public string name;
    public bool passed;
    public string details;
}

[Serializable]
public sealed class BattleAIValidationReport
{
    public string generatedUtc;
    public bool success;
    public List<BattleAIValidationCase> cases = new List<BattleAIValidationCase>();
}

public static class BattleAIValidation
{
    const string ReportPath = "Assets/yys/Docs/BattleAIValidation.json";

    [MenuItem("YYS/Validation/Run 8 AI Decision Tests")]
    public static void Run()
    {
        BattleAIValidationReport report = RunTests();
        File.WriteAllText(Path.GetFullPath(ReportPath), JsonUtility.ToJson(report, true));
        AssetDatabase.Refresh();
        if (report.success) Debug.Log("AI validation passed: 8/8 deterministic decision tests.");
        else Debug.LogError("AI validation failed. See " + ReportPath + ".");
    }

    public static BattleAIValidationReport RunTests()
    {
        BattleAIValidationReport report = new BattleAIValidationReport { generatedUtc = DateTime.UtcNow.ToString("O") };
        Execute(report, "Kill opportunity", TestKillOpportunity);
        Execute(report, "Emergency heal", TestEmergencyHeal);
        Execute(report, "Control priority", TestControlPriority);
        Execute(report, "Dispel valuable buff", TestDispel);
        Execute(report, "Focus fire persistence", TestFocusFire);
        Execute(report, "Insufficient fire fallback", TestInsufficientFire);
        Execute(report, "Protect low-health ally", TestLowHealthProtection);
        Execute(report, "No legal target", TestNoLegalTarget);
        report.success = report.cases.Count == 8 && report.cases.TrueForAll(item => item.passed);
        return report;
    }

    // 主要调用：Shikimanager.SetHp()、BattleEnemyAI.ChooseAction()。
    static void TestKillOpportunity(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Execute", 30, SkillRange.Enemy);
        SkillData control = world.BuffSkill("Control", world.StunBuff(), SkillRange.Enemy);
        world.SetSkills(attack, control);
        world.targetA.SetHp(20);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == attack, "Expected lethal attack, got " + choice?.skill?.DisplayName + ".");
    }

    // 主要调用：Shikimanager.SetHp()、BattleEnemyAI.ChooseAction()。
    static void TestEmergencyHeal(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Attack", 12, SkillRange.Enemy);
        SkillData heal = world.HealSkill("Heal", 80);
        world.SetSkills(attack, heal);
        world.teammate.SetHp(5);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == heal && choice.targets.Contains(world.teammate), "Expected emergency heal on low-health ally.");
    }

    // 主要调用：BattleEnemyAI.ChooseAction()。
    static void TestControlPriority(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Light Attack", 1, SkillRange.Enemy);
        SkillData control = world.BuffSkill("Stun", world.StunBuff(), SkillRange.Enemy);
        world.SetSkills(attack, control);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == control, "Expected control skill against imminent target.");
    }

    // 主要调用：BuffController.AddBuff()、BattleEnemyAI.ChooseAction()。
    static void TestDispel(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Light Attack", 1, SkillRange.Enemy);
        SkillData dispel = world.DispelSkill("Dispel", false);
        world.SetSkills(attack, dispel);
        world.targetA.GetComponent<BuffController>().AddBuff(world.PositiveBuff(), world.targetA);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == dispel, "Expected dispel against a positive buff.");
    }

    // 主要调用：Shikimanager.SetHp()、BattleEnemyAI.ChooseAction()。
    static void TestFocusFire(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Attack", 10, SkillRange.Enemy);
        world.SetSkills(attack);
        world.targetA.SetHp(60);
        world.targetB.SetHp(80);
        BattleSkillRequest first = BattleEnemyAI.ChooseAction(world.actor);
        Require(first != null && first.targets[0] == world.targetA, "Expected initial focus on lower-health target.");
        world.targetA.SetHp(80);
        world.targetB.SetHp(80);
        BattleSkillRequest second = BattleEnemyAI.ChooseAction(world.actor);
        Require(second != null && second.targets[0] == world.targetA, "Expected focus target to persist after health equalized.");
    }

    // 主要调用：BattleFireModel.TrySpend()、BattleEnemyAI.EvaluateActions()。
    static void TestInsufficientFire(TestWorld world)
    {
        SkillData free = world.DamageSkill("Free Attack", 8, SkillRange.Enemy);
        SkillData expensive = world.DamageSkill("Expensive Nuke", 100, SkillRange.Enemy, 3);
        world.SetSkills(free, expensive);
        world.context.EnemyFire.TrySpend(world.context.EnemyFire.CurrentFire);
        IReadOnlyList<BattleAICandidateScore> candidates = BattleEnemyAI.EvaluateActions(world.actor);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == free, "Expected free attack when fire is empty.");
        Require(candidates.Count == 2 && !candidates[1].Affordable, "Expensive candidate was not marked unaffordable.");
    }

    // 主要调用：Shikimanager.SetHp()、BattleEnemyAI.ChooseAction()。
    static void TestLowHealthProtection(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Light Attack", 1, SkillRange.Enemy);
        SkillData shield = world.ShieldSkill("Protect", 40);
        world.SetSkills(attack, shield);
        world.teammate.SetHp(5);
        BattleSkillRequest choice = BattleEnemyAI.ChooseAction(world.actor);
        Require(choice?.skill == shield && choice.targets.Contains(world.teammate), "Expected shield on low-health ally.");
    }

    // 主要调用：BattleRuntimeContext.RefreshTurnQueue()、BattleEnemyAI.EvaluateActions()。
    static void TestNoLegalTarget(TestWorld world)
    {
        SkillData attack = world.DamageSkill("Attack", 10, SkillRange.Enemy);
        world.SetSkills(attack);
        world.targetA.isDead = true;
        world.targetB.isDead = true;
        world.context.RefreshTurnQueue();
        IReadOnlyList<BattleAICandidateScore> candidates = BattleEnemyAI.EvaluateActions(world.actor);
        Require(BattleEnemyAI.ChooseAction(world.actor) == null, "Expected no action without a living enemy.");
        Require(candidates.Count == 1 && !candidates[0].HasLegalTarget, "Candidate did not explain the missing legal target.");
    }

    static void Execute(BattleAIValidationReport report, string name, Action<TestWorld> test)
    {
        BattleAIValidationCase result = new BattleAIValidationCase { name = name };
        using (TestWorld world = new TestWorld())
        {
            try
            {
                test(world);
                result.passed = true;
                result.details = BattleEnemyAI.LastDecision == null ? "No action expected." : BattleEnemyAI.LastDecision.Reason;
            }
            catch (Exception exception)
            {
                result.details = exception.Message;
            }
        }
        report.cases.Add(result);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    sealed class TestWorld : IDisposable
    {
        readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        readonly GameObject root;
        public readonly Shikimanager actor;
        public readonly Shikimanager teammate;
        public readonly Shikimanager targetA;
        public readonly Shikimanager targetB;
        public readonly BattleRuntimeContext context;

        public TestWorld()
        {
            root = new GameObject("AIValidationWorld") { hideFlags = HideFlags.HideAndDontSave };
            actor = Unit(1, false, 100, 12);
            teammate = Unit(2, false, 100, 9);
            targetA = Unit(3, true, 100, 15);
            targetB = Unit(4, true, 100, 8);
            context = BattleRuntimeContext.Create(new[] { actor, teammate, targetA, targetB });
            BattleEnemyAI.Reset();
        }

        public void SetSkills(params SkillData[] skills)
        {
            shikigamiDatas data = Create<shikigamiDatas>();
            data.shikigamiId = "ai-test";
            data.shikigamiName = "AI Test Actor";
            data.shikskill = skills;
            actor.curshiki = data;
        }

        public SkillData DamageSkill(string name, int amount, SkillRange range, int cost = 0)
        {
            SkillData skill = Skill(name, range, cost);
            DamageEffectData effect = Create<DamageEffectData>();
            effect.amount = amount;
            skill.effects.Add(effect);
            return skill;
        }

        public SkillData HealSkill(string name, int amount)
        {
            SkillData skill = Skill(name, SkillRange.Friendly, 0);
            HealEffectData effect = Create<HealEffectData>();
            effect.amount = amount;
            skill.effects.Add(effect);
            return skill;
        }

        public SkillData BuffSkill(string name, BuffData buff, SkillRange range)
        {
            SkillData skill = Skill(name, range, 0);
            ApplyBuffEffectData effect = Create<ApplyBuffEffectData>();
            effect.buff = buff;
            skill.effects.Add(effect);
            return skill;
        }

        public SkillData DispelSkill(string name, bool removeDebuffs)
        {
            SkillData skill = Skill(name, removeDebuffs ? SkillRange.Friendly : SkillRange.Enemy, 0);
            DispelEffectData effect = Create<DispelEffectData>();
            effect.removeDebuffs = removeDebuffs;
            effect.maxCount = 2;
            skill.effects.Add(effect);
            return skill;
        }

        public SkillData ShieldSkill(string name, int amount)
        {
            SkillData skill = Skill(name, SkillRange.Friendly, 0);
            ShieldEffectData effect = Create<ShieldEffectData>();
            effect.shieldAmount = amount;
            effect.shieldBuff = ShieldBuff();
            skill.effects.Add(effect);
            return skill;
        }

        public BuffData StunBuff()
        {
            BuffData buff = Create<BuffData>();
            buff.buffId = Guid.NewGuid().ToString("N");
            buff.buffName = "Stun";
            buff.buffType = BuffType.Stun;
            buff.isDebuff = true;
            return buff;
        }

        public BuffData PositiveBuff()
        {
            BuffData buff = Create<BuffData>();
            buff.buffId = Guid.NewGuid().ToString("N");
            buff.buffName = "Power";
            buff.buffType = BuffType.SpeedUp;
            buff.isDebuff = false;
            return buff;
        }

        BuffData ShieldBuff()
        {
            BuffData buff = Create<BuffData>();
            buff.buffId = Guid.NewGuid().ToString("N");
            buff.buffName = "Shield";
            buff.buffType = BuffType.Shield;
            return buff;
        }

        SkillData Skill(string name, SkillRange range, int cost)
        {
            SkillData skill = Create<SkillData>();
            skill.skillName = name;
            skill.effectRange = range;
            skill.cost = cost;
            return skill;
        }

        // 主要调用：Shikimanager.SetHp()。
        Shikimanager Unit(int id, bool ally, int hp, int speed)
        {
            GameObject unitObject = new GameObject("Unit_" + id);
            unitObject.hideFlags = HideFlags.HideAndDontSave;
            unitObject.transform.SetParent(root.transform, false);
            Shikimanager unit = unitObject.AddComponent<Shikimanager>();
            unitObject.AddComponent<BuffController>();
            unit.Id = id;
            unit.friend = ally;
            unit.battleSide = ally ? BattleSide.Ally : BattleSide.Enemy;
            unit.maxHP = hp;
            unit.stspeed = speed;
            unit.isDead = false;
            unit.SetHp(hp);
            return unit;
        }

        T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            asset.hideFlags = HideFlags.HideAndDontSave;
            assets.Add(asset);
            return asset;
        }

        // 主要调用：BattleRuntimeContext.ResetCurrent()、BattleEnemyAI.Reset()。
        public void Dispose()
        {
            BattleRuntimeContext.ResetCurrent();
            BattleEnemyAI.Reset();
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            for (int i = 0; i < assets.Count; i++)
                if (assets[i] != null) UnityEngine.Object.DestroyImmediate(assets[i]);
        }
    }
}
