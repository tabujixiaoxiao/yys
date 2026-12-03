# 资源生命周期

```mermaid
flowchart TD
    Transition[qiehuan_scenes 过场] --> Init[GameDataProvider.InitializeAsync]
    Init -->|成功| Cache[GameData 常驻缓存]
    Init -->|超时或失败| Error[明确错误提示<br/>停止进入半初始化场景]
    Cache --> Team[选角 / 灵印 / 战斗读取]
    Team --> Visual[BattleVisuals 按需加载]
    Visual --> Ref[引用计数与句柄登记]
    Ref --> Pool[飘字 / Buff 图标 / 命中特效对象池]
    Pool --> Exit[退出战斗]
    Exit --> ReturnPool[活动对象全部归还]
    ReturnPool --> Release[释放 BattleVisuals 句柄]
    Release --> Audit[PerformanceDiagnostics 检查]
    Audit -->|句柄与活动对象为 0| Done[清理完成]
```

## 常驻与动态资源

- 常驻：角色、技能、Buff、被动、灵印和关卡等轻量 ScriptableObject 数据，初始化后由 `GameDataProvider` 缓存。
- 动态：角色头像、立绘、技能图、结算图和战斗视觉资源，通过 Addressables 标签按需加载。
- 高频临时对象：伤害飘字、Buff 图标和命中特效由对象池管理；预热后优先复用，不在战斗循环中反复 `Instantiate/Destroy`。

## 失败与释放

- 数据预加载有超时和异常兜底，失败时停留在过场并输出明确错误。
- 战斗退出、重开和自动化场景结束时统一释放引用、重置 EventBus 与 RuntimeContext。
- `BattleValidationReport` 记录清理后的 EventBus 订阅数、Addressables 句柄数和活动池对象数；当前五个 3v3 场景均为 0。
