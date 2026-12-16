// 监听战斗事件，把符合条件的被动和协战排队，逐个执行。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public sealed class BattleTriggerEvent
{
    public BattleTriggerType Type { get; }
    public Shikimanager Actor { get; }
    public Shikimanager Target { get; }
    public SkillData Skill { get; }
    public int Value { get; }
    public float HpRatioBefore { get; }
    public float HpRatioAfter { get; }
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
        public Shikimanager owner;
        public PassiveData passive;
        public BattleTriggerEvent triggerEvent;
    }

    sealed class PendingSystemAction
    {
        public BattleSkillRequest request;
        public int depth;
    }

    static readonly Queue<PendingReaction> pending = new Queue<PendingReaction>();
    static readonly Queue<PendingSystemAction> pendingSystemActions = new Queue<PendingSystemAction>();
    static readonly BattleTriggerChainGuard chainGuard = new BattleTriggerChainGuard(32, 8);
    static bool chainActive;
    static int currentDepth;
    static System.IDisposable damageSubscription;
    static System.IDisposable turnStartSubscription;
    static System.IDisposable turnEndSubscription;
    static System.IDisposable skillUsedSubscription;
    static System.IDisposable buffAddedSubscription;
    static System.IDisposable unitDeathSubscription;

    public static bool HasPending => pending.Count > 0 || pendingSystemActions.Count > 0;
    public static int PendingCount => pending.Count + pendingSystemActions.Count;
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

        foreach (Shikimanager owner in BattleRuntimeContext.Current.Units.Values)
        {
            if (!CanOwnerReact(owner, triggerEvent))
            {
                continue;
            }

            PassiveData[] passives = owner.curshiki == null ? null : owner.curshiki.passives;
            if (passives == null)
            {
                continue;
            }

            for (int i = 0; i < passives.Length; i++)
            {
                PassiveData passive = passives[i];
                if (!Matches(owner, passive, triggerEvent))
                {
                    continue;
                }

                string passiveKey = owner.Id + ":" + GetPassiveKey(passive);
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

        if (!chainGuard.TryConsumeAction())
        {
            pending.Clear();
            error = "Battle trigger chain exceeded action limit " + chainGuard.MaxActions + ".";
            Debug.LogError(error);
            return false;
        }

        if (pending.Count == 0)
        {
            PendingSystemAction pendingAction = pendingSystemActions.Dequeue();
            BattleSkillRequest systemAction = pendingAction.request;
            if (systemAction != null && systemAction.actor != null && systemAction.actor.IsAlive)
            {
                currentDepth = pendingAction.depth;
                try { SkillEffectResolver.Resolve(systemAction, out error); }
                finally { currentDepth = 0; }
            }
            return true;
        }

        PendingReaction reaction = pending.Dequeue();
        if (reaction.owner == null || !reaction.owner.IsAlive || reaction.passive == null)
        {
            return true;
        }

        currentDepth = reaction.triggerEvent.Depth;
        Shikimanager target = ResolveTarget(reaction.owner, reaction.passive.targetMode, reaction.triggerEvent);
        BattleLogUI.Log(reaction.owner.GetDisplayName() + " 触发被动：" + reaction.passive.DisplayName);

        if (reaction.passive.reactionSkill != null && target != null)
        {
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
        int depth = currentDepth + 1;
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
        List<Shikimanager> candidates = new List<Shikimanager>();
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
            Shikimanager best = null;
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
            List<Shikimanager> enemies = new List<Shikimanager>();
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
