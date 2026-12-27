// 提供核心测试、构建场景检查、效果冒烟验证和 Windows 验证包入口。
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yys.Battle.Core;

public static class BattleAutomatedValidation
{
    // 启动 Unity 测试的接口。
    static TestRunnerApi testRunner;
    // 测试开始或完成时接收通知的对象。
    static CoreTestCallbacks testCallbacks;

    [MenuItem("YYS/Validation/Run Core EditMode Tests %&t")]
    public static void RunCoreEditModeTests()
    {
        testRunner = ScriptableObject.CreateInstance<TestRunnerApi>();
        testCallbacks = new CoreTestCallbacks();
        testRunner.RegisterCallbacks(testCallbacks);
        testRunner.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            assemblyNames = new[] { "Yys.Battle.Core.Tests" }
        }));
    }

    // 主要调用：SceneManager.GetActiveScene()、SceneManager.GetSceneByPath()。
    [MenuItem("YYS/Validation/Check Build Scenes")]
    public static void CheckBuildScenes()
    {
        // activeScene：执行检查前激活的场景。
        Scene activeScene = SceneManager.GetActiveScene();
        // missingCount：累计发现的缺失项数量。
        int missingCount = 0;
        // checkedScenes：已检查的场景数量或集合。
        var checkedScenes = new List<string>();

        // buildScene：构建列表中当前检查的场景。
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
        {
            if (!buildScene.enabled || string.IsNullOrEmpty(buildScene.path)) continue;

            // scene：当前读取的场景。
            Scene scene = SceneManager.GetSceneByPath(buildScene.path);
            // openedForValidation：标记这次是否为了检查而临时打开场景。
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Additive);

            // root：本组对象的根节点。
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                // transform：对象在场景中的位置、旋转和缩放组件。
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    // objectMissing：这个对象上缺失的组件数。
                    int objectMissing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                    if (objectMissing <= 0) continue;
                    missingCount += objectMissing;
                    Debug.LogError($"Missing Script: {buildScene.path} / {GetHierarchyPath(transform)} ({objectMissing})");
                }
            }

            checkedScenes.Add(buildScene.path);
            if (openedForValidation)
                EditorSceneManager.CloseScene(scene, true);
        }

        if (activeScene.IsValid() && activeScene.isLoaded)
            SceneManager.SetActiveScene(activeScene);

        if (missingCount == 0)
            Debug.Log($"Build scene validation passed: {checkedScenes.Count} scenes, 0 Missing Scripts.");
        else
            Debug.LogError($"Build scene validation failed: {missingCount} Missing Scripts found.");
    }

    // 主要调用：BattleRuntimeContext.Create()、BattleEventBus.Subscribe()。
    [MenuItem("YYS/Validation/Run Effect Smoke Validation %&e")]
    public static void RunEffectSmokeValidation()
    {
        // sourceObject：测试中作为发起者的节点。
        GameObject sourceObject = null;
        // targetObject：当前候选目标的场景节点。
        GameObject targetObject = null;
        // assistantObject：测试中负责协战的节点。
        GameObject assistantObject = null;
        // shieldBuff：用作护盾的状态配置。
        BuffData shieldBuff = null;
        // assistantData：模拟协战角色的数据。
        shikigamiDatas assistantData = null;
        // assistantSkill：协战时要使用的技能。
        SkillData assistantSkill = null;
        // assistantDamage：协战技能使用的伤害效果。
        DamageEffectData assistantDamage = null;
        // aiData：模拟 AI 角色的配置。
        shikigamiDatas aiData = null;
        // aiAttack：测试用攻击技能。
        SkillData aiAttack = null;
        // aiHeal：测试用治疗技能。
        SkillData aiHeal = null;
        // aiDamageEffect：攻击技能的伤害配置。
        DamageEffectData aiDamageEffect = null;
        // aiHealEffect：治疗技能的恢复配置。
        HealEffectData aiHealEffect = null;
        // turnStartSubscription：回合开始事件的订阅句柄。
        System.IDisposable turnStartSubscription = null;
        // turnEndSubscription：回合结束事件的订阅句柄。
        System.IDisposable turnEndSubscription = null;
        // buffAddedSubscription：添加状态事件的订阅句柄。
        System.IDisposable buffAddedSubscription = null;
        // unitDeathSubscription：单位死亡事件的订阅句柄。
        System.IDisposable unitDeathSubscription = null;
        try
        {
            sourceObject = new GameObject("EffectTestSource") { hideFlags = HideFlags.HideAndDontSave };
            targetObject = new GameObject("EffectTestTarget") { hideFlags = HideFlags.HideAndDontSave };
            assistantObject = new GameObject("EffectTestAssistant") { hideFlags = HideFlags.HideAndDontSave };
            // source：操作或效果的来源，用于追踪谁发起了本次处理。
            Shikimanager source = sourceObject.AddComponent<Shikimanager>();
            // target：当前操作指向的目标。
            Shikimanager target = targetObject.AddComponent<Shikimanager>();
            // assistant：选中的协战角色。
            Shikimanager assistant = assistantObject.AddComponent<Shikimanager>();
            source.Id = 91001;
            source.friend = true;
            source.maxHP = source.HP = 100;
            source.stspeed = 10;
            target.Id = 91002;
            target.friend = false;
            target.maxHP = target.HP = 100;
            target.stspeed = 10;
            assistant.Id = 91003;
            assistant.friend = true;
            assistant.maxHP = assistant.HP = 100;
            assistant.stspeed = 9;
            assistantData = ScriptableObject.CreateInstance<shikigamiDatas>();
            assistantSkill = ScriptableObject.CreateInstance<SkillData>();
            assistantDamage = ScriptableObject.CreateInstance<DamageEffectData>();
            assistantSkill.skillName = "Effect Test Assist Attack";
            assistantSkill.effectRange = SkillRange.Enemy;
            assistantDamage.amount = 7;
            assistantSkill.effects.Add(assistantDamage);
            assistantData.shikskill = new[] { assistantSkill };
            assistant.curshiki = assistantData;
            BattleRuntimeContext.Create(new[] { source, target, assistant });

            // turnStarts：收到回合开始通知的次数。
            int turnStarts = 0;
            // turnEnds：收到回合结束通知的次数。
            int turnEnds = 0;
            // buffsAdded：收到状态添加通知的次数。
            int buffsAdded = 0;
            // deaths：收到死亡通知的次数。
            int deaths = 0;
            turnStartSubscription = BattleEventBus.Subscribe<TurnStartEvent>(_ => turnStarts++, -100);
            turnEndSubscription = BattleEventBus.Subscribe<TurnEndEvent>(_ => turnEnds++, -100);
            buffAddedSubscription = BattleEventBus.Subscribe<BuffAddedEvent>(_ => buffsAdded++, -100);
            unitDeathSubscription = BattleEventBus.Subscribe<UnitDeathEvent>(_ => deaths++, -100);
            BattleEventBus.Publish(new TurnStartEvent(source, 1));
            BattleEventBus.Publish(new TurnEndEvent(source, 1));
            Require(turnStarts == 1 && turnEnds == 1, "Turn event publication failed.");

            // lastDamage：最近一条伤害记录。
            AfterDamageEvent lastDamage = null;
            using (BattleEventBus.Subscribe<BeforeDamageEvent>(battleEvent => battleEvent.Value /= 2, 100))
            using (BattleEventBus.Subscribe<AfterDamageEvent>(battleEvent => lastDamage = battleEvent))
            {
                // damage：伤害数值。
                BattleEffectResult damage = BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, 40));
                Require(damage.AppliedValue == 20 && target.HP == 80, "BeforeDamage modification failed.");
                Require(lastDamage != null && lastDamage.RequestedDamage == 40 && lastDamage.FinalDamage == 20,
                    "AfterDamage snapshot is incorrect.");
            }

            shieldBuff = ScriptableObject.CreateInstance<BuffData>();
            shieldBuff.buffId = "effect_test_shield";
            shieldBuff.buffName = "Effect Test Shield";
            shieldBuff.buffType = BuffType.Shield;
            shieldBuff.durationTurns = 2;
            shieldBuff.maxStacks = 1;
            BattleEffectResolver.Resolve(new ShieldBattleEffect(source, target, shieldBuff, 30));
            Require(buffsAdded == 1, "BuffAdded event was not published.");
            // absorbed：这次由护盾抵消的伤害。
            BattleEffectResult absorbed = BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, 20));
            Require(absorbed.AppliedValue == 0 && absorbed.AbsorbedValue == 20 && target.HP == 80,
                "Shield absorption failed.");

            BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, 999));
            Require(!target.IsAlive, "Defeat settlement failed.");
            Require(deaths == 1, "UnitDeath event was not published exactly once.");
            // revive：复活相关的效果记录。
            BattleEffectResult revive = BattleEffectResolver.Resolve(new ReviveBattleEffect(source, target, 0.3f));
            Require(revive.Succeeded && target.IsAlive && target.HP == 30, "Revive settlement failed.");

            // hitEvents：各次命中产生的事件。
            int hitEvents = 0;
            using (BattleEventBus.Subscribe<AfterDamageEvent>(_ => hitEvents++))
            {
                BattleEffectResolver.Resolve(new MultiHitDamageBattleEffect(source, target, 33, 3));
            }
            Require(hitEvents == 3 && !target.IsAlive, "Multi-hit sequencing or early stop failed.");

            BattleEffectResolver.Resolve(new ReviveBattleEffect(source, target, 0.3f));
            BattleTriggerDispatcher.EndChain();
            // assist：本次验证使用的协战效果。
            BattleEffectResult assist = BattleEffectResolver.Resolve(new AssistAttackBattleEffect(source, target));
            Require(assist.Succeeded && BattleTriggerDispatcher.HasPending, "Assist action was not queued.");
            // assistError：执行协战失败时的说明。
            Require(BattleTriggerDispatcher.ResolveNext(out string assistError) && string.IsNullOrEmpty(assistError),
                "Assist action failed to resolve: " + assistError);
            Require(target.HP == 23, "Assist attack did not use the ally's first valid skill.");

            // fireBefore：操作前的鬼火余额。
            int fireBefore = BattleRuntimeContext.Current.Fire.CurrentFire;
            BattleEffectResolver.Resolve(new ModifyFireBattleEffect(source, -99));
            Require(fireBefore == 4 && BattleRuntimeContext.Current.Fire.CurrentFire == 0,
                "Fire effect bounds failed.");

            aiData = ScriptableObject.CreateInstance<shikigamiDatas>();
            aiAttack = ScriptableObject.CreateInstance<SkillData>();
            aiHeal = ScriptableObject.CreateInstance<SkillData>();
            aiDamageEffect = ScriptableObject.CreateInstance<DamageEffectData>();
            aiHealEffect = ScriptableObject.CreateInstance<HealEffectData>();
            aiAttack.skillName = "AI Free Attack";
            aiAttack.effectRange = SkillRange.Enemy;
            aiDamageEffect.amount = 8;
            aiAttack.effects.Add(aiDamageEffect);
            aiHeal.skillName = "AI Heal";
            aiHeal.effectRange = SkillRange.Friendly;
            aiHeal.cost = 1;
            aiHealEffect.amount = 50;
            aiHeal.effects.Add(aiHealEffect);
            aiData.shikskill = new[] { aiAttack, aiHeal };
            source.curshiki = aiData;
            // noFireChoice：鬼火不足场景下 AI 的选择。
            BattleSkillRequest noFireChoice = BattleEnemyAI.ChooseAction(source);
            Require(noFireChoice != null && noFireChoice.skill == aiAttack,
                "AI selected a skill it could not afford.");
            BattleRuntimeContext.Current.Fire.Modify(4);
            assistant.SetHp(5);
            // lowHpChoice：低血量场景下 AI 的选择。
            BattleSkillRequest lowHpChoice = BattleEnemyAI.ChooseAction(source);
            Require(lowHpChoice != null && lowHpChoice.skill == aiHeal && lowHpChoice.targets.Contains(assistant),
                "AI did not switch to healing for a critical ally.");
            // migratedSave：完成格式迁移后的存档。
            // migrationError：迁移失败时的原因。
            Require(PlayerSaveManager.TryDeserialize("{\"gold\":25}", out PlayerSaveData migratedSave,
                    out string migrationError) && migratedSave.saveVersion == 2 &&
                    migratedSave.completedStageIds != null && migratedSave.resources != null,
                "Legacy save migration failed: " + migrationError);
            Require(!PlayerSaveManager.TryDeserialize("{broken", out _, out _),
                "Damaged save JSON should be rejected.");
            BattleRandom.Initialize(20260826);
            // randomA：第一次取得的随机结果。
            int randomA = BattleRandom.Range(0, 100000);
            // randomB：用于重复性对照的随机结果。
            float randomB = BattleRandom.Value;
            BattleRandom.Initialize(20260826);
            Require(randomA == BattleRandom.Range(0, 100000) && Mathf.Approximately(randomB, BattleRandom.Value),
                "Seeded battle random sequence is not deterministic.");
            Debug.Log("Effect smoke validation passed: damage events, shield, defeat, revive, multi-hit, assist, and fire.");
        }
        finally
        {
            turnStartSubscription?.Dispose();
            turnEndSubscription?.Dispose();
            buffAddedSubscription?.Dispose();
            unitDeathSubscription?.Dispose();
            BattleTriggerDispatcher.EndChain();
            BattleRuntimeContext.ResetCurrent();
            if (shieldBuff != null) Object.DestroyImmediate(shieldBuff);
            if (assistantDamage != null) Object.DestroyImmediate(assistantDamage);
            if (assistantSkill != null) Object.DestroyImmediate(assistantSkill);
            if (assistantData != null) Object.DestroyImmediate(assistantData);
            if (aiDamageEffect != null) Object.DestroyImmediate(aiDamageEffect);
            if (aiHealEffect != null) Object.DestroyImmediate(aiHealEffect);
            if (aiAttack != null) Object.DestroyImmediate(aiAttack);
            if (aiHeal != null) Object.DestroyImmediate(aiHeal);
            if (aiData != null) Object.DestroyImmediate(aiData);
            if (sourceObject != null) Object.DestroyImmediate(sourceObject);
            if (targetObject != null) Object.DestroyImmediate(targetObject);
            if (assistantObject != null) Object.DestroyImmediate(assistantObject);
        }
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException(message);
    }

    [MenuItem("YYS/Validation/Build Windows Verification %&w")]
    public static void BuildWindowsVerification()
    {
        // scenes：要检查或恢复的场景集合。
        var scenes = new List<string>();
        // scene：当前读取的场景。
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled && !string.IsNullOrEmpty(scene.path)) scenes.Add(scene.path);

        // outputDirectory：存放本次输出的目录。
        string outputDirectory = Path.GetFullPath("Builds/Verification");
        Directory.CreateDirectory(outputDirectory);
        // options：启动测试所用的参数。
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = Path.Combine(outputDirectory, "YYS_Verification.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        };

        // report：本次验证收集的报告。
        BuildReport report = BuildPipeline.BuildPlayer(options);
        // summary：本次验证汇总信息。
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"Windows verification build passed: {summary.totalSize} bytes, " +
                      $"{summary.totalTime.TotalSeconds:F2}s, {summary.totalWarnings} warnings.");
        }
        else
        {
            Debug.LogError($"Windows verification build failed: {summary.result}, " +
                           $"{summary.totalErrors} errors, {summary.totalWarnings} warnings.");
        }
    }

    static string GetHierarchyPath(Transform transform)
    {
        // path：读取或保存对象的位置。
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }

    sealed class CoreTestCallbacks : ICallbacks
    {
        // 收集未通过的测试。
        int failures;

        public void RunStarted(ITestAdaptor testsToRun)
        {
            failures = 0;
            Debug.Log("Core EditMode test run started.");
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            if (failures == 0 && result.PassCount > 0)
                Debug.Log($"Core EditMode tests passed: {result.PassCount} passed, 0 failed.");
            else
                Debug.LogError($"Core EditMode tests failed: {result.PassCount} passed, {failures} failed.");

            if (testRunner != null)
                Object.DestroyImmediate(testRunner);
            testRunner = null;
            testCallbacks = null;
            EditorApplication.delayCall += CheckBuildScenes;
        }

        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (!result.HasChildren && result.FailCount > 0)
            {
                failures++;
                Debug.LogError($"Core test failed: {result.FullName}\n{result.Message}\n{result.StackTrace}");
            }
        }
    }
}
