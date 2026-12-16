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
    public int sequence;
    public int turnNumber;
    public float timestamp;
    public BattleEventType eventType;
    public int actorId;
    public int targetId;
    public string actorName;
    public string targetName;
    public string skillName;
    public int value;
    public string details;
}

public static class BattleEventLog
{
    const int MaxRecords = 5000;
    static readonly List<BattleEventRecord> records = new List<BattleEventRecord>();
    static int sequence;
    static int turnNumber;

    public static IReadOnlyList<BattleEventRecord> Records
    {
        get { return records; }
    }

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
