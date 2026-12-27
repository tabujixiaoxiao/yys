// 在编辑器显示当前战斗数据，并可导出调试快照。
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Yys.Battle.Core;

public class BattleRuntimeDebugger : EditorWindow
{
    // 是否自动刷新调试面板。
    bool autoRefresh = true;
    // 调试器要显示的事件类别。
    BattleEventType eventFilter;
    // 是否启用事件筛选。
    bool filterEvents;
    // 滚动视图的当前位置。
    Vector2 scroll;

    [MenuItem("YYS/Battle Data/Runtime Debugger")]
    static void Open()
    {
        GetWindow<BattleRuntimeDebugger>("Battle Runtime");
    }

    void OnEnable()
    {
        EditorApplication.update += HandleEditorUpdate;
    }

    void OnDisable()
    {
        EditorApplication.update -= HandleEditorUpdate;
    }

    void HandleEditorUpdate()
    {
        if (autoRefresh && EditorApplication.isPlaying)
        {
            Repaint();
        }
    }

    // 主要调用：BattleReplayService.ExportLastReplay()、BattleReplayService.ReplayLastBattle()。
    void OnGUI()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        autoRefresh = GUILayout.Toggle(autoRefresh, "Auto Refresh", EditorStyles.toolbarButton);
        filterEvents = GUILayout.Toggle(filterEvents, "Filter Events", EditorStyles.toolbarButton);
        eventFilter = (BattleEventType)EditorGUILayout.EnumPopup(eventFilter, EditorStyles.toolbarPopup, GUILayout.Width(130f));
        if (GUILayout.Button("Copy Snapshot JSON", EditorStyles.toolbarButton, GUILayout.Width(130f)))
        {
            EditorGUIUtility.systemCopyBuffer = BuildSnapshotJson();
        }
        if (GUILayout.Button("Export Replay", EditorStyles.toolbarButton, GUILayout.Width(95f)))
        {
            // path：读取或保存对象的位置。
            string path = BattleReplayService.ExportLastReplay();
            if (!string.IsNullOrEmpty(path)) Debug.Log("Replay exported to " + path);
        }
        if (GUILayout.Button("Replay Last", EditorStyles.toolbarButton, GUILayout.Width(85f)))
        {
            BattleReplayService.ReplayLastBattle();
        }
        EditorGUILayout.EndHorizontal();

        if (!EditorApplication.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to inspect the battle runtime.", MessageType.Info);
            return;
        }

        // context：当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
        BattleRuntimeContext context = BattleRuntimeContext.Current;
        if (context == null)
        {
            EditorGUILayout.HelpBox("No active BattleRuntimeContext.", MessageType.Warning);
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("State", BattleStateMachine.CurrentState.ToString());
        EditorGUILayout.LabelField("Actor", BattleStateMachine.CurrentActor == null ? "None" : BattleStateMachine.CurrentActor.GetDisplayName());
        EditorGUILayout.LabelField("Fire", context.Fire.CurrentFire + "/" + context.Fire.MaxFire + "  Turn " + context.Fire.TurnProgress + "/" + context.Fire.TurnProgressMax);
        EditorGUILayout.LabelField("Enemy Fire", context.EnemyFire.CurrentFire + "/" + context.EnemyFire.MaxFire +
            "  Turn " + context.EnemyFire.TurnProgress + "/" + context.EnemyFire.TurnProgressMax);
        EditorGUILayout.LabelField("Replay", BattleReplayService.IsReplaying ? "Replaying seed " + BattleRandom.Seed : "Recording seed " + BattleRandom.Seed);
        EditorGUILayout.LabelField("Pools", FloatingCombatTextController.PoolStatistics + " | " +
            BuffStatusUIManager.PoolStatistics + " | " + BattleFeedbackController.PoolStatistics);
        EditorGUILayout.LabelField("Pending Reactions", BattleTriggerDispatcher.PendingCount.ToString());
        EditorGUILayout.LabelField("Current Effect", BattleEffectResolver.CurrentEffect == null
            ? "None"
            : BattleEffectResolver.CurrentEffect.EffectType.ToString());
        // lastEffect：调试器最近读取的效果。
        BattleEffectResult lastEffect = BattleEffectResolver.LastResult;
        if (lastEffect != null)
        {
            EditorGUILayout.LabelField("Last Effect", lastEffect.Effect.EffectType +
                "  requested " + lastEffect.RequestedValue +
                "  applied " + lastEffect.AppliedValue +
                "  absorbed " + lastEffect.AbsorbedValue);
        }
        if (BattleEffectResolver.LastAfterDamage != null)
        {
            // before：操作前保留的值。
            BeforeDamageEvent before = BattleEffectResolver.LastBeforeDamage;
            // after：操作完成后得到的值。
            AfterDamageEvent after = BattleEffectResolver.LastAfterDamage;
            EditorGUILayout.LabelField("Last Damage Event",
                (before == null ? after.RequestedDamage : before.OriginalValue) + " -> " +
                (before == null ? after.RequestedDamage : before.Value) + " -> " + after.FinalDamage +
                "  shield " + after.ShieldAbsorbed);
        }
        EditorGUILayout.LabelField("Damage Subscribers",
            BattleEventBus.GetSubscriberCount<AfterDamageEvent>().ToString());
        // decision：最近一次 AI 决策记录。
        BattleAIDecisionSnapshot decision = BattleEnemyAI.LastDecision;
        if (decision != null)
            EditorGUILayout.LabelField("Last AI", decision.Behavior + " / " + decision.SkillName +
                " -> " + decision.TargetNames + " / " + decision.Score.ToString("F1") + " / " + decision.Reason);

        // actor：本次行动的发起角色，用来确定技能归属和所属阵营。
        Shikimanager actor = BattleStateMachine.CurrentActor;
        if (actor != null && !actor.friend)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Current AI Candidates", EditorStyles.boldLabel);
            // candidates：待比较的候选方案或目标。
            IReadOnlyList<BattleAICandidateScore> candidates = BattleEnemyAI.EvaluateActions(actor);
            // i：遍历 candidates 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < candidates.Count; i++)
            {
                // candidate：正在检查是否满足条件的候选项。
                BattleAICandidateScore candidate = candidates[i];
                // score：该方案的评分，越高越优先。
                string score = candidate.Selectable ? candidate.Score.ToString("F1") : "blocked";
                EditorGUILayout.LabelField(
                    (candidate.SkillIndex + 1) + ". " + candidate.SkillName + " [" + candidate.Behavior + "]",
                    score + " -> " + candidate.TargetNames + " | " + candidate.Reason);
            }
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Turn Queue", EditorStyles.boldLabel);
        // i：遍历 context.TurnQueue.Entries 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < context.TurnQueue.Entries.Count; i++)
        {
            // entry：当前遍历的条目。
            TurnEntry entry = context.TurnQueue.Entries[i];
            // unit：当前处理的战斗单位。
            Shikimanager unit = context.GetUnit(entry.UnitId);
            EditorGUILayout.LabelField(i + ". " + (unit == null ? entry.UnitId.ToString() : unit.GetDisplayName()), "Progress " + entry.Progress.ToString("0.000"));
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Units", EditorStyles.boldLabel);
        // unit：当前处理的战斗单位。
        foreach (Shikimanager unit in context.Units.Values)
        {
            if (unit == null) continue;
            // buffs：涉及的状态集合。
            BuffController buffs = unit.GetComponent<BuffController>();
            EditorGUILayout.LabelField(unit.GetDisplayName(), "HP " + unit.HP + "/" + unit.maxHP + "  Speed " + unit.EffectiveSpeed + "  Buffs " + (buffs == null ? 0 : buffs.ActiveBuffs.Count));
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Recent Events", EditorStyles.boldLabel);
        // records：按发生顺序保存的记录。
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        // start：这段流程的起始值。
        int start = Mathf.Max(0, records.Count - 30);
        // i：遍历 records 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = start; i < records.Count; i++)
        {
            // record：本次读写的一条记录。
            BattleEventRecord record = records[i];
            if (filterEvents && record.eventType != eventFilter) continue;
            EditorGUILayout.LabelField("#" + record.sequence + " T" + record.turnNumber + " " + record.eventType, record.actorName + " -> " + record.targetName + "  " + record.value + " " + record.details);
        }
        EditorGUILayout.EndScrollView();
    }

    static string BuildSnapshotJson()
    {
        // context：当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
        BattleRuntimeContext context = BattleRuntimeContext.Current;
        // json：序列化后用于读写的数据文本。
        StringBuilder json = new StringBuilder();
        json.Append("{\n  \"state\": \"").Append(BattleStateMachine.CurrentState).Append("\",");
        json.Append("\n  \"actor\": \"").Append(Escape(BattleStateMachine.CurrentActor == null ? string.Empty : BattleStateMachine.CurrentActor.GetDisplayName())).Append("\",");
        json.Append("\n  \"pendingReactions\": ").Append(BattleTriggerDispatcher.PendingCount).Append(',');
        json.Append("\n  \"units\": [");
        if (context != null)
        {
            // first：第一次选择或第一个比较项。
            bool first = true;
            // unit：当前处理的战斗单位。
            foreach (Shikimanager unit in context.Units.Values)
            {
                if (unit == null) continue;
                if (!first) json.Append(',');
                first = false;
                json.Append("\n    {\"id\": ").Append(unit.Id)
                    .Append(", \"name\": \"").Append(Escape(unit.GetDisplayName()))
                    .Append("\", \"hp\": ").Append(unit.HP)
                    .Append(", \"maxHp\": ").Append(unit.maxHP)
                    .Append(", \"speed\": ").Append(unit.EffectiveSpeed).Append('}');
            }
        }
        json.Append("\n  ],\n  \"events\": [");
        // records：按发生顺序保存的记录。
        IReadOnlyList<BattleEventRecord> records = BattleEventLog.Records;
        // start：这段流程的起始值。
        int start = Mathf.Max(0, records.Count - 30);
        // i：遍历 records 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = start; i < records.Count; i++)
        {
            if (i > start) json.Append(',');
            // record：本次读写的一条记录。
            BattleEventRecord record = records[i];
            json.Append("\n    {\"sequence\": ").Append(record.sequence)
                .Append(", \"type\": \"").Append(record.eventType)
                .Append("\", \"actor\": \"").Append(Escape(record.actorName))
                .Append("\", \"target\": \"").Append(Escape(record.targetName))
                .Append("\", \"value\": ").Append(record.value).Append('}');
        }
        json.Append("\n  ]\n}");
        return json.ToString();
    }

    static string Escape(string value)
    {
        return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
