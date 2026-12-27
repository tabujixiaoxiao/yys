// 根据出手角色和技能选择展示时长与表现编号。
using UnityEngine;

public static class BattleSkillPresentation
{
    // 使用专属演出的角色配置编号。
    const string ShowcaseShikiId = "13";

    public static float GetDuration(BattleSkillRequest request, float defaultDuration)
    {
        if (!IsShowcaseActor(request?.actor)) return Mathf.Max(0f, defaultDuration);

        switch (request.skillIndex)
        {
            case 0: return 0.55f;
            case 1: return 1.05f;
            case 2: return 1.10f;
            default: return Mathf.Max(0f, defaultDuration);
        }
    }

    public static bool IsShowcaseActor(Shikimanager actor)
    {
        return actor?.curshiki != null && actor.curshiki.shikigamiId == ShowcaseShikiId;
    }

    public static int GetShowcaseSkillIndex(SkillData skill)
    {
        // name：用于标识或显示对象的名称。
        string name = skill?.skillName ?? string.Empty;
        if (name.EndsWith("skill1")) return 0;
        if (name.EndsWith("skill2")) return 1;
        if (name.EndsWith("skill3")) return 2;
        return -1;
    }
}
