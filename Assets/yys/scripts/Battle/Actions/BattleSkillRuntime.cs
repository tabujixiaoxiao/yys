// 定义 BattleSkillRequest，记录谁用哪个技能、来自哪种输入以及选中了谁。
using System.Collections.Generic;

public enum BattleActionSource
{
    Player,
    EnemyAI,
    System
}

public class BattleSkillRequest
{
    public Shikimanager actor;
    public SkillData skill;
    public int skillIndex;
    public BattleActionSource source;
    public readonly List<Shikimanager> targets = new List<Shikimanager>();

    public BattleSkillRequest(
        Shikimanager actor,
        SkillData skill,
        int skillIndex,
        IEnumerable<Shikimanager> targets,
        BattleActionSource source)
    {
        this.actor = actor;
        this.skill = skill;
        this.skillIndex = skillIndex;
        this.source = source;
        if (targets == null)
        {
            return;
        }

        foreach (Shikimanager target in targets)
        {
            if (target != null && !this.targets.Contains(target))
            {
                this.targets.Add(target);
            }
        }
    }
}
