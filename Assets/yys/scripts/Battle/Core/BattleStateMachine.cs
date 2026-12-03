using System;
using UnityEngine;
using Yys.Battle.Core;

public enum BattleState
{
    BattleStart,
    TurnStart,
    BuffResolve,
    PlayerInput,
    EnemyDecision,
    TargetSelect,
    SkillExecute,
    ReactionResolve,
    TurnEnd,
    CheckResult,
    BattleEnd
}

public class BattleStateMachine : MonoBehaviour
{
    static BattleStateMachine instance;
    public static event Action<BattleState> StateChanged;
    public static event Action<Shikimanager> CurrentActorChanged;

    public BattleState currentState = BattleState.BattleStart;
    public float enemyDecisionDelay = 1f;
    public float actionDisplayDuration = 0.75f;
    public float reactionDisplayDuration = 0.25f;
    public bool enableSkillPresentation = true;

    BattleRuntimeContext context;
    Shikimanager currentActor;
    BattleSkillRequest pendingRequest;
    BattleState reactionContinuation;
    float stateEnteredAt;
    bool initialized;
    bool skillResolved;
    float currentActionDisplayDuration;
    bool turnEndTriggerQueued;
    TurnStartEvent currentTurnStartEvent;

    public static bool IsRunning => instance != null && instance.initialized && instance.currentState != BattleState.BattleEnd;
    public static bool CanAcceptPlayerInput => instance != null && instance.currentActor != null &&
        instance.currentActor.friend && (instance.currentState == BattleState.PlayerInput || instance.currentState == BattleState.TargetSelect);
    public static Shikimanager CurrentActor => instance == null ? null : instance.currentActor;
    public static BattleState CurrentState => instance == null ? BattleState.BattleEnd : instance.currentState;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            BattleTriggerDispatcher.EndChain();
            instance = null;
        }
    }

    public static BattleStateMachine EnsureExists(BattleRuntimeContext runtimeContext)
    {
        if (instance == null)
        {
            instance = new GameObject("BattleStateMachine").AddComponent<BattleStateMachine>();
        }
        instance.Initialize(runtimeContext);
        return instance;
    }

    public static void ResetBattleState()
    {
        if (instance != null)
        {
            instance.pendingRequest = null;
            instance.SetCurrentActor(null);
            instance.currentState = BattleState.BattleEnd;
            instance.initialized = false;
            instance.turnEndTriggerQueued = false;
            instance.currentActionDisplayDuration = 0f;
            instance.enableSkillPresentation = true;
        }
        BattleTriggerDispatcher.EndChain();
        BattleEventLog.Reset();
    }

    public static void BeginTargetSelection()
    {
        if (instance != null && instance.currentState == BattleState.PlayerInput)
        {
            instance.TransitionTo(BattleState.TargetSelect);
        }
    }

    public static bool SubmitPlayerAction(BattleSkillRequest request, out string error)
    {
        if (!CanAcceptPlayerInput)
        {
            error = "当前阶段不能提交玩家操作";
            return false;
        }
        if (request == null || request.actor != instance.currentActor)
        {
            error = "行动单位与当前回合不一致";
            return false;
        }
        if (!BattleSkillRules.Validate(request, out error))
        {
            return false;
        }
        instance.pendingRequest = request;
        instance.skillResolved = false;
        instance.TransitionTo(BattleState.SkillExecute);
        return true;
    }

    void Initialize(BattleRuntimeContext runtimeContext)
    {
        context = runtimeContext;
        if (initialized)
        {
            return;
        }
        initialized = true;
        skills_active.battleEnded = false;
        BattleTriggerDispatcher.EndChain();
        BattleEventLog.Reset();
        BattleReplayService.BeginBattle(context);
        BattleEventLog.Record(BattleEventType.BattleStarted,
            details: "Battle initialized, seed=" + BattleRandom.Seed);
        TransitionTo(BattleState.BattleStart);
    }

    void Update()
    {
        if (!initialized || context == null || currentState == BattleState.BattleEnd)
        {
            return;
        }

        switch (currentState)
        {
            case BattleState.BattleStart: TransitionTo(BattleState.CheckResult); break;
            case BattleState.TurnStart: StartTurn(); break;
            case BattleState.BuffResolve: ResolveTurnStartBuffs(); break;
            case BattleState.PlayerInput: SubmitReplayPlayerAction(); break;
            case BattleState.EnemyDecision: DecideEnemyAction(); break;
            case BattleState.SkillExecute: ExecutePendingSkill(); break;
            case BattleState.ReactionResolve: ResolveReaction(); break;
            case BattleState.TurnEnd: EndTurn(); break;
            case BattleState.CheckResult: CheckBattleResult(); break;
        }
    }

    void StartTurn()
    {
        turnEndTriggerQueued = false;
        SetCurrentActor(context.GetCurrentActor());
        if (currentActor == null || !currentActor.IsAlive)
        {
            context.RefreshTurnQueue(true);
            SetCurrentActor(context.GetCurrentActor());
        }
        if (currentActor == null)
        {
            TransitionTo(BattleState.CheckResult);
            return;
        }

        BattleEventLog.BeginTurn(currentActor);
        BattleLogUI.Log("回合 " + BattleEventLog.TurnNumber + "：" + currentActor.GetDisplayName() + " 行动");
        BattleTriggerDispatcher.BeginChain();
        currentTurnStartEvent = new TurnStartEvent(currentActor, BattleEventLog.TurnNumber);
        BattleEventBus.Publish(currentTurnStartEvent);
        BeginReactionResolution(BattleState.BuffResolve);
    }

    void ResolveTurnStartBuffs()
    {
        if (currentActor == null || !currentActor.IsAlive)
        {
            BeginReactionResolution(BattleState.CheckResult);
            return;
        }

        bool canAct = currentTurnStartEvent == null || currentTurnStartEvent.CanAct;
        currentTurnStartEvent = null;
        if (!currentActor.IsAlive)
        {
            BeginReactionResolution(BattleState.CheckResult);
            return;
        }
        if (!canAct)
        {
            skills_active.statusText = currentActor.GetDisplayName() + " 被控制，跳过行动";
            BattleLogUI.Log(skills_active.statusText);
            BeginReactionResolution(BattleState.TurnEnd);
            return;
        }

        BattleState next = currentActor.friend ? BattleState.PlayerInput : BattleState.EnemyDecision;
        skills_active.statusText = currentActor.friend
            ? "当前行动：" + currentActor.GetDisplayName() + "，请选择技能"
            : "敌方 " + currentActor.GetDisplayName() + " 正在行动";
        BeginReactionResolution(next);
    }

    void DecideEnemyAction()
    {
        if (Time.time - stateEnteredAt < enemyDecisionDelay)
        {
            return;
        }
        if (BattleReplayService.IsReplaying)
        {
            BattleReplayService.TryGetNextAction(currentActor, out pendingRequest, out string replayError);
            if (!string.IsNullOrEmpty(replayError)) BattleLogUI.Log(replayError);
        }
        else
        {
            pendingRequest = BattleEnemyAI.ChooseAction(currentActor);
        }
        if (pendingRequest == null)
        {
            BattleLogUI.Log(currentActor.GetDisplayName() + " 没有可用技能或目标");
            TransitionTo(BattleState.TurnEnd);
            return;
        }
        skillResolved = false;
        TransitionTo(BattleState.SkillExecute);
    }

    void SubmitReplayPlayerAction()
    {
        if (!BattleReplayService.IsReplaying || currentActor == null) return;
        if (!BattleReplayService.TryGetNextAction(currentActor, out BattleSkillRequest request, out string error)) return;
        if (!string.IsNullOrEmpty(error))
        {
            BattleLogUI.Log(error);
            TransitionTo(BattleState.BattleEnd);
            return;
        }
        if (!SubmitPlayerAction(request, out error))
        {
            BattleLogUI.Log("Replay action rejected: " + error);
            TransitionTo(BattleState.BattleEnd);
        }
    }

    void ExecutePendingSkill()
    {
        if (pendingRequest == null)
        {
            TransitionTo(BattleState.TurnEnd);
            return;
        }
        if (!skillResolved)
        {
            skillResolved = true;
            currentActionDisplayDuration = enableSkillPresentation
                ? BattleSkillPresentation.GetDuration(pendingRequest, actionDisplayDuration)
                : 0f;
            BattleTriggerDispatcher.BeginChain();
            if (!SkillEffectResolver.Resolve(pendingRequest, out string error))
            {
                skills_active.statusText = "技能执行失败：" + error;
                BattleLogUI.Log(skills_active.statusText);
            }
        }
        if (Time.time - stateEnteredAt < currentActionDisplayDuration)
        {
            return;
        }
        pendingRequest = null;
        currentActionDisplayDuration = 0f;
        BeginReactionResolution(BattleState.TurnEnd);
    }

    void ResolveReaction()
    {
        if (Time.time - stateEnteredAt < reactionDisplayDuration)
        {
            return;
        }
        if (BattleTriggerDispatcher.ResolveNext(out string error))
        {
            if (!string.IsNullOrEmpty(error))
            {
                BattleLogUI.Log(error);
            }
            stateEnteredAt = Time.time;
            return;
        }
        BattleTriggerDispatcher.EndChain();
        TransitionTo(reactionContinuation);
    }

    void BeginReactionResolution(BattleState continuation)
    {
        if (BattleTriggerDispatcher.HasPending)
        {
            reactionContinuation = continuation;
            TransitionTo(BattleState.ReactionResolve);
        }
        else
        {
            BattleTriggerDispatcher.EndChain();
            TransitionTo(continuation);
        }
    }

    void EndTurn()
    {
        if (!turnEndTriggerQueued && currentActor != null)
        {
            turnEndTriggerQueued = true;
            BattleTriggerDispatcher.BeginChain();
            BattleEventBus.Publish(new TurnEndEvent(currentActor, BattleEventLog.TurnNumber));
            BeginReactionResolution(BattleState.TurnEnd);
            return;
        }

        turnEndTriggerQueued = false;
        if (currentActor != null)
        {
            context.NotifyActionCompleted(currentActor);
            BattleEventLog.Record(BattleEventType.TurnEnded, currentActor);
            context.CompleteTurn(currentActor.Id);
        }
        else
        {
            context.CompleteTurn(-1);
        }
        SetCurrentActor(null);
        TransitionTo(BattleState.CheckResult);
    }

    void CheckBattleResult()
    {
        if (BattleResultController.CheckBattleResult(out bool allyVictory))
        {
            string message = allyVictory ? "我方胜利" : "敌方胜利";
            BattleEventLog.Record(BattleEventType.BattleEnded, details: message);
            BattleReplayService.CompleteBattle(allyVictory);
            skills_active.EndBattle(message);
            BattleTriggerDispatcher.EndChain();
            TransitionTo(BattleState.BattleEnd);
            return;
        }
        TransitionTo(BattleState.TurnStart);
    }

    void TransitionTo(BattleState nextState)
    {
        currentState = nextState;
        stateEnteredAt = Time.time;
        BattleEventLog.Record(BattleEventType.StateChanged, currentActor, null, null, 0, nextState.ToString());
        StateChanged?.Invoke(nextState);
    }

    void SetCurrentActor(Shikimanager actor)
    {
        if (currentActor == actor)
        {
            return;
        }
        currentActor = actor;
        CurrentActorChanged?.Invoke(currentActor);
    }
}
