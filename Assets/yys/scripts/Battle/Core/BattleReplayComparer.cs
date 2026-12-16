// 比较两份重放事件，定位首次出现差异的位置。
using System;
using System.Collections.Generic;

[Serializable]
public sealed class BattleReplayEventRecord
{
    public BattleEventType eventType;
    public int turnNumber;
    public int actorId;
    public int targetId;
    public int value;
    public string skillName;
    public string details;

    public static BattleReplayEventRecord From(BattleEventRecord source)
    {
        return new BattleReplayEventRecord
        {
            eventType = source.eventType,
            turnNumber = source.turnNumber,
            actorId = source.actorId,
            targetId = source.targetId,
            value = source.value,
            skillName = source.skillName ?? string.Empty,
            details = source.details ?? string.Empty
        };
    }
}

[Serializable]
public sealed class BattleReplayComparisonResult
{
    public bool matched;
    public int firstMismatchIndex = -1;
    public string message;
}

public static class BattleReplayComparer
{
    public static BattleReplayComparisonResult Compare(BattleReplayRecord expected, BattleReplayRecord actual)
    {
        if (expected == null || actual == null)
            return Mismatch(-1, "Replay record is missing.");
        if (expected.seed != actual.seed)
            return Mismatch(-1, "Seed mismatch: expected " + expected.seed + ", got " + actual.seed + ".");
        if (expected.allyVictory != actual.allyVictory)
            return Mismatch(-1, "Result mismatch: expected allyVictory=" + expected.allyVictory +
                ", got " + actual.allyVictory + ".");

        IReadOnlyList<BattleReplayEventRecord> left = expected.events ?? new List<BattleReplayEventRecord>();
        IReadOnlyList<BattleReplayEventRecord> right = actual.events ?? new List<BattleReplayEventRecord>();
        if (expected.version < 2 || left.Count == 0)
        {
            if (expected.finalEventHash != actual.finalEventHash)
                return Mismatch(-1, "Legacy replay hash mismatch: expected " + expected.finalEventHash +
                    ", got " + actual.finalEventHash + ".");
            return new BattleReplayComparisonResult
            {
                matched = true,
                message = "Legacy replay matched result and event hash. Event-by-event comparison requires replay v2."
            };
        }
        int common = Math.Min(left.Count, right.Count);
        for (int i = 0; i < common; i++)
        {
            BattleReplayEventRecord a = left[i];
            BattleReplayEventRecord b = right[i];
            if (Same(a, b)) continue;
            return Mismatch(i, "Event mismatch at index " + i + ": expected " + Describe(a) +
                ", got " + Describe(b) + ".");
        }
        if (left.Count != right.Count)
            return Mismatch(common, "Event count mismatch: expected " + left.Count + ", got " + right.Count + ".");
        if (expected.finalEventHash != actual.finalEventHash)
            return Mismatch(-1, "Event hash mismatch: expected " + expected.finalEventHash +
                ", got " + actual.finalEventHash + ".");
        return new BattleReplayComparisonResult { matched = true, message = "Replay matched all events and result hash." };
    }

    static bool Same(BattleReplayEventRecord left, BattleReplayEventRecord right)
    {
        if (left == null || right == null) return left == right;
        return left.eventType == right.eventType && left.turnNumber == right.turnNumber &&
            left.actorId == right.actorId && left.targetId == right.targetId && left.value == right.value &&
            string.Equals(left.skillName ?? string.Empty, right.skillName ?? string.Empty, StringComparison.Ordinal) &&
            string.Equals(left.details ?? string.Empty, right.details ?? string.Empty, StringComparison.Ordinal);
    }

    static string Describe(BattleReplayEventRecord record)
    {
        if (record == null) return "<null>";
        return record.eventType + " T" + record.turnNumber + " actor=" + record.actorId +
            " target=" + record.targetId + " value=" + record.value + " skill=" + record.skillName +
            " details=" + record.details;
    }

    static BattleReplayComparisonResult Mismatch(int index, string message)
    {
        return new BattleReplayComparisonResult { matched = false, firstMismatchIndex = index, message = message };
    }
}
