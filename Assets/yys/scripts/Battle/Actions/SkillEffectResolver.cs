// 执行一次技能：验证请求、支付鬼火，并按配置依次执行各效果。
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Yys.Battle.Core;

public static class SkillEffectResolver
{
    // 在 Profiler 中标出效果解析耗时。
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
        // 【执行 1】进入实际结算时重新检查请求。玩家提交时的检查只覆盖当时的状态，AI 等来源也需要在这个入口接受检查。
        if (!BattleSkillRules.Validate(request, out error))
        {
            return false;
        }

        // context：当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
        BattleRuntimeContext context = BattleRuntimeContext.Current;
        // actor：本次行动的发起角色，用来确定技能归属和所属阵营。
        Shikimanager actor = request.actor;
        // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
        SkillData skill = request.skill;
        // 【执行 2】系统请求在这里按零消耗处理，其余请求用技能和槽位计算费用。按行动者所属阵营取资源，扣费失败就提前返回。
        // 下方 RecordAction 在扣费之后、具体效果之前。因此看到行动记录只能说明已经过了扣费关，不能据此判断每个效果都生效了。
        // cost：施放技能要消耗的鬼火。
        int cost = request.source == BattleActionSource.System ? 0 : BattleSkillRules.GetEffectiveCost(skill, request.skillIndex);
        // fire：当前使用的鬼火模型。
        BattleFireModel fire = context?.GetFireModel(actor);
        if (cost > 0 && (fire == null || !fire.TrySpend(cost)))
        {
            error = "鬼火扣除失败";
            return false;
        }

        BattleReplayService.RecordAction(request);
        BattleEventLog.Record(BattleEventType.SkillUsed, actor, null, skill, cost, request.source.ToString());//记录
        BattleLogUI.Log(actor.GetDisplayName() + " 使用 " + skill.DisplayName);
        if (cost > 0)
        {
            BattleEventLog.Record(BattleEventType.FireSpent, actor, null, skill, cost,
                fire.CurrentFire + "/" + fire.MaxFire);
            BattleLogUI.Log((actor.friend ? "我方" : "敌方") + "消耗鬼火 " + cost +
                "，剩余 " + fire.CurrentFire + "/" + fire.MaxFire);
        }

        // 【执行 3】优先按配置的效果列表执行。只有缺少列表且允许旧逻辑时才进 ResolveLegacy，两条路径不会叠加执行。
        // 两种路径都不可用时这里会返回失败。注意前面的扣费和记录已经发生，这个分支没有回滚它们。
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

        // 【执行 4】直接效果已经处理完才发布用技事件。事件只带首个目标或空值，不能从这里推断技能只影响一个人。
        // 追踪后续被动请看 BattleTriggerDispatcher.OnSkillUsed，再回到状态机的 ResolveReaction 看何时执行。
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

        // targets：这一轮选出的目标列表，后续按列表逐个处理。
        List<Shikimanager> targets = new List<Shikimanager>();
        if (selectedTarget != null)
        {
            targets.Add(selectedTarget);
        }
        else
        {
            targets.Add(owner);
        }

        // request：本次操作携带的请求数据。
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
        // orderedEffects：滤掉空项后按执行顺序排序的配置副本。
        List<SkillEffectData> orderedEffects = new List<SkillEffectData>();
        // i：遍历 sourceEffects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < sourceEffects.Count; i++)
        {
            if (sourceEffects[i] != null)
            {
                orderedEffects.Add(sourceEffects[i]);
            }
        }
        // 先过滤空配置并排序副本，再逐个效果解析目标。例如同一个技能可以先对选中敌人造成伤害，再对施法者自己施加增益。
        // 调试时区分 request.targets 和循环内的 targets，前者是操作提交的选择，后者由当前效果的 targetMode 决定。
        orderedEffects.Sort((left, right) => left.executionOrder.CompareTo(right.executionOrder));

        // i：遍历 orderedEffects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < orderedEffects.Count; i++)
        {
            // effect：当前要解析或记录的单项效果。
            SkillEffectData effect = orderedEffects[i];
            // targets：这一轮选出的目标列表，后续按列表逐个处理。
            List<Shikimanager> targets = ResolveTargets(request, effect.targetMode, triggerEvent);
            // targetIndex：遍历 targets 时的下标，从当前位置取出本轮要处理的元素。
            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                // target：当前操作指向的目标。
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
        // targets：这一轮选出的目标列表，后续按列表逐个处理。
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

        // resolved：解析后得到的结果。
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
        // i：遍历 request.targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < request.targets.Count; i++)
        {
            // target：当前操作指向的目标。
            Shikimanager target = request.targets[i];
            if (target == null || !target.IsAlive)
            {
                continue;
            }

            // visual：当前对象的显示组件。
            Circle2DVisual visual = target.GetComponent<Circle2DVisual>();
            visual?.FlashHit();

            // damage：伤害数值。
            int damage = Mathf.Max(0, request.skill.GetDamageValue());
            if (damage > 0)
            {
                BattleDamageService.DealDamage(request.actor, target, request.skill, damage);
            }
            if (!target.IsAlive)
            {
                continue;
            }

            // heal：治疗量。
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
            // oldSpeed：重新计算之前的速度。
            int oldSpeed = target.EffectiveSpeed;
            target.stspeed = Mathf.Max(1, target.stspeed + skill.speedBuffValue);
            context?.RequestTurnQueueRebuild();
            BattleLogUI.Log(actor.GetDisplayName() + " 将 " + target.GetDisplayName() +
                " 的速度从 " + oldSpeed + " 调整为 " + target.EffectiveSpeed);
        }

        // progressDelta：本次对行动进度施加的偏移。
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

        // controller：接收本次操作的控制组件。
        BuffController controller = target.GetComponent<BuffController>();
        if (controller == null)
        {
            controller = target.gameObject.AddComponent<BuffController>();
        }

        // i：遍历 skill.buffsToApply 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skill.buffsToApply.Length; i++)
        {
            // buff：本次处理的状态或状态配置。
            BuffData buff = skill.buffsToApply[i];
            if (buff != null && BattleRandom.Value <= Mathf.Clamp01(skill.buffHitRate))
            {
                controller.AddBuff(buff, actor);
            }
        }
    }
}
