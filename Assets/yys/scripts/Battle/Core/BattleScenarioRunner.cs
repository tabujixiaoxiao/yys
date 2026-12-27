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
    // 本局用于查找单位的 ID。
    public int unitId;
    // 是否属于我方。
    public bool ally;
    // 单位使用的角色配置。
    public shikigamiDatas shikigami;
    // 生命值上限。
    public int maxHp = 180;
    // 开场时的实际生命值。
    public int startingHp = 180;
    // 决定行动间隔的速度。
    public int speed = 10;
}

[Serializable]
public sealed class BattleScenario
{
    // 用于区分测试场景的编号。
    public string scenarioId = "battle-validation";
    // 用于重现同一组随机选择的种子。
    public int seed = 20260827;
    // 超过此回合数就停止验证。
    public int maxTurns = 80;
    // 等待完成的时间上限，单位为秒。
    public float timeoutSeconds = 25f;
    // 参与当前流程的单位集合。
    public List<BattleScenarioUnit> units = new List<BattleScenarioUnit>();
    // 该用例必须观察到的事件类型。
    public List<BattleEventType> requiredEvents = new List<BattleEventType>();
}

[Serializable]
public sealed class BattleValidationReport
{
    // 用于区分测试场景的编号。
    public string scenarioId;
    // 验证是否通过。
    public bool success;
    // 本次运行是否超过时间限制。
    public bool timedOut;
    // 本局是否由我方获胜。
    public bool allyVictory;
    // 用于重现同一组随机选择的种子。
    public int seed;
    // 推进的回合数或进度。
    public int turns;
    // 本局记录的事件总数。
    public int eventCount;
    // 用来比较两次运行结果的事件摘要。
    public int eventHash;
    // 释放前仍持有的资源句柄数。
    public int addressableHandlesBeforeRelease;
    // 释放后剩余的资源句柄数。
    public int addressableHandlesAfterRelease;
    // 重置后仍然注册的监听者数。
    public int eventSubscribersAfterReset;
    // 池中借出尚未归还的对象数。
    public int activePoolObjects;
    // 每帧平均托管分配字节数。
    public long averageGcBytesPerFrame;
    // 单帧托管分配峰值，单位为字节。
    public long peakGcBytesPerFrame;
    // 已使用的内存字节数。
    public long totalUsedMemoryBytes;
    // 主线程单帧平均耗时，单位为毫秒。
    public double averageMainThreadMilliseconds;
    // 飘字池的使用统计。
    public string floatingTextPool;
    // 状态图标池的使用统计。
    public string buffIconPool;
    // 重复利用受击特效对象的池。
    public string impactPool;
    // 按先后记录的状态机阶段。
    public List<string> stateSequence = new List<string>();
    // 运行中收集的错误信息。
    public List<string> errors = new List<string>();
    // 按发生顺序保存的事件。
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
        // host：挂载运行组件的宿主对象。
        GameObject host = new GameObject("BattleScenarioRunner_" + scenario.scenarioId);
        // runner：负责推进用例的运行器。
        BattleScenarioRunner runner = host.AddComponent<BattleScenarioRunner>();
        return await runner.RunInternalAsync(scenario);
    }

    // 建立测试场景，循环提交模拟行动，结束时清理临时对象和运行状态。
    // 涉及的调用：Shikimanager.SetHp()、BattleReplayService.SetNextBattleSeed()。
    async Task<BattleValidationReport> RunInternalAsync(BattleScenario scenario)
    {
        // report：本次验证收集的报告。
        BattleValidationReport report = new BattleValidationReport
        {
            scenarioId = scenario.scenarioId,
            seed = scenario.seed
        };
        // ownedObjects：本次创建并需要在结束时清理的对象。
        List<GameObject> ownedObjects = new List<GameObject>();
        // units：参与当前流程的单位集合。
        List<Shikimanager> units = new List<Shikimanager>();
        // gcRecorder：记录托管内存分配的采样器。
        ProfilerRecorder gcRecorder = default;
        // memoryRecorder：采样内存使用量的记录器。
        ProfilerRecorder memoryRecorder = default;
        // mainThreadRecorder：采样主线程耗时的记录器。
        ProfilerRecorder mainThreadRecorder = default;
        // frameCount：统计时已采集的帧数。
        long frameCount = 0;
        // totalGc：采样期间累计的托管分配。
        long totalGc = 0;
        // totalMainThreadNs：主线程累计耗时，单位为纳秒。
        long totalMainThreadNs = 0;
        // previousState：上一次观测到的状态。
        BattleState previousState = BattleState.BattleEnd;
        // hasPreviousState：是否已有可供比较的上一个状态。
        bool hasPreviousState = false;
        // stateHandler：订阅状态切换的回调，结束时使用同一引用退订。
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

            // battleRoot：本次模拟战斗的根节点。
            GameObject battleRoot = new GameObject("BattleScenarioUnits");
            ownedObjects.Add(battleRoot);
            // i：遍历 scenario.units 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < scenario.units.Count; i++)
            {
                // definition：生成单位时读取的配置。
                BattleScenarioUnit definition = scenario.units[i];
                // unitObject：场景中代表该单位的对象。
                GameObject unitObject = new GameObject((definition.ally ? "Ally_" : "Enemy_") + definition.unitId);
                unitObject.transform.SetParent(battleRoot.transform, false);
                // unit：当前处理的战斗单位。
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
            // resultController：检查和展示战斗结果的控制器。
            BattleResultController resultController = battleRoot.AddComponent<BattleResultController>();
            resultController.allyUnits = units.FindAll(unit => unit.friend).ToArray();
            resultController.enemyUnits = units.FindAll(unit => !unit.friend).ToArray();

            BattleStateMachine.StateChanged += stateHandler;
            BattleReplayService.SetNextBattleSeed(scenario.seed);
            // context：当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
            BattleRuntimeContext context = BattleRuntimeContext.Create(units);
            // machine：负责推进这次战斗的状态机。
            BattleStateMachine machine = BattleStateMachine.EnsureExists(context);
            machine.enemyDecisionDelay = 0f;
            machine.actionDisplayDuration = 0f;
            machine.reactionDisplayDuration = 0f;
            machine.enableSkillPresentation = false;

            // startedAt：记录开始时刻，以便计算耗时或判断超时。
            float startedAt = Time.realtimeSinceStartup;
            while (BattleStateMachine.CurrentState != BattleState.BattleEnd)
            {
                if (BattleStateMachine.CurrentState == BattleState.PlayerInput && BattleStateMachine.CurrentActor != null)
                {
                    // request：本次操作携带的请求数据。
                    BattleSkillRequest request = BattleEnemyAI.ChooseAction(BattleStateMachine.CurrentActor);
                    if (request == null)
                    {
                        report.errors.Add("Player automation found no legal action for unit " +
                            BattleStateMachine.CurrentActor.Id + ".");
                        break;
                    }
                    request.source = BattleActionSource.Player;
                    // submitError：提交技能请求失败时的原因。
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

            // poolDrainStartedAt：开始等待池中对象归还的时刻。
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
        // exception：当前捕获的异常。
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
            // machine：负责推进这次战斗的状态机。
            BattleStateMachine machine = Object.FindObjectOfType<BattleStateMachine>();
            if (machine != null) Object.Destroy(machine.gameObject);
            GameDataService.Release();
            BattleRuntimeContext.ResetCurrent();
            report.addressableHandlesAfterRelease = GameDataService.ActiveHandleCount;
            report.eventSubscribersAfterReset = BattleEventBus.TotalSubscriberCount;
            // i：遍历 ownedObjects 时的下标，从当前位置取出本轮要处理的元素。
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
        // allyVictory：本局是否由我方获胜。
        if (BattleResultController.CheckBattleResult(out bool allyVictory)) report.allyVictory = allyVictory;
        // records：按发生顺序保存的记录。
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        report.eventCount = records.Count;
        unchecked
        {
            // hash：供前后两次运行比较的摘要。
            int hash = 17;
            // i：遍历 records 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < records.Count; i++)
            {
                // record：本次读写的一条记录。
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

        // skillsPerTurn：统计每回合的技能使用情况。
        Dictionary<int, int> skillsPerTurn = new Dictionary<int, int>();
        // i：遍历 report.events 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < report.events.Count; i++)
        {
            // record：本次读写的一条记录。
            BattleReplayEventRecord record = report.events[i];
            if (record.eventType != BattleEventType.SkillUsed || record.details == BattleActionSource.System.ToString()) continue;
            // count：当前满足条件或需要处理的数量。
            skillsPerTurn.TryGetValue(record.turnNumber, out int count);
            count++;
            skillsPerTurn[record.turnNumber] = count;
            if (count > 1) report.errors.Add("Turn " + record.turnNumber + " executed more than one primary skill.");
        }

        // i：遍历 scenario.requiredEvents 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < scenario.requiredEvents.Count; i++)
        {
            // required：用例要求出现的事件或条件。
            BattleEventType required = scenario.requiredEvents[i];
            if (!report.events.Exists(record => record.eventType == required))
                report.errors.Add("Required event was not observed: " + required + ".");
        }
    }

    static void ValidateScenario(BattleScenario scenario, BattleValidationReport report)
    {
        if (scenario.units == null || scenario.units.Count != 6)
            report.errors.Add("Scenario must contain exactly six units.");
        // ids：用于查找或去重的编号集合。
        HashSet<int> ids = new HashSet<int>();
        // allies：本次处理的友方单位。
        int allies = 0;
        // enemies：关卡为各敌方槽位配置的角色。
        int enemies = 0;
        if (scenario.units == null) return;
        // i：遍历 scenario.units 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < scenario.units.Count; i++)
        {
            // unit：当前处理的战斗单位。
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
            // value：本次操作携带的数值，含义由所属事件或配置决定。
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
