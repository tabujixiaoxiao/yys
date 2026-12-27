// 枚举可用技能和目标，比较候选分数并给出敌方行动及选择理由。
using System;
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public enum BattleAIBehavior { Attack, Heal, Control, Support, Revive }

public sealed class BattleAIDecisionSnapshot
{
    // 行动者的单位 ID。
    public int ActorId { get; internal set; }
    // 技能显示名。
    public string SkillName { get; internal set; }
    // 候选目标的名称。
    public string TargetNames { get; internal set; }
    // AI 对技能用途的分类。
    public BattleAIBehavior Behavior { get; internal set; }
    // 该方案的评分，越高越优先。
    public float Score { get; internal set; }
    // 当前能用于施放技能的鬼火。
    public int AvailableFire { get; internal set; }
    // 本次判断的依据或失败原因。
    public string Reason { get; internal set; }
}

public sealed class BattleAICandidateScore
{
    // 技能在角色技能数组中的下标，系统效果可能用 -1 表示不占技能槽。
    public int SkillIndex { get; internal set; }
    // 技能显示名。
    public string SkillName { get; internal set; }
    // 候选目标的名称。
    public string TargetNames { get; internal set; }
    // 目标的单位 ID 列表。
    public IReadOnlyList<int> TargetIds => targetIds;
    // AI 对技能用途的分类。
    public BattleAIBehavior Behavior { get; internal set; }
    // 该方案的评分，越高越优先。
    public float Score { get; internal set; }
    // 施放技能要消耗的鬼火。
    public int Cost { get; internal set; }
    // 当前鬼火是否足够。
    public bool Affordable { get; internal set; }
    // 是否存在符合规则的目标。
    public bool HasLegalTarget { get; internal set; }
    // 资源和目标条件是否允许选择这项方案。
    public bool Selectable => Affordable && HasLegalTarget && skill != null;
    // 本次判断的依据或失败原因。
    public string Reason { get; internal set; }

    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    internal SkillData skill;
    // 伤害数值。
    internal int damage;
    // 这一轮选出的目标列表，后续按列表逐个处理。
    internal readonly List<Shikimanager> targets = new List<Shikimanager>();
    // 目标的单位 ID 列表。
    readonly List<int> targetIds = new List<int>();

    internal void SetTargets(List<Shikimanager> selected)
    {
        targets.Clear();
        targetIds.Clear();
        if (selected == null) return;
        // i：遍历 selected 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < selected.Count; i++)
        {
            // target：当前操作指向的目标。
            Shikimanager target = selected[i];
            if (target == null) continue;
            targets.Add(target);
            targetIds.Add(target.Id);
        }
    }
}

public static class BattleEnemyAI
{
    sealed class SkillProfile
    {
        // 伤害数值。
        public int damage;
        // 治疗量。
        public int heal;
        // 护盾数值。
        public int shield;
        // 该方案是否包含复活效果。
        public bool revive;
        // 该方案能否为己方清除减益。
        public bool cleanse;
        // 该方案能否驱散对方增益。
        public bool dispel;
        // AI 估算技能对行动进度的影响，用于评价拉条或推条效果。
        public float turnProgress;
        // 涉及的状态集合。
        public readonly List<BuffData> buffs = new List<BuffData>();

        // AI 对技能用途的分类。
        public BattleAIBehavior Behavior
        {
            get
            {
                if (revive) return BattleAIBehavior.Revive;
                if (heal > 0) return BattleAIBehavior.Heal;
                // i：遍历 buffs 时的下标，从当前位置取出本轮要处理的元素。
                for (int i = 0; i < buffs.Count; i++)
                    if (buffs[i] != null && (buffs[i].isDebuff || buffs[i].buffType == BuffType.Stun))
                        return BattleAIBehavior.Control;
                return damage > 0 ? BattleAIBehavior.Attack : BattleAIBehavior.Support;
            }
        }
    }

    // AI 记住的集火目标 ID。
    static int focusTargetId = -1;
    // 最近选中的 AI 方案，供调试窗口查看。
    public static BattleAIDecisionSnapshot LastDecision { get; private set; }
    // 事件 DecisionMade：AI 完成选择时向监听者发送本次决策。
    public static event Action<BattleAIDecisionSnapshot> DecisionMade;

    public static void Reset()
    {
        focusTargetId = -1;
        LastDecision = null;
    }

    // 从候选中选出本回合的行动，把选择理由写进事件记录。
    // 涉及的调用：BattleSkillRules.GetFireModel()。
    public static BattleSkillRequest ChooseAction(Shikimanager actor)
    {
        // candidates：待比较的候选方案或目标。
        IReadOnlyList<BattleAICandidateScore> candidates = EvaluateActions(actor);
        // 从 DecideEnemyAction 进入。只比较可选方案，遇到更高分才替换，所以同分保留先遇到的方案。
        // 没有合适方案时返回 null，状态机会结束本回合。选中后返回技能请求，扣火和结算与玩家共用同一个入口。
        // best：目前得分最高的可选方案。只有更高分才替换，平分保留较早遇到的方案。
        BattleAICandidateScore best = null;
        // availableFire：当前能用于施放技能的鬼火。
        int availableFire = BattleSkillRules.GetFireModel(actor)?.CurrentFire ?? 0;
        // i：遍历 candidates 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < candidates.Count; i++)
        {
            // candidate：正在检查是否满足条件的候选项。
            BattleAICandidateScore candidate = candidates[i];
            if (!candidate.Selectable || (best != null && candidate.Score <= best.Score)) continue;
            best = candidate;
        }

        if (best == null) return null;
        // bestRequest：由最高分可选方案组装的技能请求。
        BattleSkillRequest bestRequest = new BattleSkillRequest(
            actor, best.skill, best.SkillIndex, best.targets, BattleActionSource.EnemyAI);
        if (best.damage > 0 && bestRequest.targets.Count > 0) focusTargetId = bestRequest.targets[0].Id;
        LastDecision = new BattleAIDecisionSnapshot
        {
            ActorId = actor.Id,
            SkillName = best.SkillName,
            TargetNames = best.TargetNames,
            Behavior = best.Behavior,
            Score = best.Score,
            AvailableFire = availableFire,
            Reason = best.Reason
        };
        BattleEventLog.Record(BattleEventType.AIDecision, actor, bestRequest.targets[0], bestRequest.skill,
            Mathf.RoundToInt(best.Score), best.Reason);
        Debug.Log("[BattleAI] " + actor.GetDisplayName() + " -> " + LastDecision.SkillName +
            " / " + LastDecision.TargetNames + " / score=" + best.Score.ToString("F1") + " / " + best.Reason);
        DecisionMade?.Invoke(LastDecision);
        return bestRequest;
    }

    // 跳过付不起费用的技能，为剩余技能枚举合法目标并计算分数。
    // 涉及的调用：BattleSkillRules.GetFireModel()、BattleSkillRules.CanPayCost()。
    public static IReadOnlyList<BattleAICandidateScore> EvaluateActions(Shikimanager actor)
    {
        // result：当前方法要返回或进一步检查的结果。
        List<BattleAICandidateScore> result = new List<BattleAICandidateScore>();
        if (actor == null || !actor.IsAlive || actor.curshiki == null || actor.curshiki.shikskill == null)
            return result;

        // availableFire：当前能用于施放技能的鬼火。
        int availableFire = BattleSkillRules.GetFireModel(actor)?.CurrentFire ?? 0;
        // skillIndex：遍历 actor.curshiki.shikskill 时的下标，从当前位置取出本轮要处理的元素。
        for (int skillIndex = 0; skillIndex < actor.curshiki.shikskill.Length; skillIndex++)
        {
            // skill：本次使用的技能配置，决定消耗、目标和要执行的效果。
            SkillData skill = actor.curshiki.shikskill[skillIndex];
            if (skill == null) continue;
            // profile：供 AI 评分使用的技能效果概况。
            SkillProfile profile = Analyze(skill);
            // affordable：当前鬼火是否足够。
            bool affordable = BattleSkillRules.CanPayCost(actor, skill, skillIndex);
            // eligible：经过条件筛选的可用目标。
            List<Shikimanager> eligible = BattleSkillRules.GetEligibleTargets(actor, skill);
            eligible.Sort((left, right) =>
            {
                // comparison：比较两项后得到的排序依据。
                int comparison = ScoreTarget(actor, profile, right).CompareTo(ScoreTarget(actor, profile, left));
                return comparison != 0 ? comparison : left.Id.CompareTo(right.Id);
            });
            // selected：当前选中的项或选中状态。
            List<Shikimanager> selected = eligible.Count == 0 ? new List<Shikimanager>() : SelectTargets(skill, eligible);
            // score：该方案的评分，越高越优先。
            float score = selected.Count == 0
                ? float.MinValue
                : ScoreSkill(actor, skill, skillIndex, profile, selected, availableFire, out _);
            // reason：本次判断的依据或失败原因。
            string reason;
            if (!affordable)
                reason = "Unaffordable, fire " + availableFire + ", cost " + BattleSkillRules.GetEffectiveCost(skill, skillIndex);
            else if (selected.Count == 0)
                reason = "No legal target";
            else
                ScoreSkill(actor, skill, skillIndex, profile, selected, availableFire, out reason);

            // candidate：正在检查是否满足条件的候选项。
            BattleAICandidateScore candidate = new BattleAICandidateScore
            {
                SkillIndex = skillIndex,
                SkillName = skill.DisplayName,
                TargetNames = JoinTargetNames(selected),
                Behavior = profile.Behavior,
                Score = score,
                Cost = BattleSkillRules.GetEffectiveCost(skill, skillIndex),
                Affordable = affordable,
                HasLegalTarget = selected.Count > 0,
                Reason = reason,
                skill = skill,
                damage = profile.damage
            };
            candidate.SetTargets(selected);
            result.Add(candidate);
        }
        return result;
    }

    static List<Shikimanager> SelectTargets(SkillData skill, List<Shikimanager> eligible)
    {
        // count：当前满足条件或需要处理的数量。
        int count = skill.TargetCount <= 1 ? 1 : Mathf.Min(skill.TargetCount, eligible.Count);
        return eligible.GetRange(0, count);
    }

    // 综合费用、技能效果和目标情况评估行动收益。
    // 涉及的调用：BattleSkillRules.GetEffectiveCost()。
    static float ScoreSkill(Shikimanager actor, SkillData skill, int skillIndex, SkillProfile profile,
        List<Shikimanager> targets, int availableFire, out string reason)
    {
        // cost：施放技能要消耗的鬼火。
        int cost = BattleSkillRules.GetEffectiveCost(skill, skillIndex);
        // score：该方案的评分，越高越优先。
        float score = skillIndex == 0 ? 12f : 20f;
        score -= cost * (availableFire <= cost ? 7f : 3f);
        // livingAllies：仍然存活的同阵营单位。
        int livingAllies = CountLiving(actor.friend);
        // livingEnemies：仍然存活的对方单位。
        int livingEnemies = CountLiving(!actor.friend);
        // i：遍历 targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < targets.Count; i++)
        {
            // target：当前操作指向的目标。
            Shikimanager target = targets[i];
            score += ScoreTarget(actor, profile, target);
            if (target != null && target.IsAlive && profile.damage >= target.HP) score += 120f;
        }
        if (targets.Count > 1 && profile.damage > 0) score += 12f * Mathf.Min(targets.Count, livingEnemies);
        if (profile.heal > 0 && livingAllies <= 2) score += 18f;
        if (profile.revive && livingAllies <= 2) score += 45f;
        reason = profile.Behavior + ", fire " + availableFire + ", allies " + livingAllies +
            ", enemies " + livingEnemies + ", cost " + cost;
        return score;
    }

    // 根据目标状态估算这次行动的价值；此处只评分，不改变生命。
    static float ScoreTarget(Shikimanager actor, SkillProfile profile, Shikimanager target)
    {
        if (target == null) return float.MinValue;
        if (!target.IsAlive) return profile.revive && target.friend == actor.friend ? 220f : float.MinValue;
        // hpRatio：当前生命占最大生命的比例。
        float hpRatio = target.maxHP <= 0 ? 1f : (float)target.HP / target.maxHP;
        // hostile：针对敌方的判断结果。
        bool hostile = target.friend != actor.friend;
        // score：该方案的评分，越高越优先。
        float score = 0f;

        if (profile.damage > 0 && hostile)
        {
            score += (1f - hpRatio) * 80f + GetTurnPriority(target) * 30f;
            if (target.Id == focusTargetId) score += 28f;
        }
        if (profile.heal > 0 && !hostile)
            score += (1f - hpRatio) * 150f - (hpRatio > 0.95f ? 100f : 0f);
        if (profile.shield > 0 && !hostile)
            score += (1f - hpRatio) * 55f + (HasBuffType(target, BuffType.Shield) ? -45f : 25f);

        // i：遍历 profile.buffs 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < profile.buffs.Count; i++)
        {
            // buff：本次处理的状态或状态配置。
            BuffData buff = profile.buffs[i];
            if (buff == null) continue;
            // alreadyApplied：目标是否已经带有该效果。
            bool alreadyApplied = HasBuff(target, buff);
            if (buff.buffType == BuffType.Stun && hostile)
                score += alreadyApplied ? -110f : 65f + GetTurnPriority(target) * 45f;
            else if (buff.isDebuff && hostile) score += alreadyApplied ? -30f : 30f;
            else if (!buff.isDebuff && !hostile) score += alreadyApplied ? -25f : 24f;
        }
        if (profile.cleanse && !hostile) score += CountBuffs(target, true) * 42f;
        if (profile.dispel && hostile) score += CountBuffs(target, false) * 38f;
        if (!Mathf.Approximately(profile.turnProgress, 0f))
        {
            // helpful：对友方有益的判断结果。
            bool helpful = (!hostile && profile.turnProgress > 0f) || (hostile && profile.turnProgress < 0f);
            score += helpful ? 28f + GetTurnPriority(target) * 25f : -45f;
        }
        return score;
    }

    static SkillProfile Analyze(SkillData skill)
    {
        // profile：供 AI 评分使用的技能效果概况。
        SkillProfile profile = new SkillProfile();
        if (skill.effects == null) return profile;
        // i：遍历 skill.effects 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < skill.effects.Count; i++)
        {
            // effect：当前要解析或记录的单项效果。
            SkillEffectData effect = skill.effects[i];
            if (effect is DamageEffectData damage)
                profile.damage += Mathf.Max(0, Mathf.RoundToInt(damage.amount * damage.multiplier));
            else if (effect is MultiHitDamageEffectData multiHit) profile.damage += multiHit.totalDamage;
            else if (effect is HealEffectData heal)
                profile.heal += Mathf.Max(0, Mathf.RoundToInt(heal.amount * heal.multiplier));
            else if (effect is ApplyBuffEffectData apply && apply.buff != null) profile.buffs.Add(apply.buff);
            else if (effect is ShieldEffectData shield) profile.shield += shield.shieldAmount;
            else if (effect is ReviveEffectData) profile.revive = true;
            else if (effect is DispelEffectData dispel)
            {
                profile.cleanse |= dispel.removeDebuffs;
                profile.dispel |= !dispel.removeDebuffs;
            }
            else if (effect is TurnProgressEffectData progress) profile.turnProgress += progress.progressDelta;
        }
        return profile;
    }

    static bool HasBuff(Shikimanager target, BuffData data)
    {
        // controller：接收本次操作的控制组件。
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return false;
        // i：遍历 controller.ActiveBuffs 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
        {
            // active：当前生效或正在使用的项。
            ActiveBuff active = controller.ActiveBuffs[i];
            if (active?.data == data || (active?.data != null && !string.IsNullOrEmpty(data.buffId) &&
                active.data.buffId == data.buffId)) return true;
        }
        return false;
    }

    static bool HasBuffType(Shikimanager target, BuffType type)
    {
        // controller：接收本次操作的控制组件。
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return false;
        // i：遍历 controller.ActiveBuffs 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
            if (controller.ActiveBuffs[i]?.data?.buffType == type) return true;
        return false;
    }

    static int CountBuffs(Shikimanager target, bool debuffs)
    {
        // controller：接收本次操作的控制组件。
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return 0;
        // count：当前满足条件或需要处理的数量。
        int count = 0;
        // i：遍历 controller.ActiveBuffs 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
            if (controller.ActiveBuffs[i]?.data != null && controller.ActiveBuffs[i].data.isDebuff == debuffs) count++;
        return count;
    }

    static int CountLiving(bool friend)
    {
        // count：当前满足条件或需要处理的数量。
        int count = 0;
        if (BattleRuntimeContext.Current == null) return count;
        // unit：当前处理的战斗单位。
        foreach (Shikimanager unit in BattleRuntimeContext.Current.Units.Values)
            if (unit != null && unit.IsAlive && unit.friend == friend) count++;
        return count;
    }

    static float GetTurnPriority(Shikimanager target)
    {
        // queue：当前操作的行动队列。
        BattleTurnQueue queue = BattleRuntimeContext.Current?.TurnQueue;
        if (queue == null) return 0f;
        // i：遍历 queue.Entries 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < queue.Entries.Count; i++)
            if (queue.Entries[i].UnitId == target.Id) return 1f / (i + 1f);
        return 0f;
    }

    static string JoinTargetNames(IReadOnlyList<Shikimanager> targets)
    {
        // names：用于拼接显示文字的名称集合。
        List<string> names = new List<string>();
        // i：遍历 targets 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = 0; i < targets.Count; i++)
            if (targets[i] != null) names.Add(targets[i].GetDisplayName());
        return string.Join(", ", names);
    }
}
