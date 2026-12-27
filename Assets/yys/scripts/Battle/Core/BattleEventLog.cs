// 按回合记录战斗事件，为调试与重放对照提供依据。
using System;
using System.Collections.Generic;
using UnityEngine;

public enum BattleEventType
{
    BattleStarted,
    TurnStarted,
    StateChanged,
    AIDecision,
    SkillUsed,
    Damage,
    Heal,
    BuffApplied,
    BuffExpired,
    FireSpent,
    FireRecovered,
    UnitDefeated,
    TurnEnded,
    BattleEnded
}

[Serializable]
public class BattleEventRecord
{
    // 日志中的事件顺序号，用于区分同回合的多次操作。
    public int sequence;
    // 当前或记录发生时的回合编号。
    public int turnNumber;
    // 记录这条事件的时间。
    public float timestamp;
    // 用于区分事件类别，决定记录或分发方式。
    public BattleEventType eventType;
    // 行动者的单位 ID。
    public int actorId;
    // 目标单位的 ID。
    public int targetId;
    // 行动者显示名。
    public string actorName;
    // 目标显示名。
    public string targetName;
    // 技能显示名。
    public string skillName;
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public int value;
    // 日志或验证结果的补充说明。
    public string details;
}

public static class BattleEventLog
{
    // 最多保留的日志条数。
    const int MaxRecords = 5000;
    // 按发生顺序保存的记录。
    static readonly List<BattleEventRecord> records = new List<BattleEventRecord>();
    // 日志中的事件顺序号，用于区分同回合的多次操作。
    static int sequence;
    // 当前或记录发生时的回合编号。
    static int turnNumber;

    // 按发生顺序保存的记录。
    public static IReadOnlyList<BattleEventRecord> Records
    {
        get { return records; }
    }

    // 当前或记录发生时的回合编号。
    public static int TurnNumber
    {
        get { return turnNumber; }
    }

    public static void Reset()
    {
        records.Clear();
        sequence = 0;
        turnNumber = 0;
    }

    public static void BeginTurn(Shikimanager actor)
    {
        turnNumber++;
        Record(BattleEventType.TurnStarted, actor, null, null, 0, "Turn " + turnNumber);
    }

    public static void Record(
        BattleEventType eventType,
        Shikimanager actor = null,
        Shikimanager target = null,
        SkillData skill = null,
        int value = 0,
        string details = null)
    {
        // record：本次读写的一条记录。
        BattleEventRecord record = new BattleEventRecord
        {
            sequence = ++sequence,
            turnNumber = turnNumber,
            timestamp = Time.time,
            eventType = eventType,
            actorId = actor == null ? -1 : actor.Id,
            targetId = target == null ? -1 : target.Id,
            actorName = actor == null ? string.Empty : actor.GetDisplayName(),
            targetName = target == null ? string.Empty : target.GetDisplayName(),
            skillName = skill == null ? string.Empty : skill.DisplayName,
            value = value,
            details = details ?? string.Empty
        };

        records.Add(record);
        if (records.Count > MaxRecords)
        {
            records.RemoveAt(0);
        }

        Debug.Log("[BattleEvent] " + JsonUtility.ToJson(record));
    }
}
