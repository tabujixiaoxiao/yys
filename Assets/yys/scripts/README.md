# Script Modules

The serialized Unity components keep their original class names and GUIDs. New runtime code uses PascalCase types and explicit module boundaries.

## Battle

- `Core`: `BattleRuntimeContext`, state machine, typed event bus, replay recorder, event log, and pure tested models.
- `Core/Model`: engine-independent turn queue and fire-resource rules in `Yys.Battle.Core`.
- `Turns`: the `whole_speed` scene adapter and compatibility snapshots.
- `Actions`: skill requests, validation, player input, and effect settlement.
- `AI`: context-aware enemy action scoring, target selection, and decision snapshots.
- `Resources`: the fire model adapter and animated fire UI.
- `Status`: Buff/Debuff data and runtime controllers.
- `Units`: battle unit state and registry.
- `Presentation`: battle HUD, portraits, turn order, health bars, logs, results, and scene visuals.
- `Legacy`: retained data types and the old flag-driven turn-flow fallback.

## Effect And Event Flow

- `SkillEffectData` is the ordered authoring layer stored as `SkillData` sub-assets.
- Each configured effect creates a runtime `BattleEffect` with source, target, skill, Buff, passive, and trigger-chain context.
- `BattleEffectResolver` is the only settlement entry for damage, healing, Buffs, turn progress, fire, shields, dispels, revival, assists, and multi-hit attacks.
- `BattleEventBus` publishes synchronous typed facts. `BeforeDamageEvent` may modify or cancel damage; `AfterDamageEvent` is an immutable result snapshot.
- `BattleTriggerDispatcher` subscribes to damage facts and schedules passive/system reactions for the state machine's `ReactionResolve` phase.
- Turn, skill, Buff, and unit-death facts use the same event bus; Buffs and passives subscribe instead of directly invoking each other.
- Production skills require an explicit effect pipeline. `allowLegacyEffects` exists only for isolated compatibility assets.

## Runtime Services

- `BattleEnemyAI` evaluates health, kill opportunity, fire, living-unit counts, Buff state, control, healing, dispel, and focus-fire value.
- `BattleReplayService` records the random seed, initial unit snapshot, successful actions, result, and event hash for deterministic replay/export.
- `GameDataService` keeps gameplay data resident and reference-counts dynamic visual handles. Async loads time out after 15 seconds and release failed handles.
- `ComponentPool<T>` reports created, reused, active, peak, and available counts for floating text, Buff icons, and impact visuals.

## Other Modules

- `Data`: ScriptableObject definitions for shikigami and skills.
- `Save`: player save data, repositories, and battle-team loading.
- `Map`: stage data, selected-stage context, and map entry adapters.
- `Scenes`: non-battle scene controllers.
- `UI`: non-battle and transition UI.

## Compatibility Rules

- Move scripts together with their `.meta` files so scene and asset references keep the same GUID.
- Do not rename serialized MonoBehaviour classes or UnityEvent methods without a migration.
- New battle logic reads `BattleRuntimeContext.Current`; old static fields on `whole_speed`, `skills_active`, and `firrturn_man` are compatibility APIs only.
- UI refreshes from state, queue, and fire-model events. Per-frame updates remain only for animation or world-space positioning.
