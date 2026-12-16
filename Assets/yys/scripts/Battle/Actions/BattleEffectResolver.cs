// 按效果类型分发结算请求，统一处理伤害、状态、行动进度和鬼火。
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;

public static class BattleEffectResolver
{
    static readonly ProfilerMarker ResolveMarker = new ProfilerMarker("YYS.Battle.Effect.Resolve");
    public static BattleEffect CurrentEffect { get; private set; }
    public static BattleEffectResult LastResult { get; private set; }
    public static BeforeDamageEvent LastBeforeDamage { get; private set; }
    public static AfterDamageEvent LastAfterDamage { get; private set; }

    internal static void RecordDamageEvents(BeforeDamageEvent before, AfterDamageEvent after)
    {
        LastBeforeDamage = before;
        LastAfterDamage = after;
    }

    public static void Reset()
    {
        CurrentEffect = null;
        LastResult = null;
        LastBeforeDamage = null;
        LastAfterDamage = null;
    }

    // 统一接收单个效果，用 ResolveInternal 分派到对应的结算分支。
    public static BattleEffectResult Resolve(BattleEffect effect)
    {
        using (ResolveMarker.Auto())
        {
            CurrentEffect = effect;
            try { return LastResult = ResolveInternal(effect); }
            finally { CurrentEffect = null; }
        }
    }

    // 根据实际效果类型选择处理函数；伤害和治疗由 BattleDamageService 计算。
    // 涉及的调用：BattleDamageService.ResolveDamage()、BattleDamageService.ResolveHeal()。
    static BattleEffectResult ResolveInternal(BattleEffect effect)
    {
        if (effect == null) return BattleEffectResult.Failed(null, "Effect is null.");
        if (effect is DamageBattleEffect damage) return BattleDamageService.ResolveDamage(damage);
        if (effect is HealBattleEffect heal) return BattleDamageService.ResolveHeal(heal);
        if (effect is ApplyBuffBattleEffect applyBuff) return ResolveApplyBuff(applyBuff);
        if (effect is SpeedModifierBattleEffect speed) return ResolveSpeed(speed);
        if (effect is TurnProgressBattleEffect progress) return ResolveTurnProgress(progress);
        if (effect is ModifyFireBattleEffect fire) return ResolveFire(fire);
        if (effect is ShieldBattleEffect shield) return ResolveShield(shield);
        if (effect is DispelBattleEffect dispel) return ResolveDispel(dispel);
        if (effect is ReviveBattleEffect revive) return ResolveRevive(revive);
        if (effect is MultiHitDamageBattleEffect multiHit) return ResolveMultiHit(multiHit);
        if (effect is AssistAttackBattleEffect assist) return ResolveAssist(assist);
        return BattleEffectResult.Failed(effect, "Unsupported effect type: " + effect.EffectType);
    }

    // 查找或创建目标的状态组件，尝试附加状态并通知监听者。
    // 涉及的调用：BuffController.AddBuff()、BattleEventBus.Publish()。
    static BattleEffectResult ResolveApplyBuff(ApplyBuffBattleEffect effect)
    {
        if (effect.Target == null || !effect.Target.IsAlive || effect.Buff == null)
            return BattleEffectResult.Failed(effect, "Buff target or data is invalid.");
        BuffController controller = GetOrCreateBuffController(effect.Target);
        controller.AddBuff(effect.Buff, effect.Source, effect.ValueOverride);
        BattleEventBus.Publish(new BuffChangedEvent(effect, 1));
        return new BattleEffectResult(effect, true, appliedValue: 1);
    }

    // 修正速度并请求重建后续行动顺序。
    // 涉及的调用：BattleRuntimeContext.RequestTurnQueueRebuild()。
    static BattleEffectResult ResolveSpeed(SpeedModifierBattleEffect effect)
    {
        if (effect.Target == null || !effect.Target.IsAlive)
            return BattleEffectResult.Failed(effect, "Speed target is invalid.");
        int before = effect.Target.EffectiveSpeed;
        effect.Target.stspeed = Mathf.Max(1, effect.Target.stspeed + Mathf.RoundToInt(effect.Value));
        BattleRuntimeContext.Current?.RequestTurnQueueRebuild();
        int applied = effect.Target.EffectiveSpeed - before;
        return new BattleEffectResult(effect, true, Mathf.RoundToInt(effect.Value), applied);
    }

    // 调整单位在行动条上的进度，发布变化事件。
    // 涉及的调用：BattleRuntimeContext.AdjustTurnProgress()、BattleEventBus.Publish()。
    static BattleEffectResult ResolveTurnProgress(TurnProgressBattleEffect effect)
    {
        bool changed = effect.Target != null && BattleRuntimeContext.Current != null &&
            BattleRuntimeContext.Current.AdjustTurnProgress(effect.Target.Id, effect.Value);
        BattleEventBus.Publish(new TurnProgressChangedEvent(effect, changed));
        return new BattleEffectResult(effect, changed, appliedValue: changed ? 1 : 0);
    }

    // 修改当前一方的鬼火并记录实际增减量。
    // 涉及的调用：BattleRuntimeContext.GetFireModel()、BattleFireModel.Modify()。
    static BattleEffectResult ResolveFire(ModifyFireBattleEffect effect)
    {
        Yys.Battle.Core.BattleFireModel fire = BattleRuntimeContext.Current?.GetFireModel(effect.Source);
        if (fire == null) return BattleEffectResult.Failed(effect, "Fire model is unavailable.");
        int before = fire.CurrentFire;
        fire.Modify(Mathf.RoundToInt(effect.Value));
        int after = fire.CurrentFire;
        BattleEventBus.Publish(new FireChangedEvent(effect, before, after));
        return new BattleEffectResult(effect, true, Mathf.RoundToInt(effect.Value), after - before);
    }

    // 把护盾作为状态附到目标，供后续伤害抵扣。
    // 涉及的调用：BuffController.AddBuff()、BattleEventBus.Publish()。
    static BattleEffectResult ResolveShield(ShieldBattleEffect effect)
    {
        if (effect.Target == null || !effect.Target.IsAlive || effect.ShieldBuff == null)
            return BattleEffectResult.Failed(effect, "Shield target or data is invalid.");
        BuffController controller = GetOrCreateBuffController(effect.Target);
        int amount = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        controller.AddBuff(effect.ShieldBuff, effect.Source, amount);
        BattleEventBus.Publish(new BuffChangedEvent(effect, 1));
        return new BattleEffectResult(effect, true, amount, amount);
    }

    // 移除符合条件的状态并返回实际移除数。
    // 涉及的调用：BuffController.Dispel()、BattleEventBus.Publish()。
    static BattleEffectResult ResolveDispel(DispelBattleEffect effect)
    {
        BuffController controller = effect.Target == null ? null : effect.Target.GetComponent<BuffController>();
        int removed = controller == null ? 0 : controller.Dispel(effect.RemoveDebuffs, effect.MaxCount);
        BattleEventBus.Publish(new BuffChangedEvent(effect, removed));
        return new BattleEffectResult(effect, true, effect.MaxCount, removed);
    }

    // 恢复阵亡角色的生命和显示，再更新行动队列。
    // 涉及的调用：Shikimanager.Revive()、BattleRuntimeContext.RefreshTurnQueue()。
    static BattleEffectResult ResolveRevive(ReviveBattleEffect effect)
    {
        if (effect.Target == null || effect.Target.IsAlive)
            return BattleEffectResult.Failed(effect, "Revive requires a defeated target.");
        int hp = Mathf.Max(1, Mathf.RoundToInt(effect.Target.maxHP * effect.MaxHpRatio));
        if (!effect.Target.Revive(hp))
            return BattleEffectResult.Failed(effect, "Target could not be revived.");
        BattleRuntimeContext.Current?.RefreshTurnQueue(true);
        BattleLogUI.Log(effect.Target.GetDisplayName() + " 已复活，恢复 " + hp + " 点生命");
        return new BattleEffectResult(effect, true, hp, hp);
    }

    // 将多段效果拆为多次结算，逐段处理目标状态。
    static BattleEffectResult ResolveMultiHit(MultiHitDamageBattleEffect effect)
    {
        if (effect.Target == null || !effect.Target.IsAlive)
            return BattleEffectResult.Failed(effect, "Multi-hit target is invalid.");
        int total = Mathf.Max(0, Mathf.RoundToInt(effect.Value));
        int hits = Mathf.Max(1, effect.HitCount);
        int applied = 0;
        int absorbed = 0;
        for (int i = 0; i < hits && effect.Target.IsAlive; i++)
        {
            int amount = total / hits + (i < total % hits ? 1 : 0);
            BattleEffectResult hit = Resolve(new DamageBattleEffect(
                effect.Source, effect.Target, amount, effect.SkillSource,
                passive: effect.PassiveSource, config: effect.ConfigSource,
                triggerEvent: effect.TriggerEvent));
            applied += hit.AppliedValue;
            absorbed += hit.AbsorbedValue;
        }
        return new BattleEffectResult(effect, true, total, applied, absorbed);
    }

    // 选出协战角色并把后续动作交给反应队列。
    // 涉及的调用：BattleTriggerDispatcher.SelectRandomAssistant()、BattleSkillRules.GetEligibleTargets()。
    static BattleEffectResult ResolveAssist(AssistAttackBattleEffect effect)
    {
        if (effect.Source == null || effect.Target == null || !effect.Target.IsAlive)
            return BattleEffectResult.Failed(effect, "Assist source or target is invalid.");

        Shikimanager assistant = BattleTriggerDispatcher.SelectRandomAssistant(effect.Source);
        if (assistant == null || assistant.curshiki == null || assistant.curshiki.shikskill == null)
            return BattleEffectResult.Failed(effect, "No ally is available to assist.");

        SkillData assistSkill = null;
        int skillIndex = -1;
        for (int i = 0; i < assistant.curshiki.shikskill.Length; i++)
        {
            SkillData candidate = assistant.curshiki.shikskill[i];
            if (candidate != null && candidate.HasEffectPipeline &&
                BattleSkillRules.GetEligibleTargets(assistant, candidate).Contains(effect.Target))
            {
                assistSkill = candidate;
                skillIndex = i;
                break;
            }
        }
        if (assistSkill == null)
            return BattleEffectResult.Failed(effect, "Assistant has no valid skill.");

        bool queued = BattleTriggerDispatcher.EnqueueSystemAction(
            new BattleSkillRequest(assistant, assistSkill, skillIndex,
                new[] { effect.Target }, BattleActionSource.System),
            "assist:" + effect.Source.Id + ":" + assistant.Id + ":" + effect.ConfigSource?.GetInstanceID());
        if (queued)
            BattleLogUI.Log(assistant.GetDisplayName() + " 响应协战");
        return new BattleEffectResult(effect, queued, appliedValue: queued ? 1 : 0);
    }

    static BuffController GetOrCreateBuffController(Shikimanager target)
    {
        BuffController controller = target.GetComponent<BuffController>();
        return controller != null ? controller : target.gameObject.AddComponent<BuffController>();
    }
}
