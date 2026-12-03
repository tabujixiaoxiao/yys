# 战斗架构

## 主流程

```mermaid
flowchart TD
    Player[玩家输入] --> Request[BattleSkillRequest]
    AI[BattleEnemyAI<br/>候选评分与原因] --> Request
    Replay[BattleReplayService<br/>固定种子与操作记录] --> Request
    Request --> Rules[BattleSkillRules<br/>费用与目标验证]
    Rules --> SkillResolver[SkillEffectResolver<br/>按配置顺序创建 Effect]
    SkillResolver --> EffectResolver[BattleEffectResolver]
    EffectResolver --> Damage[Damage / Heal / Shield]
    EffectResolver --> Status[Buff / Dispel / Revive]
    EffectResolver --> Resource[Turn Progress / Fire]
    Damage --> EventBus[BattleEventBus]
    Status --> EventBus
    Resource --> EventBus
    EventBus --> UI[表现层与 Runtime Debugger]
    EventBus --> Trigger[BattleTriggerDispatcher]
    Trigger --> Passive[被动 / 反击 / 协战]
    Passive --> EffectResolver
    Trigger --> StateMachine[BattleStateMachine]
    StateMachine --> Result{胜负检查}
    Result -->|继续| Request
    Result -->|结束| Report[Replay / Validation Report]
```

## 职责边界

- `BattleStateMachine` 只管理阶段和推进条件，不直接计算伤害。
- `SkillEffectResolver` 负责技能请求、费用、目标和有序配置，不直接改生命。
- `BattleEffectResolver` 是数值变化的唯一入口，输出统一结果并发布事实事件。
- `BattleEventBus` 同步发布已经发生或即将发生的事实；`BeforeDamage` 可修改本次伤害，其余结果事件只读。
- `BattleTriggerDispatcher` 把事件转换为异步反应队列，限制每条链最多 32 个动作、嵌套深度最多 8 层。
- 表现层只订阅事件；`name10` 的演出时长由状态机等待，不会在演出结束前进入下一回合。

## 可验证性

`BattleScenarioRunner` 使用正式状态机与 Effect 管线运行固定 3v3 场景，记录状态序列、行动次数、完整事件、结果哈希、ProfilerRecorder 数据和清理后的资源计数。报告不依赖 Console 文本或人工观察。
