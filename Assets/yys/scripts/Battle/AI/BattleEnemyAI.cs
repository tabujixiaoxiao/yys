// 枚举可用技能和目标，比较候选分数并给出敌方行动及选择理由。
using System;
using System.Collections.Generic;
using UnityEngine;
using Yys.Battle.Core;

public enum BattleAIBehavior { Attack, Heal, Control, Support, Revive }

public sealed class BattleAIDecisionSnapshot
{
    public int ActorId { get; internal set; }
    public string SkillName { get; internal set; }
    public string TargetNames { get; internal set; }
    public BattleAIBehavior Behavior { get; internal set; }
    public float Score { get; internal set; }
    public int AvailableFire { get; internal set; }
    public string Reason { get; internal set; }
}

public sealed class BattleAICandidateScore
{
    public int SkillIndex { get; internal set; }
    public string SkillName { get; internal set; }
    public string TargetNames { get; internal set; }
    public IReadOnlyList<int> TargetIds => targetIds;
    public BattleAIBehavior Behavior { get; internal set; }
    public float Score { get; internal set; }
    public int Cost { get; internal set; }
    public bool Affordable { get; internal set; }
    public bool HasLegalTarget { get; internal set; }
    public bool Selectable => Affordable && HasLegalTarget && skill != null;
    public string Reason { get; internal set; }

    internal SkillData skill;
    internal int damage;
    internal readonly List<Shikimanager> targets = new List<Shikimanager>();
    readonly List<int> targetIds = new List<int>();

    internal void SetTargets(List<Shikimanager> selected)
    {
        targets.Clear();
        targetIds.Clear();
        if (selected == null) return;
        for (int i = 0; i < selected.Count; i++)
        {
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
        public int damage;
        public int heal;
        public int shield;
        public bool revive;
        public bool cleanse;
        public bool dispel;
        public float turnProgress;
        public readonly List<BuffData> buffs = new List<BuffData>();

        public BattleAIBehavior Behavior
        {
            get
            {
                if (revive) return BattleAIBehavior.Revive;
                if (heal > 0) return BattleAIBehavior.Heal;
                for (int i = 0; i < buffs.Count; i++)
                    if (buffs[i] != null && (buffs[i].isDebuff || buffs[i].buffType == BuffType.Stun))
                        return BattleAIBehavior.Control;
                return damage > 0 ? BattleAIBehavior.Attack : BattleAIBehavior.Support;
            }
        }
    }

    static int focusTargetId = -1;
    public static BattleAIDecisionSnapshot LastDecision { get; private set; }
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
        IReadOnlyList<BattleAICandidateScore> candidates = EvaluateActions(actor);
        BattleAICandidateScore best = null;
        int availableFire = BattleSkillRules.GetFireModel(actor)?.CurrentFire ?? 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            BattleAICandidateScore candidate = candidates[i];
            if (!candidate.Selectable || (best != null && candidate.Score <= best.Score)) continue;
            best = candidate;
        }

        if (best == null) return null;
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
        List<BattleAICandidateScore> result = new List<BattleAICandidateScore>();
        if (actor == null || !actor.IsAlive || actor.curshiki == null || actor.curshiki.shikskill == null)
            return result;

        int availableFire = BattleSkillRules.GetFireModel(actor)?.CurrentFire ?? 0;
        for (int skillIndex = 0; skillIndex < actor.curshiki.shikskill.Length; skillIndex++)
        {
            SkillData skill = actor.curshiki.shikskill[skillIndex];
            if (skill == null) continue;
            SkillProfile profile = Analyze(skill);
            bool affordable = BattleSkillRules.CanPayCost(actor, skill, skillIndex);
            List<Shikimanager> eligible = BattleSkillRules.GetEligibleTargets(actor, skill);
            eligible.Sort((left, right) =>
            {
                int comparison = ScoreTarget(actor, profile, right).CompareTo(ScoreTarget(actor, profile, left));
                return comparison != 0 ? comparison : left.Id.CompareTo(right.Id);
            });
            List<Shikimanager> selected = eligible.Count == 0 ? new List<Shikimanager>() : SelectTargets(skill, eligible);
            float score = selected.Count == 0
                ? float.MinValue
                : ScoreSkill(actor, skill, skillIndex, profile, selected, availableFire, out _);
            string reason;
            if (!affordable)
                reason = "Unaffordable, fire " + availableFire + ", cost " + BattleSkillRules.GetEffectiveCost(skill, skillIndex);
            else if (selected.Count == 0)
                reason = "No legal target";
            else
                ScoreSkill(actor, skill, skillIndex, profile, selected, availableFire, out reason);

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
        int count = skill.TargetCount <= 1 ? 1 : Mathf.Min(skill.TargetCount, eligible.Count);
        return eligible.GetRange(0, count);
    }

    // 综合费用、技能效果和目标情况评估行动收益。
    // 涉及的调用：BattleSkillRules.GetEffectiveCost()。
    static float ScoreSkill(Shikimanager actor, SkillData skill, int skillIndex, SkillProfile profile,
        List<Shikimanager> targets, int availableFire, out string reason)
    {
        int cost = BattleSkillRules.GetEffectiveCost(skill, skillIndex);
        float score = skillIndex == 0 ? 12f : 20f;
        score -= cost * (availableFire <= cost ? 7f : 3f);
        int livingAllies = CountLiving(actor.friend);
        int livingEnemies = CountLiving(!actor.friend);
        for (int i = 0; i < targets.Count; i++)
        {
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
        float hpRatio = target.maxHP <= 0 ? 1f : (float)target.HP / target.maxHP;
        bool hostile = target.friend != actor.friend;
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

        for (int i = 0; i < profile.buffs.Count; i++)
        {
            BuffData buff = profile.buffs[i];
            if (buff == null) continue;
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
            bool helpful = (!hostile && profile.turnProgress > 0f) || (hostile && profile.turnProgress < 0f);
            score += helpful ? 28f + GetTurnPriority(target) * 25f : -45f;
        }
        return score;
    }

    static SkillProfile Analyze(SkillData skill)
    {
        SkillProfile profile = new SkillProfile();
        if (skill.effects == null) return profile;
        for (int i = 0; i < skill.effects.Count; i++)
        {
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
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return false;
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
        {
            ActiveBuff active = controller.ActiveBuffs[i];
            if (active?.data == data || (active?.data != null && !string.IsNullOrEmpty(data.buffId) &&
                active.data.buffId == data.buffId)) return true;
        }
        return false;
    }

    static bool HasBuffType(Shikimanager target, BuffType type)
    {
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return false;
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
            if (controller.ActiveBuffs[i]?.data?.buffType == type) return true;
        return false;
    }

    static int CountBuffs(Shikimanager target, bool debuffs)
    {
        BuffController controller = target == null ? null : target.GetComponent<BuffController>();
        if (controller == null) return 0;
        int count = 0;
        for (int i = 0; i < controller.ActiveBuffs.Count; i++)
            if (controller.ActiveBuffs[i]?.data != null && controller.ActiveBuffs[i].data.isDebuff == debuffs) count++;
        return count;
    }

    static int CountLiving(bool friend)
    {
        int count = 0;
        if (BattleRuntimeContext.Current == null) return count;
        foreach (Shikimanager unit in BattleRuntimeContext.Current.Units.Values)
            if (unit != null && unit.IsAlive && unit.friend == friend) count++;
        return count;
    }

    static float GetTurnPriority(Shikimanager target)
    {
        BattleTurnQueue queue = BattleRuntimeContext.Current?.TurnQueue;
        if (queue == null) return 0f;
        for (int i = 0; i < queue.Entries.Count; i++)
            if (queue.Entries[i].UnitId == target.Id) return 1f / (i + 1f);
        return 0f;
    }

    static string JoinTargetNames(IReadOnlyList<Shikimanager> targets)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < targets.Count; i++)
            if (targets[i] != null) names.Add(targets[i].GetDisplayName());
        return string.Join(", ", names);
    }
}
