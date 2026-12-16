// 控制战斗阶段，决定何时等待玩家、执行技能、处理反应和检查胜负。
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

    // 主要调用：BattleTriggerDispatcher.EndChain()。
    void OnDestroy()
    {
        if (instance == this)
        {
            BattleTriggerDispatcher.EndChain();
            instance = null;
        }
    }

    // 找到或创建战斗状态机，把本局上下文交给 Initialize。
    public static BattleStateMachine EnsureExists(BattleRuntimeContext runtimeContext)
    {
        if (instance == null)
        {
            instance = new GameObject("BattleStateMachine").AddComponent<BattleStateMachine>();
        }
        instance.Initialize(runtimeContext);
        return instance;
    }

    // 主要调用：BattleTriggerDispatcher.EndChain()、BattleEventLog.Reset()。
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

    // 接收玩家请求，校验成功后保存到 pendingRequest，再进入技能执行阶段。
    // 涉及的调用：BattleSkillRules.Validate()。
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

    // 重置本局状态并启动重放记录，后续阶段由 Update 推进。
    // 涉及的调用：BattleTriggerDispatcher.EndChain()、BattleEventLog.Reset()。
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

    // 每帧只处理当前阶段；等待选择目标时由外部点击提交请求，不能在这里自动跳过。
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

    // 从队首取得行动者，发布回合开始事件；先处理事件引出的反应，再判断能否出手。
    // 涉及的调用：BattleRuntimeContext.GetCurrentActor()、BattleRuntimeContext.RefreshTurnQueue()。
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

    // 读取回合开始事件的 CanAct；受控时跳过行动，否则按阵营转入玩家输入或敌方决策。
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

    // 等待展示间隔，重放时读取已有操作，正常战斗时向 AI 请求行动。
    // 涉及的调用：BattleReplayService.TryGetNextAction()、BattleEnemyAI.ChooseAction()。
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

    // 普通游玩时等待玩家点击；回放时从记录中读取要提交的请求。
    // 涉及的调用：BattleReplayService.TryGetNextAction()。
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

    // 用 skillResolved 区分首次结算和后续等待展示的帧，防止一次技能反复扣血。
    // 调用 SkillEffectResolver.Resolve() 执行当前请求，展示结束后再处理反应。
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

    // 逐次处理待执行动作，反应结束后回到 reactionContinuation 记录的阶段。
    // 涉及的调用：BattleTriggerDispatcher.ResolveNext()、BattleTriggerDispatcher.EndChain()。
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

    // 记录处理完被动后要返回的阶段，队列为空则直接继续。
    // 涉及的调用：BattleTriggerDispatcher.EndChain()。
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

    // 先处理回合结束触发，再结算资源并推进队列，最后检查胜负。
    // 涉及的调用：BattleTriggerDispatcher.BeginChain()、BattleEventBus.Publish()。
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

    // 检查双方存活状态，已分胜负时结束重放记录，否则开启下一回合。
    // 涉及的调用：BattleResultController.CheckBattleResult()、BattleReplayService.CompleteBattle()。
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

    // 更新当前阶段与进入时间，并通知监听状态变化的对象。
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
