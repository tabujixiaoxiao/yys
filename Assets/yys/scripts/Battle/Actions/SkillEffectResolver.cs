// 执行一次技能：验证请求、支付鬼火，并按配置依次执行各效果。
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;

public static class SkillEffectResolver
{
    static readonly ProfilerMarker ResolveMarker = new ProfilerMarker("YYS.Battle.Skill.Resolve");

    public static bool Resolve(BattleSkillRequest request, out string error)
    {
        using (ResolveMarker.Auto())
        {
            return ResolveInternal(request, out error);
        }
    }

    // 先校验再尝试扣火；成功后记录行动，按 HasEffectPipeline 选择配置管线或旧版结算。
    // 调用 BattleSkillRules.Validate() 检查请求，BattleFireModel.TrySpend() 扣火，BattleReplayService.RecordAction() 记录行动。
    static bool ResolveInternal(BattleSkillRequest request, out string error)
    {
        if (!BattleSkillRules.Validate(request, out error))
        {
            return false;
        }

        BattleRuntimeContext context = BattleRuntimeContext.Current;
        Shikimanager actor = request.actor;
        SkillData skill = request.skill;
        int cost = request.source == BattleActionSource.System ? 0 : BattleSkillRules.GetEffectiveCost(skill, request.skillIndex);
        BattleFireModel fire = context?.GetFireModel(actor);
        if (cost > 0 && (fire == null || !fire.TrySpend(cost)))
        {
            error = "鬼火扣除失败";
            return false;
        }

        BattleReplayService.RecordAction(request);
        BattleEventLog.Record(BattleEventType.SkillUsed, actor, null, skill, cost, request.source.ToString());
        BattleLogUI.Log(actor.GetDisplayName() + " 使用 " + skill.DisplayName);
        if (cost > 0)
        {
            BattleEventLog.Record(BattleEventType.FireSpent, actor, null, skill, cost,
                fire.CurrentFire + "/" + fire.MaxFire);
            BattleLogUI.Log((actor.friend ? "我方" : "敌方") + "消耗鬼火 " + cost +
                "，剩余 " + fire.CurrentFire + "/" + fire.MaxFire);
        }

        if (skill.HasEffectPipeline)
        {
            ResolvePipeline(request, skill.effects, null, null);
        }
        else if (skill.allowLegacyEffects)
        {
            ResolveLegacy(request, context);
        }
        else
        {
            error = "技能未配置 Effects：" + skill.DisplayName;
            return false;
        }

        BattleEventBus.Publish(new SkillUsedEvent(
            actor, request.targets.Count > 0 ? request.targets[0] : null, skill, request.source));
        error = null;
        return true;
    }

    public static void ResolvePassiveEffects(
        Shikimanager owner,
        Shikimanager selectedTarget,
        PassiveData passive,
        BattleTriggerEvent triggerEvent)
    {
        if (owner == null || passive == null || passive.effects == null || passive.effects.Count == 0)
        {
            return;
        }

        List<Shikimanager> targets = new List<Shikimanager>();
        if (selectedTarget != null)
        {
            targets.Add(selectedTarget);
        }
        else
        {
            targets.Add(owner);
        }

        BattleSkillRequest request = new BattleSkillRequest(owner, null, -1, targets, BattleActionSource.System);
        ResolvePipeline(request, passive.effects, triggerEvent, passive);
    }

    // 按 executionOrder 从小到大遍历效果，为每个有效目标调用具体子类的 Resolve。
    // 涉及的调用：SkillEffectData.Resolve()。
    static void ResolvePipeline(
        BattleSkillRequest request,
        List<SkillEffectData> sourceEffects,
        BattleTriggerEvent triggerEvent,
        PassiveData passive)
    {
        List<SkillEffectData> orderedEffects = new List<SkillEffectData>();
        for (int i = 0; i < sourceEffects.Count; i++)
        {
            if (sourceEffects[i] != null)
            {
                orderedEffects.Add(sourceEffects[i]);
            }
        }
        orderedEffects.Sort((left, right) => left.executionOrder.CompareTo(right.executionOrder));

        for (int i = 0; i < orderedEffects.Count; i++)
        {
            SkillEffectData effect = orderedEffects[i];
            List<Shikimanager> targets = ResolveTargets(request, effect.targetMode, triggerEvent);
            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                Shikimanager target = targets[targetIndex];
                if (target == null || (!target.IsAlive && !(effect is ReviveEffectData)) ||
                    (target.IsAlive && effect is ReviveEffectData))
                {
                    continue;
                }
                effect.Resolve(new BattleEffectContext(
                    request, target, BattleRuntimeContext.Current, triggerEvent, passive));
            }
        }
    }

    // 决定当前效果作用于手动选择的目标还是按规则重新选人。
    // 涉及的调用：BattleTriggerDispatcher.ResolveTarget()。
    static List<Shikimanager> ResolveTargets(
        BattleSkillRequest request,
        EffectTargetMode targetMode,
        BattleTriggerEvent triggerEvent)
    {
        List<Shikimanager> targets = new List<Shikimanager>();
        if (request == null || request.actor == null)
        {
            return targets;
        }

        if (targetMode == EffectTargetMode.SelectedTargets)
        {
            targets.AddRange(request.targets);
            return targets;
        }

        Shikimanager resolved = BattleTriggerDispatcher.ResolveTarget(request.actor, targetMode, triggerEvent);
        if (resolved != null)
        {
            targets.Add(resolved);
        }
        return targets;
    }

    // 仅在走旧技能分支时使用，读取旧字段计算伤害、治疗和特殊效果。
    // 涉及的调用：Circle2DVisual.FlashHit()、skilldata.cs 中的 SkillData.GetDamageValue()。
    static void ResolveLegacy(BattleSkillRequest request, BattleRuntimeContext context)
    {
        for (int i = 0; i < request.targets.Count; i++)
        {
            Shikimanager target = request.targets[i];
            if (target == null || !target.IsAlive)
            {
                continue;
            }

            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            visual?.FlashHit();

            int damage = Mathf.Max(0, request.skill.GetDamageValue());
            if (damage > 0)
            {
                BattleDamageService.DealDamage(request.actor, target, request.skill, damage);
            }
            if (!target.IsAlive)
            {
                continue;
            }

            int heal = Mathf.Max(0, request.skill.GetHealValue());
            if (heal > 0)
            {
                BattleDamageService.Heal(request.actor, target, request.skill, heal);
            }

            ApplyLegacySpecialEffects(request.actor, target, request.skill, context);
            ApplyLegacyBuffs(request.actor, target, request.skill);
        }
    }

    // 主要调用：BattleRuntimeContext.RequestTurnQueueRebuild()、BattleRuntimeContext.AdjustTurnProgress()。
    static void ApplyLegacySpecialEffects(
        Shikimanager actor,
        Shikimanager target,
        SkillData skill,
        BattleRuntimeContext context)
    {
        if (skill.speedBuffValue != 0)
        {
            int oldSpeed = target.EffectiveSpeed;
            target.stspeed = Mathf.Max(1, target.stspeed + skill.speedBuffValue);
            context?.RequestTurnQueueRebuild();
            BattleLogUI.Log(actor.GetDisplayName() + " 将 " + target.GetDisplayName() +
                " 的速度从 " + oldSpeed + " 调整为 " + target.EffectiveSpeed);
        }

        float progressDelta = skill.pullBarPercent - skill.pushBarPercent;
        if (!Mathf.Approximately(progressDelta, 0f) && context != null)
        {
            context.AdjustTurnProgress(target.Id, progressDelta);
        }
    }

    // 主要调用：BuffController.AddBuff()。
    static void ApplyLegacyBuffs(Shikimanager actor, Shikimanager target, SkillData skill)
    {
        if (skill.buffsToApply == null || skill.buffsToApply.Length == 0)
        {
            return;
        }

        BuffController controller = target.GetComponent<BuffController>();
        if (controller == null)
        {
            controller = target.gameObject.AddComponent<BuffController>();
        }

        for (int i = 0; i < skill.buffsToApply.Length; i++)
        {
            BuffData buff = skill.buffsToApply[i];
            if (buff != null && BattleRandom.Value <= Mathf.Clamp01(skill.buffHitRate))
            {
                controller.AddBuff(buff, actor);
            }
        }
    }
}
