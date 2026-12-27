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
    // 报告生成的 UTC 时间。
    public string generatedUtc;
    // 验证是否通过。
    public bool success;
    // 参与验证的场景数。
    public int scenarioCount;
    // 相同种子下的重复运行记录。
    public int deterministicRuns;
    // 重复运行结果是否一致。
    public bool deterministicMatch;
    // 一致性比较的说明。
    public string deterministicMessage;
    // 参与集成验证的场景集合。
    public List<BattleValidationReport> scenarios = new List<BattleValidationReport>();
}

[InitializeOnLoad]
public static class BattleIntegrationValidation
{
    // 跨编辑器状态记录验证请求的键。
    const string RequestedKey = "YYS.BattleIntegration.Requested";
    // 记录验证前场景的键。
    const string OriginalSceneKey = "YYS.BattleIntegration.OriginalScene";
    // 记录批处理模式的键。
    const string BatchModeKey = "YYS.BattleIntegration.BatchMode";
    // 机器可读的报告路径。
    const string JsonPath = "Assets/yys/Docs/BattleIntegrationValidation.json";
    // 供人阅读的报告路径。
    const string MarkdownPath = "Assets/yys/Docs/BattleIntegrationValidation.md";
    // 验证是否仍在运行。
    static bool running;
    // 允许开始批量验证的最早时刻。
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
        // active：当前生效或正在使用的项。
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
            // original：开始验证前保存的原始状态。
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
        // suite：组织本次验证的用例集合。
        BattleIntegrationSuiteReport suite = new BattleIntegrationSuiteReport
        {
            generatedUtc = DateTime.UtcNow.ToString("O"),
            deterministicRuns = 10,
            deterministicMatch = true
        };
        try
        {
            // scenarios：参与集成验证的场景集合。
            List<BattleScenario> scenarios = BuildScenarios();
            suite.scenarioCount = scenarios.Count;
            // i：遍历 scenarios 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < scenarios.Count; i++)
            {
                // report：本次验证收集的报告。
                BattleValidationReport report = await BattleScenarioRunner.RunAsync(scenarios[i]);
                suite.scenarios.Add(report);
                await Task.Yield();
            }

            // deterministic：用于检验重复运行一致性的数据。
            BattleScenario deterministic = BuildDeterministicScenario();
            // expected：用作比较基准的预期结果。
            BattleReplayRecord expected = null;
            // i：本轮遍历的下标。
            for (int i = 0; i < suite.deterministicRuns; i++)
            {
                deterministic.scenarioId = "determinism-run-" + (i + 1);
                // report：本次验证收集的报告。
                BattleValidationReport report = await BattleScenarioRunner.RunAsync(deterministic);
                await Task.Yield();
                // actual：实际运行得到的结果，供对照验证。
                BattleReplayRecord actual = ToReplayRecord(report);
                if (expected == null)
                {
                    expected = actual;
                    continue;
                }
                // comparison：比较两项后得到的排序依据。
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
        // exception：当前捕获的异常。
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
        // scenario：本轮运行的场景用例。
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
        // idCounter：分配下一个测试单位编号的计数器。
        int idCounter = 100;
        // i：遍历 allies 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < allies.Length; i++)
            scenario.units.Add(MakeUnit(idCounter++, true, LoadShiki(allies[i]), hp, hp, 12 - i));
        // i：遍历 enemies 时的下标，从当前位置取出本轮要处理的元素。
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
        // guids：搜索得到的资源唯一标识集合。
        string[] guids = AssetDatabase.FindAssets("t:shikigamiDatas", new[] { "Assets/yys/GameData/ShikigamiData/Shikis" });
        // i：遍历 guids 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < guids.Length; i++)
        {
            // data：当前处理的配置或数据对象。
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
        // root：本组对象的根节点。
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "yys", "Docs"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.GetFullPath(JsonPath), JsonUtility.ToJson(suite, true));

        // averageGc：平均每帧的托管内存分配。
        long averageGc = 0;
        // peakGc：采样中单帧托管分配的峰值。
        long peakGc = 0;
        // averageMainThread：主线程平均耗时。
        double averageMainThread = 0d;
        // i：遍历 suite.scenarios 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < suite.scenarios.Count; i++)
        {
            averageGc += suite.scenarios[i].averageGcBytesPerFrame;
            peakGc = Math.Max(peakGc, suite.scenarios[i].peakGcBytesPerFrame);
            averageMainThread += suite.scenarios[i].averageMainThreadMilliseconds;
        }
        // count：当前满足条件或需要处理的数量。
        int count = Math.Max(1, suite.scenarios.Count);
        // markdown：拼接可读报告的文字缓冲区。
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
        // i：遍历 suite.scenarios 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < suite.scenarios.Count; i++)
        {
            // report：本次验证收集的报告。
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
