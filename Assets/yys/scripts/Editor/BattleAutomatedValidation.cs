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
    static TestRunnerApi testRunner;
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
        Scene activeScene = SceneManager.GetActiveScene();
        int missingCount = 0;
        var checkedScenes = new List<string>();

        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
        {
            if (!buildScene.enabled || string.IsNullOrEmpty(buildScene.path)) continue;

            Scene scene = SceneManager.GetSceneByPath(buildScene.path);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Additive);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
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
        GameObject sourceObject = null;
        GameObject targetObject = null;
        GameObject assistantObject = null;
        BuffData shieldBuff = null;
        shikigamiDatas assistantData = null;
        SkillData assistantSkill = null;
        DamageEffectData assistantDamage = null;
        shikigamiDatas aiData = null;
        SkillData aiAttack = null;
        SkillData aiHeal = null;
        DamageEffectData aiDamageEffect = null;
        HealEffectData aiHealEffect = null;
        System.IDisposable turnStartSubscription = null;
        System.IDisposable turnEndSubscription = null;
        System.IDisposable buffAddedSubscription = null;
        System.IDisposable unitDeathSubscription = null;
        try
        {
            sourceObject = new GameObject("EffectTestSource") { hideFlags = HideFlags.HideAndDontSave };
            targetObject = new GameObject("EffectTestTarget") { hideFlags = HideFlags.HideAndDontSave };
            assistantObject = new GameObject("EffectTestAssistant") { hideFlags = HideFlags.HideAndDontSave };
            Shikimanager source = sourceObject.AddComponent<Shikimanager>();
            Shikimanager target = targetObject.AddComponent<Shikimanager>();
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

            int turnStarts = 0;
            int turnEnds = 0;
            int buffsAdded = 0;
            int deaths = 0;
            turnStartSubscription = BattleEventBus.Subscribe<TurnStartEvent>(_ => turnStarts++, -100);
            turnEndSubscription = BattleEventBus.Subscribe<TurnEndEvent>(_ => turnEnds++, -100);
            buffAddedSubscription = BattleEventBus.Subscribe<BuffAddedEvent>(_ => buffsAdded++, -100);
            unitDeathSubscription = BattleEventBus.Subscribe<UnitDeathEvent>(_ => deaths++, -100);
            BattleEventBus.Publish(new TurnStartEvent(source, 1));
            BattleEventBus.Publish(new TurnEndEvent(source, 1));
            Require(turnStarts == 1 && turnEnds == 1, "Turn event publication failed.");

            AfterDamageEvent lastDamage = null;
            using (BattleEventBus.Subscribe<BeforeDamageEvent>(battleEvent => battleEvent.Value /= 2, 100))
            using (BattleEventBus.Subscribe<AfterDamageEvent>(battleEvent => lastDamage = battleEvent))
            {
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
            BattleEffectResult absorbed = BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, 20));
            Require(absorbed.AppliedValue == 0 && absorbed.AbsorbedValue == 20 && target.HP == 80,
                "Shield absorption failed.");

            BattleEffectResolver.Resolve(new DamageBattleEffect(source, target, 999));
            Require(!target.IsAlive, "Defeat settlement failed.");
            Require(deaths == 1, "UnitDeath event was not published exactly once.");
            BattleEffectResult revive = BattleEffectResolver.Resolve(new ReviveBattleEffect(source, target, 0.3f));
            Require(revive.Succeeded && target.IsAlive && target.HP == 30, "Revive settlement failed.");

            int hitEvents = 0;
            using (BattleEventBus.Subscribe<AfterDamageEvent>(_ => hitEvents++))
            {
                BattleEffectResolver.Resolve(new MultiHitDamageBattleEffect(source, target, 33, 3));
            }
            Require(hitEvents == 3 && !target.IsAlive, "Multi-hit sequencing or early stop failed.");

            BattleEffectResolver.Resolve(new ReviveBattleEffect(source, target, 0.3f));
            BattleTriggerDispatcher.EndChain();
            BattleEffectResult assist = BattleEffectResolver.Resolve(new AssistAttackBattleEffect(source, target));
            Require(assist.Succeeded && BattleTriggerDispatcher.HasPending, "Assist action was not queued.");
            Require(BattleTriggerDispatcher.ResolveNext(out string assistError) && string.IsNullOrEmpty(assistError),
                "Assist action failed to resolve: " + assistError);
            Require(target.HP == 23, "Assist attack did not use the ally's first valid skill.");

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
            BattleSkillRequest noFireChoice = BattleEnemyAI.ChooseAction(source);
            Require(noFireChoice != null && noFireChoice.skill == aiAttack,
                "AI selected a skill it could not afford.");
            BattleRuntimeContext.Current.Fire.Modify(4);
            assistant.SetHp(5);
            BattleSkillRequest lowHpChoice = BattleEnemyAI.ChooseAction(source);
            Require(lowHpChoice != null && lowHpChoice.skill == aiHeal && lowHpChoice.targets.Contains(assistant),
                "AI did not switch to healing for a critical ally.");
            Require(PlayerSaveManager.TryDeserialize("{\"gold\":25}", out PlayerSaveData migratedSave,
                    out string migrationError) && migratedSave.saveVersion == 2 &&
                    migratedSave.completedStageIds != null && migratedSave.resources != null,
                "Legacy save migration failed: " + migrationError);
            Require(!PlayerSaveManager.TryDeserialize("{broken", out _, out _),
                "Damaged save JSON should be rejected.");
            BattleRandom.Initialize(20260826);
            int randomA = BattleRandom.Range(0, 100000);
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
        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled && !string.IsNullOrEmpty(scene.path)) scenes.Add(scene.path);

        string outputDirectory = Path.GetFullPath("Builds/Verification");
        Directory.CreateDirectory(outputDirectory);
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = Path.Combine(outputDirectory, "YYS_Verification.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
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
