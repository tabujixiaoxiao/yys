// 比较两份重放事件，定位首次出现差异的位置。
using System;
using System.Collections.Generic;

[Serializable]
public sealed class BattleReplayEventRecord
{
    // 用于区分事件类别，决定记录或分发方式。
    public BattleEventType eventType;
    // 当前或记录发生时的回合编号。
    public int turnNumber;
    // 行动者的单位 ID。
    public int actorId;
    // 目标单位的 ID。
    public int targetId;
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public int value;
    // 技能显示名。
    public string skillName;
    // 日志或验证结果的补充说明。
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
    // 回放结果与原记录是否一致。
    public bool matched;
    // 首个不一致事件的下标。
    public int firstMismatchIndex = -1;
    // 用于反馈结果或失败原因的文字。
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

        // left：参与比较的左侧对象。
        IReadOnlyList<BattleReplayEventRecord> left = expected.events ?? new List<BattleReplayEventRecord>();
        // right：参与比较的右侧对象。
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
        // common：两组记录都具备、可逐项比较的长度。
        int common = Math.Min(left.Count, right.Count);
        // i：本轮遍历的下标。
        for (int i = 0; i < common; i++)
        {
            // a：原记录在当前位置的事件。
            BattleReplayEventRecord a = left[i];
            // b：本次重放在相同位置产生的事件。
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
