// 管理战斗随机种子、操作记录、重放读取和结果校验。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BattleRandom
{
    static System.Random random = new System.Random(1);
    public static int Seed { get; private set; } = 1;

    public static void Initialize(int seed)
    {
        Seed = seed == 0 ? 1 : seed;
        random = new System.Random(Seed);
    }

    public static float Value => (float)random.NextDouble();
    public static int Range(int minInclusive, int maxExclusive) =>
        maxExclusive <= minInclusive ? minInclusive : random.Next(minInclusive, maxExclusive);
}

[Serializable]
public sealed class BattleReplayUnitRecord
{
    public int unitId;
    public string shikigamiId;
    public bool ally;
    public int maxHp;
    public int speed;
}

[Serializable]
public sealed class BattleReplayActionRecord
{
    public int turnNumber;
    public int actorId;
    public int skillIndex;
    public BattleActionSource source;
    public List<int> targetIds = new List<int>();
}

[Serializable]
public sealed class BattleReplayRecord
{
    public int version = 2;
    public int seed;
    public string stageId;
    public string startedUtc;
    public bool allyVictory;
    public int finalEventHash;
    public List<BattleReplayUnitRecord> units = new List<BattleReplayUnitRecord>();
    public List<BattleReplayActionRecord> actions = new List<BattleReplayActionRecord>();
    public List<BattleReplayEventRecord> events = new List<BattleReplayEventRecord>();
}

public static class BattleReplayService
{
    const string PlayerPrefsKey = "yys.lastBattleReplay";
    static BattleReplayRecord current;
    static BattleReplayRecord pendingReplay;
    static int replayActionIndex;
    static int? nextBattleSeed;

    public static bool IsReplaying { get; private set; }
    public static BattleReplayRecord LastReplay { get; private set; }
    public static BattleReplayComparisonResult LastComparison { get; private set; }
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
        BattleReplayActionRecord record = new BattleReplayActionRecord
        {
            turnNumber = BattleEventLog.TurnNumber,
            actorId = request.actor == null ? -1 : request.actor.Id,
            skillIndex = request.skillIndex,
            source = request.source
        };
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

        BattleReplayActionRecord action = current.actions[replayActionIndex++];
        if (actor == null || action.actorId != actor.Id)
        {
            error = "Replay actor mismatch. Expected " + action.actorId + ", got " + (actor == null ? -1 : actor.Id) + ".";
            return true;
        }
        SkillData[] skills = actor.curshiki == null ? null : actor.curshiki.shikskill;
        if (skills == null || action.skillIndex < 0 || action.skillIndex >= skills.Length || skills[action.skillIndex] == null)
        {
            error = "Replay skill index is invalid: " + action.skillIndex + ".";
            return true;
        }
        List<Shikimanager> targets = new List<Shikimanager>();
        for (int i = 0; i < action.targetIds.Count; i++)
        {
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
            string json = JsonUtility.ToJson(current, true);
            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();
            try { File.WriteAllText(LastReplayPath, json); }
            catch (Exception exception) { Debug.LogError("Replay export failed: " + exception.Message); }
        }
        else
        {
            BattleReplayRecord actual = new BattleReplayRecord
            {
                seed = current.seed,
                stageId = current.stageId,
                allyVictory = allyVictory,
                finalEventHash = ComputeEventHash(),
                events = CaptureEvents()
            };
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
        BattleReplayRecord replay = LastReplay ?? LoadLastReplay();
        if (replay == null) return false;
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
        BattleReplayRecord replay = LastReplay ?? LoadLastReplay();
        if (replay == null) return null;
        string path = string.IsNullOrWhiteSpace(destinationPath) ? LastReplayPath : destinationPath;
        File.WriteAllText(path, JsonUtility.ToJson(replay, true));
        return path;
    }

    static BattleReplayRecord LoadLastReplay()
    {
        string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json) && File.Exists(LastReplayPath)) json = File.ReadAllText(LastReplayPath);
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonUtility.FromJson<BattleReplayRecord>(json); }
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
            int hash = 17;
            IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
            for (int i = 0; i < records.Count; i++)
            {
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
        List<BattleReplayEventRecord> result = new List<BattleReplayEventRecord>();
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        for (int i = 0; i < records.Count; i++) result.Add(BattleReplayEventRecord.From(records[i]));
        return result;
    }
}
