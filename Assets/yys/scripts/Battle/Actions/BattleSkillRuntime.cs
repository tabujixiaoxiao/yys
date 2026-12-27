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
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager actor;
    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    public SkillData skill;
    // 技能在角色技能数组中的下标，系统效果可能用 -1 表示不占技能槽。
    public int skillIndex;
    // 请求的发起方式，系统追加行动与玩家、AI 主动用技的扣费规则不同。
    public BattleActionSource source;
    // 这一轮选出的目标列表，后续按列表逐个处理。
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

        // target：当前操作指向的目标。
        foreach (Shikimanager target in targets)
        {
            if (target != null && !this.targets.Contains(target))
            {
                this.targets.Add(target);
            }
        }
    }
}
