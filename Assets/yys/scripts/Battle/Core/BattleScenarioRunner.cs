// 按场景配置创建测试双方，驱动真实状态机并收集验证结果。
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;
using Object = UnityEngine.Object;

[Serializable]
public sealed class BattleScenarioUnit
{
    public int unitId;
    public bool ally;
    public shikigamiDatas shikigami;
    public int maxHp = 180;
    public int startingHp = 180;
    public int speed = 10;
}

[Serializable]
public sealed class BattleScenario
{
    public string scenarioId = "battle-validation";
    public int seed = 20260827;
    public int maxTurns = 80;
    public float timeoutSeconds = 25f;
    public List<BattleScenarioUnit> units = new List<BattleScenarioUnit>();
    public List<BattleEventType> requiredEvents = new List<BattleEventType>();
}

[Serializable]
public sealed class BattleValidationReport
{
    public string scenarioId;
    public bool success;
    public bool timedOut;
    public bool allyVictory;
    public int seed;
    public int turns;
    public int eventCount;
    public int eventHash;
    public int addressableHandlesBeforeRelease;
    public int addressableHandlesAfterRelease;
    public int eventSubscribersAfterReset;
    public int activePoolObjects;
    public long averageGcBytesPerFrame;
    public long peakGcBytesPerFrame;
    public long totalUsedMemoryBytes;
    public double averageMainThreadMilliseconds;
    public string floatingTextPool;
    public string buffIconPool;
    public string impactPool;
    public List<string> stateSequence = new List<string>();
    public List<string> errors = new List<string>();
    public List<BattleReplayEventRecord> events = new List<BattleReplayEventRecord>();

    public string ToJson(bool pretty = true) => JsonUtility.ToJson(this, pretty);
}

public sealed class BattleScenarioRunner : MonoBehaviour
{
    public static async Task<BattleValidationReport> RunAsync(BattleScenario scenario)
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("BattleScenarioRunner requires Play Mode.");
        if (scenario == null) throw new ArgumentNullException(nameof(scenario));
        GameObject host = new GameObject("BattleScenarioRunner_" + scenario.scenarioId);
        BattleScenarioRunner runner = host.AddComponent<BattleScenarioRunner>();
        return await runner.RunInternalAsync(scenario);
    }

    // 建立测试场景，循环提交模拟行动，结束时清理临时对象和运行状态。
    // 涉及的调用：Shikimanager.SetHp()、BattleReplayService.SetNextBattleSeed()。
    async Task<BattleValidationReport> RunInternalAsync(BattleScenario scenario)
    {
        BattleValidationReport report = new BattleValidationReport
        {
            scenarioId = scenario.scenarioId,
            seed = scenario.seed
        };
        List<GameObject> ownedObjects = new List<GameObject>();
        List<Shikimanager> units = new List<Shikimanager>();
        ProfilerRecorder gcRecorder = default;
        ProfilerRecorder memoryRecorder = default;
        ProfilerRecorder mainThreadRecorder = default;
        long frameCount = 0;
        long totalGc = 0;
        long totalMainThreadNs = 0;
        BattleState previousState = BattleState.BattleEnd;
        bool hasPreviousState = false;
        Action<BattleState> stateHandler = state =>
        {
            report.stateSequence.Add(state.ToString());
            if (hasPreviousState && !IsLegalTransition(previousState, state))
                report.errors.Add("Illegal state transition: " + previousState + " -> " + state + ".");
            previousState = state;
            hasPreviousState = true;
        };

        try
        {
            ValidateScenario(scenario, report);
            if (report.errors.Count > 0) return report;

            gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            memoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");

            GameObject battleRoot = new GameObject("BattleScenarioUnits");
            ownedObjects.Add(battleRoot);
            for (int i = 0; i < scenario.units.Count; i++)
            {
                BattleScenarioUnit definition = scenario.units[i];
                GameObject unitObject = new GameObject((definition.ally ? "Ally_" : "Enemy_") + definition.unitId);
                unitObject.transform.SetParent(battleRoot.transform, false);
                Shikimanager unit = unitObject.AddComponent<Shikimanager>();
                unitObject.AddComponent<BuffController>();
                unit.Id = definition.unitId;
                unit.friend = definition.ally;
                unit.battleSide = definition.ally ? BattleSide.Ally : BattleSide.Enemy;
                unit.curshiki = definition.shikigami;
                unit.maxHP = Mathf.Max(1, definition.maxHp);
                unit.stspeed = Mathf.Max(1, definition.speed);
                unit.isDead = false;
                unit.SetHp(Mathf.Clamp(definition.startingHp, 1, unit.maxHP));
                units.Add(unit);
            }

            BattleResultController.SuppressPresentation = true;
            BattleResultController resultController = battleRoot.AddComponent<BattleResultController>();
            resultController.allyUnits = units.FindAll(unit => unit.friend).ToArray();
            resultController.enemyUnits = units.FindAll(unit => !unit.friend).ToArray();

            BattleStateMachine.StateChanged += stateHandler;
            BattleReplayService.SetNextBattleSeed(scenario.seed);
            BattleRuntimeContext context = BattleRuntimeContext.Create(units);
            BattleStateMachine machine = BattleStateMachine.EnsureExists(context);
            machine.enemyDecisionDelay = 0f;
            machine.actionDisplayDuration = 0f;
            machine.reactionDisplayDuration = 0f;
            machine.enableSkillPresentation = false;

            float startedAt = Time.realtimeSinceStartup;
            while (BattleStateMachine.CurrentState != BattleState.BattleEnd)
            {
                if (BattleStateMachine.CurrentState == BattleState.PlayerInput && BattleStateMachine.CurrentActor != null)
                {
                    BattleSkillRequest request = BattleEnemyAI.ChooseAction(BattleStateMachine.CurrentActor);
                    if (request == null)
                    {
                        report.errors.Add("Player automation found no legal action for unit " +
                            BattleStateMachine.CurrentActor.Id + ".");
                        break;
                    }
                    request.source = BattleActionSource.Player;
                    if (!BattleStateMachine.SubmitPlayerAction(request, out string submitError))
                    {
                        report.errors.Add("Player action rejected: " + submitError);
                        break;
                    }
                }

                if (Time.realtimeSinceStartup - startedAt > Mathf.Max(1f, scenario.timeoutSeconds) ||
                    BattleEventLog.TurnNumber > Mathf.Max(1, scenario.maxTurns))
                {
                    report.timedOut = true;
                    report.errors.Add("Battle did not finish within " + scenario.timeoutSeconds +
                        " seconds / " + scenario.maxTurns + " turns.");
                    break;
                }

                AccumulateProfilerSamples(gcRecorder, mainThreadRecorder, ref frameCount, ref totalGc,
                    ref totalMainThreadNs, ref report.peakGcBytesPerFrame);
                await Task.Yield();
            }

            float poolDrainStartedAt = Time.realtimeSinceStartup;
            while (GetActivePoolObjectCount() > 0 && Time.realtimeSinceStartup - poolDrainStartedAt < 1f)
                await Task.Yield();

            CaptureReport(report, scenario);
            report.averageGcBytesPerFrame = frameCount == 0 ? 0 : totalGc / frameCount;
            report.averageMainThreadMilliseconds = frameCount == 0 ? 0d :
                totalMainThreadNs / (double)frameCount / 1000000d;
            report.totalUsedMemoryBytes = memoryRecorder.Valid ? memoryRecorder.LastValue : 0;
            report.addressableHandlesBeforeRelease = GameDataService.ActiveHandleCount;
            report.floatingTextPool = FloatingCombatTextController.PoolStatistics;
            report.buffIconPool = BuffStatusUIManager.PoolStatistics;
            report.impactPool = BattleFeedbackController.PoolStatistics;
            report.activePoolObjects = GetActivePoolObjectCount();
            ValidateReport(report, scenario);
        }
        catch (Exception exception)
        {
            report.errors.Add(exception.GetType().Name + ": " + exception.Message);
        }
        finally
        {
            BattleStateMachine.StateChanged -= stateHandler;
            gcRecorder.Dispose();
            memoryRecorder.Dispose();
            mainThreadRecorder.Dispose();
            BattleStateMachine.ResetBattleState();
            BattleResultController.SuppressPresentation = false;
            BattleStateMachine machine = Object.FindObjectOfType<BattleStateMachine>();
            if (machine != null) Object.Destroy(machine.gameObject);
            GameDataService.Release();
            BattleRuntimeContext.ResetCurrent();
            report.addressableHandlesAfterRelease = GameDataService.ActiveHandleCount;
            report.eventSubscribersAfterReset = BattleEventBus.TotalSubscriberCount;
            for (int i = 0; i < ownedObjects.Count; i++)
                if (ownedObjects[i] != null) Object.Destroy(ownedObjects[i]);
            if (gameObject != null) Object.Destroy(gameObject);
        }

        report.success = !report.timedOut && report.errors.Count == 0 &&
            report.addressableHandlesAfterRelease == 0 && report.eventSubscribersAfterReset == 0;
        return report;
    }

    // 主要调用：BattleResultController.CheckBattleResult()、BattleReplayComparer.cs 中的 BattleReplayEventRecord.From()。
    static void CaptureReport(BattleValidationReport report, BattleScenario scenario)
    {
        report.turns = BattleEventLog.TurnNumber;
        if (BattleResultController.CheckBattleResult(out bool allyVictory)) report.allyVictory = allyVictory;
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        report.eventCount = records.Count;
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < records.Count; i++)
            {
                BattleEventRecord record = records[i];
                report.events.Add(BattleReplayEventRecord.From(record));
                hash = hash * 31 + (int)record.eventType;
                hash = hash * 31 + record.actorId;
                hash = hash * 31 + record.targetId;
                hash = hash * 31 + record.value;
            }
            report.eventHash = hash;
        }
    }

    static void ValidateReport(BattleValidationReport report, BattleScenario scenario)
    {
        if (report.stateSequence.Count == 0 || report.stateSequence[report.stateSequence.Count - 1] != BattleState.BattleEnd.ToString())
            report.errors.Add("State machine did not reach BattleEnd.");
        if (report.turns <= 0) report.errors.Add("No turn was executed.");
        if (report.activePoolObjects != 0)
            report.errors.Add("Object pools still have " + report.activePoolObjects + " active objects.");

        Dictionary<int, int> skillsPerTurn = new Dictionary<int, int>();
        for (int i = 0; i < report.events.Count; i++)
        {
            BattleReplayEventRecord record = report.events[i];
            if (record.eventType != BattleEventType.SkillUsed || record.details == BattleActionSource.System.ToString()) continue;
            skillsPerTurn.TryGetValue(record.turnNumber, out int count);
            count++;
            skillsPerTurn[record.turnNumber] = count;
            if (count > 1) report.errors.Add("Turn " + record.turnNumber + " executed more than one primary skill.");
        }

        for (int i = 0; i < scenario.requiredEvents.Count; i++)
        {
            BattleEventType required = scenario.requiredEvents[i];
            if (!report.events.Exists(record => record.eventType == required))
                report.errors.Add("Required event was not observed: " + required + ".");
        }
    }

    static void ValidateScenario(BattleScenario scenario, BattleValidationReport report)
    {
        if (scenario.units == null || scenario.units.Count != 6)
            report.errors.Add("Scenario must contain exactly six units.");
        HashSet<int> ids = new HashSet<int>();
        int allies = 0;
        int enemies = 0;
        if (scenario.units == null) return;
        for (int i = 0; i < scenario.units.Count; i++)
        {
            BattleScenarioUnit unit = scenario.units[i];
            if (unit == null || unit.shikigami == null)
                report.errors.Add("Scenario unit " + i + " has no shikigami data.");
            else if (!ids.Add(unit.unitId)) report.errors.Add("Duplicate unit id: " + unit.unitId + ".");
            if (unit != null && unit.ally) allies++; else enemies++;
        }
        if (allies != 3 || enemies != 3) report.errors.Add("Scenario must be 3 allies versus 3 enemies.");
    }

    static void AccumulateProfilerSamples(ProfilerRecorder gc, ProfilerRecorder mainThread,
        ref long frameCount, ref long totalGc, ref long totalMainThreadNs, ref long peakGc)
    {
        frameCount++;
        if (gc.Valid)
        {
            long value = gc.LastValue;
            totalGc += value;
            peakGc = Math.Max(peakGc, value);
        }
        if (mainThread.Valid) totalMainThreadNs += mainThread.LastValue;
    }

    static int GetActivePoolObjectCount()
    {
        return FloatingCombatTextController.ActivePoolObjects + BuffStatusUIManager.ActivePoolObjects +
            BattleFeedbackController.ActivePoolObjects;
    }

    static bool IsLegalTransition(BattleState from, BattleState to)
    {
        if (from == to) return from == BattleState.TurnEnd || from == BattleState.ReactionResolve;
        switch (from)
        {
            case BattleState.BattleStart: return to == BattleState.CheckResult;
            case BattleState.CheckResult: return to == BattleState.TurnStart || to == BattleState.BattleEnd;
            case BattleState.TurnStart: return to == BattleState.BuffResolve || to == BattleState.ReactionResolve;
            case BattleState.BuffResolve: return to == BattleState.PlayerInput || to == BattleState.EnemyDecision ||
                to == BattleState.TurnEnd || to == BattleState.CheckResult || to == BattleState.ReactionResolve;
            case BattleState.PlayerInput: return to == BattleState.SkillExecute || to == BattleState.BattleEnd;
            case BattleState.EnemyDecision: return to == BattleState.SkillExecute || to == BattleState.TurnEnd;
            case BattleState.SkillExecute: return to == BattleState.TurnEnd || to == BattleState.ReactionResolve;
            case BattleState.ReactionResolve: return to != BattleState.BattleStart;
            case BattleState.TurnEnd: return to == BattleState.CheckResult || to == BattleState.ReactionResolve;
            default: return false;
        }
    }
}
