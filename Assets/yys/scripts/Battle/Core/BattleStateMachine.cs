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
    // 供静态入口定位当前组件的引用，使用前注意场景切换可能使对象失效。
    static BattleStateMachine instance;
    // 事件 StateChanged：TransitionTo 切换阶段后传出新状态，界面可以用 += 订阅并据此更新操作提示。
    public static event Action<BattleState> StateChanged;
    // 事件 CurrentActorChanged：行动者发生变化后通知监听者，回合收尾传入 null 表示当前无人行动。
    public static event Action<Shikimanager> CurrentActorChanged;

    // Update 每帧按它选择一个分支。TransitionTo 修改后，下一次更新才按新阶段执行。
    public BattleState currentState = BattleState.BattleStart;
    // 进入敌方决策后等待的秒数，经过这段时间才向 AI 或回放索取操作。
    public float enemyDecisionDelay = 1f;
    // 技能表现的默认等待秒数，实际时长还要看本次技能的表现配置。
    public float actionDisplayDuration = 0.75f;
    // 两次取出反应之间的等待秒数，每处理一项重新计时。
    public float reactionDisplayDuration = 0.25f;
    // 关闭时本次技能的展示等待时间设为零，技能效果仍会结算。
    public bool enableSkillPresentation = true;

    // 当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
    BattleRuntimeContext context;
    // 本回合从队首取出的角色，等待输入和处理追加效果时仍保留，收尾后清空。
    Shikimanager currentActor;
    // 玩家、AI 或回放提交的行动，包含角色、技能和目标，留给 ExecutePendingSkill 跨帧读取。
    BattleSkillRequest pendingRequest;
    // 开始处理被动之前记下的返回阶段。反应队列清空后跳到这里，避免再次执行原技能。
    BattleState reactionContinuation;
    // 进入阶段时的 Time.time，当前时间减它得到已等待的秒数。连续处理反应时也会重置。
    float stateEnteredAt;
    // 初始化完成后才允许 Update 推进，重置战斗时关闭。
    bool initialized;
    // 本次请求是否已尝试结算，避免展示期间每帧重复扣火和扣血。
    bool skillResolved;
    // 这一次技能实际要等待的秒数，展示结束后清零。
    float currentActionDisplayDuration;
    // 本回合是否发过结束事件，等待被动再回到 EndTurn 时靠它跳过重复发布。
    bool turnEndTriggerQueued;
    // 保留发布给 Buff 的同一个事件对象，稍后读取监听者写回的 CanAct。
    TurnStartEvent currentTurnStartEvent;

    // 实例已经初始化且尚未进入 BattleEnd 时为真。
    public static bool IsRunning => instance != null && instance.initialized && instance.currentState != BattleState.BattleEnd;
    // 当前行动者是友方且正处于选技能或选目标阶段时才允许提交操作。
    public static bool CanAcceptPlayerInput => instance != null && instance.currentActor != null &&
        instance.currentActor.friend && (instance.currentState == BattleState.PlayerInput || instance.currentState == BattleState.TargetSelect);
    // 外部读取当前行动者的入口，切换回合时可能为空。
    public static Shikimanager CurrentActor => instance == null ? null : instance.currentActor;
    // 外部查询战斗阶段的入口，没有状态机实例时按 BattleEnd 处理。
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
        // 玩家请求已经通过阶段、行动者和技能规则检查。此处只交接请求，返回 true 表示状态机已接收，实际扣火和效果执行发生在后续更新中。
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

        // 【主线 6 · 从这里跟一整局】每次 Update 只执行一个分支。TransitionTo 会立刻改状态、记时间并通知监听者，下一次 Update 才按新状态分派。
        // 开局先 CheckResult，双方仍有存活单位才进入 TurnStart。之后按回合开始、行动选择、技能执行、回合结束的顺序回到 CheckResult。
        // 中途遇到 ReactionResolve 就看 reactionContinuation，它保存反应结束后的去向。TargetSelect 则由 skills_active 的点击回调推进，所以这里没有对应的 case。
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
        // 【主线 7 · 取行动者】先读队首，暂时保留这条排期。队首失效时刷新后再取一次，仍取不到就返回胜负检查。
        // 正常行动的排期要到 EndTurn 才消耗，技能选择和被动处理期间都可以通过 CurrentActor 找回本回合的行动者。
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
        // 保存事件对象本身，订阅者会在 Publish 期间把控制结果写回同一个对象。若还触发了被动，先处理队列，再去 BuffResolve。
        // 例如回合开始时受到持续伤害，即使刚才取队首时还活着，到下一步也必须重新检查存活状态。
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

        // Buff 的回合开始逻辑已经由事件订阅者执行过，这里只取结果并释放引用。死亡走胜负检查，存活但受控走 TurnEnd，仍要完成回合收尾。
        // canAct：控制状态处理后角色是否还能行动。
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

        // 【主线 8 · 决定谁提供操作】我方正常模式等 skills_active.clickskill，回放模式由 SubmitReplayPlayerAction 读记录。
        // 敌方走 DecideEnemyAction，等待展示时间后由 AI 或回放提供请求。双方最终都把待执行的操作放进 pendingRequest。
        // next：通过阵营判断接下来等玩家输入还是由敌方决策，若有被动则先处理被动。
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
            // replayError：读取当前行动者的回放指令时产生的错误信息。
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
        // request：本次操作携带的请求数据。
        // error：调用失败时返回的具体原因。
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
        // 【主线 9 · 一次行动只结算一次】展示期间每帧都会再次进入这个方法。首次进入时先置位，再交给 SkillEffectResolver.Resolve。
        // 后续帧跳过结算，只等待展示时间结束，避免重复扣火、重复造成伤害。即使执行失败，这条请求也不会在下一帧自动重试。
        if (!skillResolved)
        {
            skillResolved = true;
            currentActionDisplayDuration = enableSkillPresentation
                ? BattleSkillPresentation.GetDuration(pendingRequest, actionDisplayDuration)
                : 0f;
            BattleTriggerDispatcher.BeginChain();
            // error：调用失败时返回的具体原因。


            // 真正执行技能结算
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
        // 每次等待结束只尝试取一项。处理这一项时可能又触发其他被动，因此成功取出后重置计时并返回，下一次再检查队列。
        // 直到取不到下一项才结束触发链，回到调用 BeginReactionResolution 时指定的阶段。
        // error：调用失败时返回的具体原因。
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
        // 把这里理解成一个分岔点。没有反应时直接切到 continuation，有反应时先记住目的地，再转到 ResolveReaction 分批处理。
        // 例如技能执行完传入 TurnEnd，协战等追加效果处理完后直接收尾，不会回到 SkillExecute 再放一次技能。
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
        // 【主线 10 · 分两次收尾】有行动者时第一次进入只发 TurnEndEvent，先置位以免回来后重复触发。即使没有被动，也会先返回并在下次更新继续。
        // 第二次进入时标记仍为 true，跳过发事件的分支，往下处理行动完成、回合日志和队列。这样回合末被动仍能读到原行动者。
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
            // 先用行动者确定本次行动对应的鬼火进度，再用其 ID 消耗行动排期。最后清空 CurrentActor，让界面知道这一回合已经结束。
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
        // 【主线 11 · 继续循环或结束】返回值表示是否分出胜负，out 参数才表示我方是否获胜。返回 false 时重新进入 TurnStart。
        // 有结果时控制器已处理结算页。这里再写结束事件、完成回放记录、清理操作状态，最后切到 BattleEnd，让 Update 在入口处停止推进。
        // allyVictory：本局是否由我方获胜。
        if (BattleResultController.CheckBattleResult(out bool allyVictory))
        {
            // message：用于反馈结果或失败原因的文字。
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
