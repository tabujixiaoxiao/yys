// 组织自动化对战，比较固定种子下的事件并输出集成测试报告。
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class BattleIntegrationSuiteReport
{
    public string generatedUtc;
    public bool success;
    public int scenarioCount;
    public int deterministicRuns;
    public bool deterministicMatch;
    public string deterministicMessage;
    public List<BattleValidationReport> scenarios = new List<BattleValidationReport>();
}

[InitializeOnLoad]
public static class BattleIntegrationValidation
{
    const string RequestedKey = "YYS.BattleIntegration.Requested";
    const string OriginalSceneKey = "YYS.BattleIntegration.OriginalScene";
    const string BatchModeKey = "YYS.BattleIntegration.BatchMode";
    const string JsonPath = "Assets/yys/Docs/BattleIntegrationValidation.json";
    const string MarkdownPath = "Assets/yys/Docs/BattleIntegrationValidation.md";
    static bool running;
    static double batchStartEarliest;

    static BattleIntegrationValidation()
    {
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        if (SessionState.GetBool(RequestedKey, false) && SessionState.GetBool(BatchModeKey, false) &&
            !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            batchStartEarliest = EditorApplication.timeSinceStartup + 2d;
            EditorApplication.update += StartBatchWhenReady;
        }
    }

    // 主要调用：SceneManager.GetActiveScene()。
    [MenuItem("YYS/Validation/Run Full 3v3 PlayMode Suite %&i")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || running) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene active = SceneManager.GetActiveScene();
        SessionState.SetString(OriginalSceneKey, active.IsValid() ? active.path : string.Empty);
        SessionState.SetBool(RequestedKey, true);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    public static void RunBatch()
    {
        SessionState.SetString(OriginalSceneKey, string.Empty);
        SessionState.SetBool(BatchModeKey, true);
        SessionState.SetBool(RequestedKey, true);
        batchStartEarliest = EditorApplication.timeSinceStartup + 2d;
        EditorApplication.update -= StartBatchWhenReady;
        EditorApplication.update += StartBatchWhenReady;
    }

    static void StartBatchWhenReady()
    {
        if (EditorApplication.timeSinceStartup < batchStartEarliest ||
            EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= StartBatchWhenReady;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RequestedKey, false) && !running)
            RunSuiteInPlayMode();
        else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(RequestedKey, false))
        {
            SessionState.SetBool(RequestedKey, false);
            string original = SessionState.GetString(OriginalSceneKey, string.Empty);
            if (!string.IsNullOrEmpty(original) && File.Exists(original))
                EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
            AssetDatabase.Refresh();
        }
    }

    // 主要调用：BattleScenarioRunner.RunAsync()、BattleReplayComparer.Compare()。
    static async void RunSuiteInPlayMode()
    {
        running = true;
        BattleIntegrationSuiteReport suite = new BattleIntegrationSuiteReport
        {
            generatedUtc = DateTime.UtcNow.ToString("O"),
            deterministicRuns = 10,
            deterministicMatch = true
        };
        try
        {
            List<BattleScenario> scenarios = BuildScenarios();
            suite.scenarioCount = scenarios.Count;
            for (int i = 0; i < scenarios.Count; i++)
            {
                BattleValidationReport report = await BattleScenarioRunner.RunAsync(scenarios[i]);
                suite.scenarios.Add(report);
                await Task.Yield();
            }

            BattleScenario deterministic = BuildDeterministicScenario();
            BattleReplayRecord expected = null;
            for (int i = 0; i < suite.deterministicRuns; i++)
            {
                deterministic.scenarioId = "determinism-run-" + (i + 1);
                BattleValidationReport report = await BattleScenarioRunner.RunAsync(deterministic);
                await Task.Yield();
                BattleReplayRecord actual = ToReplayRecord(report);
                if (expected == null)
                {
                    expected = actual;
                    continue;
                }
                BattleReplayComparisonResult comparison = BattleReplayComparer.Compare(expected, actual);
                if (!comparison.matched)
                {
                    suite.deterministicMatch = false;
                    suite.deterministicMessage = "Run " + (i + 1) + ": " + comparison.message;
                    break;
                }
            }
            if (suite.deterministicMatch)
                suite.deterministicMessage = "10/10 runs produced the same event sequence and result hash.";

            suite.success = suite.deterministicMatch && suite.scenarios.TrueForAll(report => report.success);
            WriteReports(suite);
            Debug.Log("[BattleIntegration] " + (suite.success ? "PASSED" : "FAILED") +
                ": " + suite.scenarioCount + " scenarios, " + suite.deterministicMessage);
        }
        catch (Exception exception)
        {
            suite.success = false;
            suite.deterministicMessage = exception.ToString();
            WriteReports(suite);
            Debug.LogException(exception);
        }
        finally
        {
            running = false;
            if (SessionState.GetBool(BatchModeKey, false))
            {
                SessionState.SetBool(BatchModeKey, false);
                SessionState.SetBool(RequestedKey, false);
                EditorApplication.Exit(suite.success ? 0 : 1);
            }
            else
            {
                EditorApplication.ExitPlaymode();
            }
        }
    }

    static List<BattleScenario> BuildScenarios()
    {
        return new List<BattleScenario>
        {
            BuildScenario("baseline-3v3", 1101, new[] { "4", "5", "6" }, new[] { "7", "8", "9" }, 160),
            BuildScenario("passive-multihit-assist", 2202, new[] { "13", "14", "4" }, new[] { "13", "14", "5" }, 170),
            BuildScenario("shield-dispel-revive", 3303, new[] { "14", "13", "10" }, new[] { "11", "12", "13" }, 155),
            BuildScenario("speed-and-control", 4404, new[] { "6", "8", "10" }, new[] { "5", "7", "9" }, 150),
            BuildScenario("resource-pressure", 5505, new[] { "13", "4", "14" }, new[] { "14", "13", "6" }, 190)
        };
    }

    static BattleScenario BuildDeterministicScenario()
    {
        return BuildScenario("determinism", 8675309,
            new[] { "13", "14", "4" }, new[] { "13", "14", "5" }, 160);
    }

    static BattleScenario BuildScenario(string id, int seed, string[] allies, string[] enemies, int hp)
    {
        BattleScenario scenario = new BattleScenario
        {
            scenarioId = id,
            seed = seed,
            maxTurns = 100,
            timeoutSeconds = 30f,
            requiredEvents = new List<BattleEventType>
            {
                BattleEventType.BattleStarted,
                BattleEventType.TurnStarted,
                BattleEventType.AIDecision,
                BattleEventType.SkillUsed,
                BattleEventType.Damage,
                BattleEventType.UnitDefeated,
                BattleEventType.BattleEnded
            }
        };
        int idCounter = 100;
        for (int i = 0; i < allies.Length; i++)
            scenario.units.Add(MakeUnit(idCounter++, true, LoadShiki(allies[i]), hp, hp, 12 - i));
        for (int i = 0; i < enemies.Length; i++)
            scenario.units.Add(MakeUnit(idCounter++, false, LoadShiki(enemies[i]), hp, hp, 11 - i));
        return scenario;
    }

    static BattleScenarioUnit MakeUnit(int id, bool ally, shikigamiDatas data, int maxHp, int hp, int speed)
    {
        return new BattleScenarioUnit
        {
            unitId = id,
            ally = ally,
            shikigami = data,
            maxHp = maxHp,
            startingHp = hp,
            speed = speed
        };
    }

    static shikigamiDatas LoadShiki(string id)
    {
        string[] guids = AssetDatabase.FindAssets("t:shikigamiDatas", new[] { "Assets/yys/GameData/ShikigamiData/Shikis" });
        for (int i = 0; i < guids.Length; i++)
        {
            shikigamiDatas data = AssetDatabase.LoadAssetAtPath<shikigamiDatas>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (data != null && data.shikigamiId == id) return data;
        }
        throw new InvalidOperationException("Missing shikigami data for id " + id + ".");
    }

    static BattleReplayRecord ToReplayRecord(BattleValidationReport report)
    {
        return new BattleReplayRecord
        {
            seed = report.seed,
            allyVictory = report.allyVictory,
            finalEventHash = report.eventHash,
            events = new List<BattleReplayEventRecord>(report.events)
        };
    }

    static void WriteReports(BattleIntegrationSuiteReport suite)
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "yys", "Docs"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.GetFullPath(JsonPath), JsonUtility.ToJson(suite, true));

        long averageGc = 0;
        long peakGc = 0;
        double averageMainThread = 0d;
        for (int i = 0; i < suite.scenarios.Count; i++)
        {
            averageGc += suite.scenarios[i].averageGcBytesPerFrame;
            peakGc = Math.Max(peakGc, suite.scenarios[i].peakGcBytesPerFrame);
            averageMainThread += suite.scenarios[i].averageMainThreadMilliseconds;
        }
        int count = Math.Max(1, suite.scenarios.Count);
        string markdown = "# 3v3 Battle Integration Validation\n\n" +
            "Generated: " + suite.generatedUtc + " UTC\n\n" +
            "- Result: **" + (suite.success ? "PASS" : "FAIL") + "**\n" +
            "- Scenarios: " + suite.scenarioCount + "\n" +
            "- Determinism: " + suite.deterministicMessage + "\n" +
            "- Average GC/frame: " + (averageGc / count) + " bytes\n" +
            "- Peak GC/frame: " + peakGc + " bytes\n" +
            "- Average main thread: " + (averageMainThread / count).ToString("F3") + " ms\n\n" +
            "| Scenario | Result | Turns | Events | Hash | Handles after release | Errors |\n" +
            "|---|---|---:|---:|---:|---:|---|\n";
        for (int i = 0; i < suite.scenarios.Count; i++)
        {
            BattleValidationReport report = suite.scenarios[i];
            markdown += "| " + report.scenarioId + " | " + (report.success ? "PASS" : "FAIL") +
                " | " + report.turns + " | " + report.eventCount + " | " + report.eventHash +
                " | " + report.addressableHandlesAfterRelease + " | " +
                string.Join("; ", report.errors).Replace("|", "\\|") + " |\n";
        }
        markdown += "\nRaw machine-readable report: `BattleIntegrationValidation.json`.\n";
        File.WriteAllText(Path.GetFullPath(MarkdownPath), markdown);
    }
}
