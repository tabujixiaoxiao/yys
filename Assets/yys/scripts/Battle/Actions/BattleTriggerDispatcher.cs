// 监听战斗事件，把符合条件的被动和协战排队，逐个执行。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleTriggerEvent
{
    // 事件或对象的类型标识。
    public BattleTriggerType Type { get; }
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager Actor { get; }
    // 当前操作指向的目标。
    public Shikimanager Target { get; }
    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    public SkillData Skill { get; }
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public int Value { get; }
    // 变化前的生命比例，用于判断是否跨过阈值。
    public float HpRatioBefore { get; }
    // 变化后的生命比例。
    public float HpRatioAfter { get; }
    // 本次触发在连锁反应中的层数。
    public int Depth { get; internal set; }

    public BattleTriggerEvent(
        BattleTriggerType type,
        Shikimanager actor,
        Shikimanager target,
        SkillData skill = null,
        int value = 0,
        float hpRatioBefore = 1f,
        float hpRatioAfter = 1f)
    {
        Type = type;
        Actor = actor;
        Target = target;
        Skill = skill;
        Value = value;
        HpRatioBefore = hpRatioBefore;
        HpRatioAfter = hpRatioAfter;
    }
}

public static class BattleTriggerDispatcher
{
    sealed class PendingReaction
    {
        // 持有这项状态或被动的角色，可能与施加者不同。
        public Shikimanager owner;
        // 本次检查或触发的被动配置。
        public PassiveData passive;
        // 触发这次被动的原始事件，供效果选择目标和读取触发条件。
        public BattleTriggerEvent triggerEvent;
    }

    sealed class PendingSystemAction
    {
        // 本次操作携带的请求数据。
        public BattleSkillRequest request;
        // 本次触发在连锁反应中的层数。
        public int depth;
    }

    // 等待逐项处理的被动反应。
    static readonly Queue<PendingReaction> pending = new Queue<PendingReaction>();
    // 被动队列清空后才取出的系统行动。
    static readonly Queue<PendingSystemAction> pendingSystemActions = new Queue<PendingSystemAction>();
    // 限制连锁深度、次数和重复触发的保护器。
    static readonly BattleTriggerChainGuard chainGuard = new BattleTriggerChainGuard(32, 8);
    // 当前是否正在处理一条触发链。
    static bool chainActive;
    // 当前处理到的触发层数。
    static int currentDepth;
    // 伤害事件订阅句柄，重绑前用于退订。
    static System.IDisposable damageSubscription;
    // 回合开始事件的订阅句柄。
    static System.IDisposable turnStartSubscription;
    // 回合结束事件的订阅句柄。
    static System.IDisposable turnEndSubscription;
    // 用技事件的订阅句柄。
    static System.IDisposable skillUsedSubscription;
    // 添加状态事件的订阅句柄。
    static System.IDisposable buffAddedSubscription;
    // 单位死亡事件的订阅句柄。
    static System.IDisposable unitDeathSubscription;

    // 是否还有追加反应需要处理。
    public static bool HasPending => pending.Count > 0 || pendingSystemActions.Count > 0;
    // 当前等待处理的项目数。
    public static int PendingCount => pending.Count + pendingSystemActions.Count;
    // 当前是否正在处理一条触发链。
    public static bool ChainActive => chainActive;

    // 注册回合、技能、状态和伤害等事件监听，事件发生后再执行对应回调。
    // 涉及的调用：BattleEventBus.Subscribe()。
    public static void InitializeEventSubscriptions()
    {
        damageSubscription?.Dispose();
        turnStartSubscription?.Dispose();
        turnEndSubscription?.Dispose();
        skillUsedSubscription?.Dispose();
        buffAddedSubscription?.Dispose();
        unitDeathSubscription?.Dispose();
        damageSubscription = BattleEventBus.Subscribe<AfterDamageEvent>(OnAfterDamage);
        turnStartSubscription = BattleEventBus.Subscribe<TurnStartEvent>(OnTurnStart);
        turnEndSubscription = BattleEventBus.Subscribe<TurnEndEvent>(OnTurnEnd);
        skillUsedSubscription = BattleEventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
        buffAddedSubscription = BattleEventBus.Subscribe<BuffAddedEvent>(OnBuffAdded);
        unitDeathSubscription = BattleEventBus.Subscribe<UnitDeathEvent>(OnUnitDeath);
    }

    static void OnTurnStart(TurnStartEvent battleEvent)
    {
        if (battleEvent?.Actor != null)
            Enqueue(new BattleTriggerEvent(BattleTriggerType.TurnStarted, battleEvent.Actor, battleEvent.Actor));
    }

    static void OnTurnEnd(TurnEndEvent battleEvent)
    {
        if (battleEvent?.Actor != null)
            Enqueue(new BattleTriggerEvent(BattleTriggerType.TurnEnded, battleEvent.Actor, battleEvent.Actor));
    }

    static void OnSkillUsed(SkillUsedEvent battleEvent)
    {
        if (battleEvent?.Actor != null)
            Enqueue(new BattleTriggerEvent(BattleTriggerType.SkillUsed,
                battleEvent.Actor, battleEvent.PrimaryTarget, battleEvent.Skill));
    }

    static void OnBuffAdded(BuffAddedEvent battleEvent)
    {
        if (battleEvent?.Target != null)
            Enqueue(new BattleTriggerEvent(BattleTriggerType.BuffAdded,
                battleEvent.Source, battleEvent.Target, value: battleEvent.Value));
    }

    static void OnUnitDeath(UnitDeathEvent battleEvent)
    {
        if (battleEvent?.Unit != null)
            Enqueue(new BattleTriggerEvent(BattleTriggerType.UnitDefeated,
                battleEvent.Source, battleEvent.Unit, battleEvent.Skill, battleEvent.FinalDamage));
    }

    // 开始一轮新的触发统计，避免上一条链的次数干扰本轮。
    // 涉及的调用：BattleTriggerChainGuard.Reset()。
    public static void BeginChain()
    {
        pending.Clear();
        pendingSystemActions.Clear();
        chainGuard.Reset();
        currentDepth = 0;
        chainActive = true;
    }

    // 结束当前反应链并清理链内计数。
    // 涉及的调用：BattleTriggerChainGuard.Reset()。
    public static void EndChain()
    {
        pending.Clear();
        pendingSystemActions.Clear();
        chainGuard.Reset();
        currentDepth = 0;
        chainActive = false;
    }

    static void OnAfterDamage(AfterDamageEvent damageEvent)
    {
        if (damageEvent == null || damageEvent.Effect == null || damageEvent.FinalDamage <= 0)
        {
            return;
        }

        // effect：当前要解析或记录的单项效果。
        DamageBattleEffect effect = damageEvent.Effect;
        Enqueue(new BattleTriggerEvent(
            BattleTriggerType.DamageTaken,
            effect.Source,
            effect.Target,
            effect.SkillSource,
            damageEvent.FinalDamage));

        if (damageEvent.HpBefore > 0 && effect.Target != null && effect.Target.maxHP > 0 && effect.Target.IsAlive)
        {
            EnqueueHpThresholdEvents(
                effect.Source,
                effect.Target,
                effect.SkillSource,
                (float)damageEvent.HpBefore / effect.Target.maxHP,
                (float)damageEvent.HpAfter / effect.Target.maxHP);
        }

    }

    public static void EnqueueHpThresholdEvents(
        Shikimanager actor,
        Shikimanager target,
        SkillData skill,
        float beforeRatio,
        float afterRatio)
    {
        Enqueue(new BattleTriggerEvent(BattleTriggerType.HpBelow, actor, target, skill, 0, beforeRatio, afterRatio));
    }

    // 检查被动是否匹配当前事件，只有通过链路限制的动作才进入待处理队列。
    // 涉及的调用：BattleTriggerChainGuard.TrySchedule()。
    public static void Enqueue(BattleTriggerEvent triggerEvent)
    {
        if (triggerEvent == null || BattleRuntimeContext.Current == null)
        {
            return;
        }

        if (!chainActive)
        {
            BeginChain();
        }

        triggerEvent.Depth = currentDepth + 1;
        if (triggerEvent.Depth > chainGuard.MaxDepth)
        {
            Debug.LogError("Battle trigger chain exceeded depth limit " + chainGuard.MaxDepth + ".");
            return;
        }

        // owner：持有这项状态或被动的角色，可能与施加者不同。
        foreach (Shikimanager owner in BattleRuntimeContext.Current.Units.Values)
        {
            if (!CanOwnerReact(owner, triggerEvent))
            {
                continue;
            }

            // passives：角色拥有的被动配置列表。
            PassiveData[] passives = owner.curshiki == null ? null : owner.curshiki.passives;
            if (passives == null)
            {
                continue;
            }

            // i：遍历 passives 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < passives.Length; i++)
            {
                // passive：本次检查或触发的被动配置。
                PassiveData passive = passives[i];
                if (!Matches(owner, passive, triggerEvent))
                {
                    continue;
                }

                // passiveKey：用于区分被动触发的键。
                string passiveKey = owner.Id + ":" + GetPassiveKey(passive);
                // scheduleResult：检查深度和重复触发后得到的排队结果。
                TriggerScheduleResult scheduleResult = chainGuard.TrySchedule(passiveKey, triggerEvent.Depth);
                if (scheduleResult != TriggerScheduleResult.Accepted || BattleRandom.Value > Mathf.Clamp01(passive.chance))
                {
                    continue;
                }

                pending.Enqueue(new PendingReaction
                {
                    owner = owner,
                    passive = passive,
                    triggerEvent = triggerEvent
                });
            }
        }
    }

    // 从反应队列处理一个动作；协战技能和被动效果走不同的执行入口。
    // 涉及的调用：BattleTriggerChainGuard.TryConsumeAction()、SkillEffectResolver.Resolve()。
    public static bool ResolveNext(out string error)
    {
        error = null;
        if (pending.Count == 0 && pendingSystemActions.Count == 0)
        {
            return false;
        }

        // 一次反应还可能引出下一次反应，因此限制的是整条链的处理次数。返回 false 也可能表示触发了上限，排查中断时同时查看错误日志。
        if (!chainGuard.TryConsumeAction())
        {
            pending.Clear();
            error = "Battle trigger chain exceeded action limit " + chainGuard.MaxActions + ".";
            Debug.LogError(error);
            return false;
        }

        if (pending.Count == 0)
        {
            // 只有普通被动队列已空才会走到这里。系统行动排队期间场上状态可能变化，所以取出后还要确认行动者存活。
            // 本次处理完会回到状态机，下一次 ResolveNext 会重新判断两个队列，刚产生的被动也能参与处理。
            // pendingAction：本次取出的待处理系统行动。
            PendingSystemAction pendingAction = pendingSystemActions.Dequeue();
            // systemAction：系统追加的技能请求。
            BattleSkillRequest systemAction = pendingAction.request;
            if (systemAction != null && systemAction.actor != null && systemAction.actor.IsAlive)
            {
                currentDepth = pendingAction.depth;
                try { SkillEffectResolver.Resolve(systemAction, out error); }
                finally { currentDepth = 0; }
            }
            return true;
        }

        // reaction：从队列中取出的一项被动反应。
        PendingReaction reaction = pending.Dequeue();
        if (reaction.owner == null || !reaction.owner.IsAlive || reaction.passive == null)
        {
            return true;
        }

        currentDepth = reaction.triggerEvent.Depth;
        // target：当前操作指向的目标。
        Shikimanager target = ResolveTarget(reaction.owner, reaction.passive.targetMode, reaction.triggerEvent);
        BattleLogUI.Log(reaction.owner.GetDisplayName() + " 触发被动：" + reaction.passive.DisplayName);

        if (reaction.passive.reactionSkill != null && target != null)
        {
            // request：本次操作携带的请求数据。
            BattleSkillRequest request = new BattleSkillRequest(
                reaction.owner,
                reaction.passive.reactionSkill,
                -1,
                new[] { target },
                BattleActionSource.System);
            SkillEffectResolver.Resolve(request, out error);
        }
        else
        {
            SkillEffectResolver.ResolvePassiveEffects(reaction.owner, target, reaction.passive, reaction.triggerEvent);
        }

        currentDepth = 0;
        return true;
    }

    // 将协战等系统动作加入待执行队列。
    // 涉及的调用：BattleTriggerChainGuard.TrySchedule()。
    public static bool EnqueueSystemAction(BattleSkillRequest request, string actionKey)
    {
        if (request == null || request.actor == null || !request.actor.IsAlive)
        {
            return false;
        }
        if (!chainActive) BeginChain();
        // depth：本次触发在连锁反应中的层数。
        int depth = currentDepth + 1;
        // key：查询或去重时使用的键。
        string key = string.IsNullOrEmpty(actionKey) ? "system:" + request.actor.Id : actionKey;
        if (chainGuard.TrySchedule(key, depth) != TriggerScheduleResult.Accepted)
        {
            return false;
        }
        pendingSystemActions.Enqueue(new PendingSystemAction { request = request, depth = depth });
        return true;
    }

    // 主要调用：BattleReplayService.cs 中的 BattleRandom.Range()。
    public static Shikimanager SelectRandomAssistant(Shikimanager source)
    {
        if (source == null || BattleRuntimeContext.Current == null) return null;
        // candidates：待比较的候选方案或目标。
        List<Shikimanager> candidates = new List<Shikimanager>();
        // unit：当前处理的战斗单位。
        foreach (Shikimanager unit in BattleRuntimeContext.Current.Units.Values)
        {
            if (unit != null && unit.IsAlive && unit != source && unit.friend == source.friend)
            {
                candidates.Add(unit);
            }
        }
        return candidates.Count == 0 ? null : candidates[BattleRandom.Range(0, candidates.Count)];
    }

    // 主要调用：BattleReplayService.cs 中的 BattleRandom.Range()。
    public static Shikimanager ResolveTarget(
        Shikimanager owner,
        EffectTargetMode targetMode,
        BattleTriggerEvent triggerEvent)
    {
        if (owner == null)
        {
            return null;
        }

        if (targetMode == EffectTargetMode.EventActor)
        {
            return triggerEvent == null ? null : triggerEvent.Actor;
        }
        if (targetMode == EffectTargetMode.EventTarget)
        {
            return triggerEvent == null ? null : triggerEvent.Target;
        }
        if (targetMode == EffectTargetMode.LowestHpAlly)
        {
            // best：遍历至今最合适的候选项。
            Shikimanager best = null;
            // unit：当前处理的战斗单位。
            foreach (Shikimanager unit in BattleRuntimeContext.Current.Units.Values)
            {
                if (unit == null || !unit.IsAlive || unit.friend != owner.friend)
                {
                    continue;
                }
                if (best == null || (float)unit.HP / Mathf.Max(1, unit.maxHP) < (float)best.HP / Mathf.Max(1, best.maxHP))
                {
                    best = unit;
                }
            }
            return best;
        }
        if (targetMode == EffectTargetMode.RandomEnemy)
        {
            // enemies：关卡为各敌方槽位配置的角色。
            List<Shikimanager> enemies = new List<Shikimanager>();
            // unit：当前处理的战斗单位。
            foreach (Shikimanager unit in BattleRuntimeContext.Current.Units.Values)
            {
                if (unit != null && unit.IsAlive && unit.friend != owner.friend)
                {
                    enemies.Add(unit);
                }
            }
            return enemies.Count == 0 ? null : enemies[BattleRandom.Range(0, enemies.Count)];
        }
        return owner;
    }

    static bool CanOwnerReact(Shikimanager owner, BattleTriggerEvent triggerEvent)
    {
        if (owner == null || owner.curshiki == null)
        {
            return false;
        }
        return owner.IsAlive || (triggerEvent.Type == BattleTriggerType.UnitDefeated && owner == triggerEvent.Target);
    }

    static bool Matches(Shikimanager owner, PassiveData passive, BattleTriggerEvent triggerEvent)
    {
        if (passive == null || passive.triggerType != triggerEvent.Type)
        {
            return false;
        }

        if (triggerEvent.Type == BattleTriggerType.DamageTaken ||
            triggerEvent.Type == BattleTriggerType.HpBelow ||
            triggerEvent.Type == BattleTriggerType.UnitDefeated ||
            triggerEvent.Type == BattleTriggerType.BuffAdded)
        {
            if (owner != triggerEvent.Target)
            {
                return false;
            }
        }
        else if (owner != triggerEvent.Actor)
        {
            return false;
        }

        return triggerEvent.Type != BattleTriggerType.HpBelow ||
            (triggerEvent.HpRatioBefore > passive.hpThreshold && triggerEvent.HpRatioAfter <= passive.hpThreshold);
    }

    static string GetPassiveKey(PassiveData passive)
    {
        return string.IsNullOrEmpty(passive.passiveId) ? passive.GetInstanceID().ToString() : passive.passiveId;
    }
}
