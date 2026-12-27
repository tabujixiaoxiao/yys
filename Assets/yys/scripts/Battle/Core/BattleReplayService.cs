// 管理战斗随机种子、操作记录、重放读取和结果校验。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BattleRandom
{
    // 产生战斗随机结果的随机数生成器。
    static System.Random random = new System.Random(1);
    // 用于重现同一组随机选择的种子。
    public static int Seed { get; private set; } = 1;

    public static void Initialize(int seed)
    {
        Seed = seed == 0 ? 1 : seed;
        random = new System.Random(Seed);
    }

    // 每次读取都会推进随机序列并取一个浮点数，复现战斗时要保持调用顺序一致。
    public static float Value => (float)random.NextDouble();
    public static int Range(int minInclusive, int maxExclusive) =>
        maxExclusive <= minInclusive ? minInclusive : random.Next(minInclusive, maxExclusive);
}

[Serializable]
public sealed class BattleReplayUnitRecord
{
    // 本局用于查找单位的 ID。
    public int unitId;
    // 角色配置 ID，同配置的多个实例可以共用。
    public string shikigamiId;
    // 是否属于我方。
    public bool ally;
    // 生命值上限。
    public int maxHp;
    // 决定行动间隔的速度。
    public int speed;
}

[Serializable]
public sealed class BattleReplayActionRecord
{
    // 当前或记录发生时的回合编号。
    public int turnNumber;
    // 行动者的单位 ID。
    public int actorId;
    // 技能在角色技能数组中的下标，系统效果可能用 -1 表示不占技能槽。
    public int skillIndex;
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public BattleActionSource source;
    // 目标的单位 ID 列表。
    public List<int> targetIds = new List<int>();
}

[Serializable]
public sealed class BattleReplayRecord
{
    // 这份记录的数据格式版本。
    public int version = 2;
    // 用于重现同一组随机选择的种子。
    public int seed;
    // 用于定位关卡配置的编号。
    public string stageId;
    // 战斗开始时的 UTC 时间。
    public string startedUtc;
    // 本局是否由我方获胜。
    public bool allyVictory;
    // 结算后用来快速比较事件序列的哈希值。
    public int finalEventHash;
    // 开局单位记录，包含编号、阵营、速度和最大生命等复现所需信息。
    public List<BattleReplayUnitRecord> units = new List<BattleReplayUnitRecord>();
    // 按执行先后保存的操作记录。
    public List<BattleReplayActionRecord> actions = new List<BattleReplayActionRecord>();
    // 按发生顺序保存的事件。
    public List<BattleReplayEventRecord> events = new List<BattleReplayEventRecord>();
}

public static class BattleReplayService
{
    // 在 PlayerPrefs 中定位记录的键。
    const string PlayerPrefsKey = "yys.lastBattleReplay";
    // 本局记录或正在重放的数据，结束时用于保存或比较。
    static BattleReplayRecord current;
    // 等待下一局开始时读取的回放。
    static BattleReplayRecord pendingReplay;
    // 下一条待读取操作的下标。
    static int replayActionIndex;
    // 为下一局预设的随机种子。
    static int? nextBattleSeed;

    // 是否正在从录像读取行动。
    public static bool IsReplaying { get; private set; }
    // 最近保存的战斗记录。
    public static BattleReplayRecord LastReplay { get; private set; }
    // 上一次回放与原始记录的比对结果。
    public static BattleReplayComparisonResult LastComparison { get; private set; }
    // 最近一次回放文件的位置。
    public static string LastReplayPath => Path.Combine(Application.persistentDataPath, "last_battle_replay.json");

    public static void SetNextBattleSeed(int seed)
    {
        nextBattleSeed = seed == 0 ? 1 : seed;
    }

    // 确定本局使用的随机种子和录制或回放状态。
    public static void BeginBattle(BattleRuntimeContext context)
    {
        replayActionIndex = 0;
        if (pendingReplay != null)
        {
            current = pendingReplay;
            pendingReplay = null;
            IsReplaying = true;
            BattleRandom.Initialize(current.seed);
            Debug.Log("[BattleReplay] Replaying battle with seed " + current.seed + ".");
            return;
        }

        IsReplaying = false;
        current = new BattleReplayRecord
        {
            seed = nextBattleSeed ?? unchecked(Environment.TickCount * 397 ^ DateTime.UtcNow.Millisecond),
            stageId = BattleStageContext.SelectedStage == null ? string.Empty : BattleStageContext.SelectedStage.stageId,
            startedUtc = DateTime.UtcNow.ToString("O")
        };
        nextBattleSeed = null;
        BattleRandom.Initialize(current.seed);
        if (context != null)
        {
            // unit：当前处理的战斗单位。
            foreach (Shikimanager unit in context.Units.Values)
            {
                if (unit == null) continue;
                current.units.Add(new BattleReplayUnitRecord
                {
                    unitId = unit.Id,
                    shikigamiId = unit.curshiki == null ? string.Empty : unit.curshiki.shikigamiId,
                    ally = unit.friend,
                    maxHp = unit.maxHP,
                    speed = unit.stspeed
                });
            }
            current.units.Sort((left, right) => left.unitId.CompareTo(right.unitId));
        }
    }

    public static void RecordAction(BattleSkillRequest request)
    {
        if (IsReplaying || current == null || request == null || request.source == BattleActionSource.System) return;
        // record：本次读写的一条记录。
        BattleReplayActionRecord record = new BattleReplayActionRecord
        {
            turnNumber = BattleEventLog.TurnNumber,
            actorId = request.actor == null ? -1 : request.actor.Id,
            skillIndex = request.skillIndex,
            source = request.source
        };
        // i：遍历 request.targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < request.targets.Count; i++)
            if (request.targets[i] != null) record.targetIds.Add(request.targets[i].Id);
        current.actions.Add(record);
    }

    // 从记录中取出下一次行动，按编号找到当前战斗里的目标对象。
    // 涉及的调用：BattleRuntimeContext.GetUnit()。
    public static bool TryGetNextAction(Shikimanager actor, out BattleSkillRequest request, out string error)
    {
        request = null;
        error = null;
        if (!IsReplaying) return false;
        if (current == null || replayActionIndex >= current.actions.Count)
        {
            error = "Replay has no remaining action for " + (actor == null ? "<null>" : actor.GetDisplayName()) + ".";
            return true;
        }

        // action：当前执行或读取的操作。
        BattleReplayActionRecord action = current.actions[replayActionIndex++];
        if (actor == null || action.actorId != actor.Id)
        {
            error = "Replay actor mismatch. Expected " + action.actorId + ", got " + (actor == null ? -1 : actor.Id) + ".";
            return true;
        }
        // skills：可用技能集合。
        SkillData[] skills = actor.curshiki == null ? null : actor.curshiki.shikskill;
        if (skills == null || action.skillIndex < 0 || action.skillIndex >= skills.Length || skills[action.skillIndex] == null)
        {
            error = "Replay skill index is invalid: " + action.skillIndex + ".";
            return true;
        }
        // targets：这一轮选出的目标列表，后续按列表逐个处理。
        List<Shikimanager> targets = new List<Shikimanager>();
        // i：遍历 action.targetIds 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < action.targetIds.Count; i++)
        {
            // target：当前操作指向的目标。
            Shikimanager target = BattleRuntimeContext.Current?.GetUnit(action.targetIds[i]);
            if (target == null)
            {
                error = "Replay target is missing: " + action.targetIds[i] + ".";
                return true;
            }
            targets.Add(target);
        }
        request = new BattleSkillRequest(actor, skills[action.skillIndex], action.skillIndex, targets, action.source);
        return true;
    }

    // 汇总本局事件；重放时与原记录对照，判断结果是否一致。
    // 涉及的调用：BattleReplayComparer.Compare()。
    public static void CompleteBattle(bool allyVictory)
    {
        if (current == null) return;
        if (!IsReplaying)
        {
            current.allyVictory = allyVictory;
            current.finalEventHash = ComputeEventHash();
            current.events = CaptureEvents();
            LastReplay = current;
            // json：序列化后用于读写的数据文本。
            string json = JsonUtility.ToJson(current, true);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();
            try { File.WriteAllText(LastReplayPath, json); }
            // exception：当前捕获的异常。
            catch (Exception exception) { Debug.LogError("Replay export failed: " + exception.Message); }
        }
        else
        {
            // actual：实际运行得到的结果，供对照验证。
            BattleReplayRecord actual = new BattleReplayRecord
            {
                seed = current.seed,
                stageId = current.stageId,
                allyVictory = allyVictory,
                finalEventHash = ComputeEventHash(),
                events = CaptureEvents()
            };
            // 回放时由状态机按行动者读取请求，技能仍经过实际结算。到这里才把原记录与本次运行结果交给比较器。
            // 排查差异时从最早出现分歧的事件往前找对应行动，后面的血量、死亡顺序和队列变化可能都是该次分歧的后果。
            LastComparison = BattleReplayComparer.Compare(current, actual);
            if (!LastComparison.matched)
                Debug.LogError("[BattleReplay] Determinism mismatch. " + LastComparison.message);
            else
                Debug.Log("[BattleReplay] " + LastComparison.message);
        }
    }

    // 准备上一局记录，通过过场重新进入战斗。
    // 涉及的调用：SceneManager.LoadScene()。
    public static bool ReplayLastBattle()
    {
        // replay：本次读取的回放数据。
        BattleReplayRecord replay = LastReplay ?? LoadLastReplay();
        if (replay == null) return false;
        // selectedStageId：当前选择的关卡编号。
        string selectedStageId = BattleStageContext.SelectedStage == null ? string.Empty : BattleStageContext.SelectedStage.stageId;
        if (!string.IsNullOrEmpty(replay.stageId) && replay.stageId != selectedStageId)
        {
            Debug.LogError("Replay requires stage " + replay.stageId + " to remain selected.");
            return false;
        }
        pendingReplay = replay;
        curvalue.nextSceneName = "basic_scenes";
        SceneManager.LoadScene("qiehuan_scenes");
        return true;
    }

    public static string ExportLastReplay(string destinationPath = null)
    {
        // replay：本次读取的回放数据。
        BattleReplayRecord replay = LastReplay ?? LoadLastReplay();
        if (replay == null) return null;
        // path：读取或保存对象的位置。
        string path = string.IsNullOrWhiteSpace(destinationPath) ? LastReplayPath : destinationPath;
        File.WriteAllText(path, JsonUtility.ToJson(replay, true));
        return path;
    }

    static BattleReplayRecord LoadLastReplay()
    {
        // json：序列化后用于读写的数据文本。
        string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json) && File.Exists(LastReplayPath)) json = File.ReadAllText(LastReplayPath);
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonUtility.FromJson<BattleReplayRecord>(json); }
        // exception：当前捕获的异常。
        catch (Exception exception)
        {
            Debug.LogError("Replay JSON is invalid: " + exception.Message);
            return null;
        }
    }

    static int ComputeEventHash()
    {
        unchecked
        {
            // hash：供前后两次运行比较的摘要。
            int hash = 17;
            // records：按发生顺序保存的记录。
            IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
            // i：遍历 records 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < records.Count; i++)
            {
                // record：本次读写的一条记录。
                BattleEventRecord record = records[i];
                hash = hash * 31 + (int)record.eventType;
                hash = hash * 31 + record.actorId;
                hash = hash * 31 + record.targetId;
                hash = hash * 31 + record.value;
            }
            return hash;
        }
    }

    // 主要调用：BattleReplayComparer.cs 中的 BattleReplayEventRecord.From()。
    static List<BattleReplayEventRecord> CaptureEvents()
    {
        // result：当前方法要返回或进一步检查的结果。
        List<BattleReplayEventRecord> result = new List<BattleReplayEventRecord>();
        // records：按发生顺序保存的记录。
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        // i：遍历 records 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < records.Count; i++) result.Add(BattleReplayEventRecord.From(records[i]));
        return result;
    }
}
