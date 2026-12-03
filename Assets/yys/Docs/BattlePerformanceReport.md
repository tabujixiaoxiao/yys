# 真实 3v3 性能与生命周期报告

采样时间：2026-08-27。数据由 `BattleScenarioRunner` 在 Play Mode 中运行正式状态机、AI、Effect 和事件链路时，通过 `ProfilerRecorder` 自动采集。原始数据位于 `BattleIntegrationValidation.json`，不使用预设提升比例。

## 场景结果

| 场景 | 回合 | 事件 | 平均 GC/帧 | 峰值 GC/帧 | 平均主线程 | 战后句柄 | 活动池对象 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| baseline-3v3 | 4 | 60 | 26,178 B | 344,446 B | 1.734 ms | 0 | 0 |
| passive-multihit-assist | 11 | 157 | 11,387 B | 58,080 B | 0.817 ms | 0 | 0 |
| shield-dispel-revive | 83 | 1,049 | 10,607 B | 49,106 B | 0.710 ms | 0 | 0 |
| speed-and-control | 6 | 92 | 12,927 B | 53,666 B | 0.753 ms | 0 | 0 |
| resource-pressure | 14 | 204 | 12,458 B | 45,018 B | 0.680 ms | 0 | 0 |

五个场景平均：`14,711 B GC/帧`、峰值 `344,446 B`、主线程 `0.939 ms`。这些数字包含测试场景初始化和报告采样开销，不能等同于发行包最终帧预算。

## 对象池证据

`baseline-3v3` 的命中特效池统计：`created=12, gets=7, reused=7, released=7, active=0, peak=7, available=12`。池在创建时预热 12 个对象，本场所有 7 次请求均复用，结束后全部归还。

已有 1000 次独立池基准用于验证池实现本身：普通创建/销毁路径 `34.743 ms`，池路径 `8.570 ms`；预热后复用 1000 次，只创建 32 个池对象。该微基准与上方真实战斗采样分开报告。

## 生命周期结论

- 五个完整 3v3 场景结束后，EventBus 订阅均为 0。
- Addressables 活动句柄均为 0。
- 飘字、Buff 图标和命中特效活动池对象均为 0。
- 最长场景执行 83 回合、1049 条事件，没有持续增长、卡死或重复行动。

## Profiler 截图流程

仓库保存机器可读数据，不伪造交互式 Profiler 截图。录制作品集时，在 Development Build 中附加 Unity Profiler，分别截取首场战斗和连续十次进出后的 CPU/Memory 模块；截图应与本报告 JSON 一起展示，并注明设备配置和采样窗口。
