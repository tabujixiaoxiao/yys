# 和风妖怪回合制战斗 Demo

个人 Unity 客户端项目，使用 Unity 2022.3 LTS 与 C# 开发。包含地图选关、出战编队、六槽灵印、回合制战斗、智能敌方 AI、战斗复现和胜负结算等完整流程。项目重点不是堆叠玩法数量，而是验证可扩展战斗架构、数据驱动配置、自动化测试与资源生命周期治理。

源码仓库：[tabujixiaoxiao/yys](https://github.com/tabujixiaoxiao/yys)

> Demo 视频已经录制，上传 B 站后可将视频链接放在这里；建议同时在简历中使用二维码直达视频。

## 一分钟技术亮点

- **显式状态机**：统一管理回合开始、Buff 结算、玩家输入、AI 决策、技能执行、被动反应和胜负检查。
- **Effect + Event 架构**：伤害、治疗、Buff、行动条、鬼火、护盾、驱散、复活、多段与协战统一通过 `BattleEffectResolver` 结算；`BattleEventBus` 解耦被动和 Buff。
- **可解释敌方 AI**：根据击杀机会、血量、控制状态、Buff、鬼火和目标优先级评分；Runtime Debugger 可查看所有候选行为、分数和决策理由。
- **确定性战斗复现**：记录随机种子、操作和完整事件序列；重放不一致时定位到第一个差异事件。
- **自动化 3v3 验证**：固定种子运行完整战斗，检查状态序列、重复行动、卡死、事件哈希和资源清理结果，并输出 JSON 报告。
- **资源与性能治理**：Addressables 按生命周期加载和释放；伤害飘字、Buff 图标及命中特效池化，并公开创建、复用、释放统计。

## 架构

```mermaid
flowchart LR
    Input[玩家输入 / Enemy AI] --> Request[BattleSkillRequest]
    Request --> Skill[SkillEffectResolver]
    Skill --> Effect[BattleEffectResolver]
    Effect --> Bus[BattleEventBus]
    Bus --> Trigger[BattleTriggerDispatcher]
    Trigger --> State[BattleStateMachine]
    State --> Input
```

详细说明：[战斗架构](Assets/yys/Docs/BattleArchitecture.md) · [资源生命周期](Assets/yys/Docs/ResourceLifecycle.md) · [战斗复现](Assets/yys/Docs/BattleReplayGuide.md)

## 自动化结果

| 验证项 | 结果 |
| --- | --- |
| 3v3 集成场景 | **5/5 PASS** |
| AI 确定性决策 | **8/8 PASS** |
| 同种子重复战斗 | **10/10 事件序列与结果哈希一致** |
| 最长验证场景 | 83 回合、1049 条事件，无卡死或重复行动 |
| 战后清理 | EventBus 订阅、Addressables 句柄、活动池对象均为 0 |
| 项目编译 | 0 error、0 warning |

机器可读报告：[3v3 集成报告](Assets/yys/Docs/BattleIntegrationValidation.json) · [AI 报告](Assets/yys/Docs/BattleAIValidation.json) · [性能报告](Assets/yys/Docs/BattlePerformanceReport.md)

## 数据与工具

- `SkillData`、`SkillEffectData`、`BuffData`、`PassiveData`、角色和关卡均使用 ScriptableObject 配置。
- `YYS/Battle Data/Runtime Debugger`：查看状态机、行动队列、鬼火、Buff、AI 候选评分、事件、对象池和重放状态。
- `YYS/Validation/Run 8 AI Decision Tests`：执行击杀、治疗、控制、驱散、集火、鬼火不足、残血保护和无合法目标测试。
- `YYS/Validation/Run Full 3v3 PlayMode Suite`：执行五个完整 3v3 场景和十次确定性重放验证。
- `YYS/Validation/Check Build Scenes`：扫描 Build Settings 场景和 Missing Script。

## 运行

1. 使用 Unity `2022.3.62f3c1` 打开项目。
2. 从 `Assets/yys/scenes/log_scenes.unity` 启动完整流程。
3. 在 Play Mode 中打开 `YYS/Battle Data/Runtime Debugger` 观察 AI 和战斗事件。

本项目为个人学习与求职展示项目，美术资源仅用于非商业 Demo 展示。
