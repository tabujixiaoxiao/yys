// 校验技能请求，计算实际消耗并筛选允许选择的目标。
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public static class BattleSkillRules
{
    public static int GetEffectiveCost(SkillData skill, int skillIndex)
    {
        if (skill == null || skillIndex <= 0)
        {
            return 0;
        }

        return Mathf.Max(0, skill.cost);
    }

    // 主要调用：BattleRuntimeContext.GetFireModel()。
    public static BattleFireModel GetFireModel(Shikimanager actor)
    {
        return BattleRuntimeContext.Current?.GetFireModel(actor);
    }

    // 主要调用：BattleFireModel.CanSpend()。
    public static bool CanPayCost(Shikimanager actor, SkillData skill, int skillIndex)
    {
        // cost：施放技能要消耗的鬼火。
        int cost = GetEffectiveCost(skill, skillIndex);
        // fire：当前使用的鬼火模型。
        BattleFireModel fire = GetFireModel(actor);
        return cost <= 0 || (fire != null && fire.CanSpend(cost));
    }

    // 先按技能范围和阵营构造候选列表，玩家高亮与敌方决策共用这套规则。
    // 涉及的调用：skilldata.cs 中的 SkillData.GetRangeKey()、BattleRuntimeContext.GetLivingUnits()。
    public static List<Shikimanager> GetEligibleTargets(Shikimanager actor, SkillData skill)
    {
        // result：当前方法要返回或进一步检查的结果。
        List<Shikimanager> result = new List<Shikimanager>();
        // context：当前这局的运行数据入口，可查询参战单位、行动顺序和双方鬼火。
        BattleRuntimeContext context = BattleRuntimeContext.Current;
        if (actor == null || skill == null || context == null)
        {
            return result;
        }

        // range：技能选择目标的范围。
        string range = skill.GetRangeKey();
        if (range == "Self")
        {
            if (actor.IsAlive)
            {
                result.Add(actor);
            }
            return result;
        }

        // canTargetDefeated：技能是否允许选择已倒下的单位。
        bool canTargetDefeated = HasEffect<ReviveEffectData>(skill);
        // units：参与当前流程的单位集合。
        IEnumerable<Shikimanager> units = canTargetDefeated
            ? context.Units.Values
            : context.GetLivingUnits();
        // target：当前操作指向的目标。
        foreach (Shikimanager target in units)
        {
            if (target == null || (!target.IsAlive && !canTargetDefeated))
            {
                continue;
            }
            if (range == "All" ||
                (range == "Enemy" && target.friend != actor.friend) ||
                (range == "Friendly" && target.friend == actor.friend))
            {
                result.Add(target);
            }
        }

        return result;
    }

    static bool HasEffect<T>(SkillData skill) where T : SkillEffectData
    {
        if (skill == null || skill.effects == null) return false;
        // i：遍历 skill.effects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skill.effects.Count; i++)
        {
            if (skill.effects[i] is T) return true;
        }
        return false;
    }

    // 逐项检查行动请求是否合法，失败原因返回给提交方。
    // 涉及的调用：BattleFireModel.CanSpend()。
    public static bool Validate(BattleSkillRequest request, out string error)
    {
        if (request == null || request.actor == null || !request.actor.IsAlive)
        {
            error = "行动单位无效";
            return false;
        }

        if (request.skill == null)
        {
            error = "技能数据缺失";
            return false;
        }

        if (!request.skill.HasEffectPipeline && !request.skill.allowLegacyEffects)
        {
            error = "技能未配置 Effects：" + request.skill.DisplayName;
            return false;
        }

        // eligible：经过条件筛选的可用目标。
        List<Shikimanager> eligible = GetEligibleTargets(request.actor, request.skill);
        if (request.targets.Count == 0)
        {
            error = "没有可用目标";
            return false;
        }

        // i：遍历 request.targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < request.targets.Count; i++)
        {
            if (!eligible.Contains(request.targets[i]))
            {
                error = "目标不符合技能范围";
                return false;
            }
        }

        // cost：施放技能要消耗的鬼火。
        int cost = GetEffectiveCost(request.skill, request.skillIndex);
        // fire：当前使用的鬼火模型。
        BattleFireModel fire = GetFireModel(request.actor);
        if (cost > 0 && (fire == null || !fire.CanSpend(cost)))
        {
            error = "鬼火不足，需要 " + cost + "，当前 " + (fire == null ? 0 : fire.CurrentFire);
            return false;
        }

        error = null;
        return true;
    }
}
