// 为未运行新状态机的场景保留旧回合推进逻辑。
using UnityEngine;

public sealed class LegacyTurnFlow
{
    // 旧流程上次处理的行动编号。
    int processedTurnId = -1;
    // 旧流程记住的上次行动进度。
    float processedProgress = float.NaN;

    public void Tick()
    {
        if (skills_active.battleEnded)
        {
            return;
        }

        if (skills_active.nowactskill)
        {
            whole_speed.CompleteTurn(skills_active.completedActorId);
            skills_active.nowactskill = false;
            skills_active.completedActorId = -1;
            processedTurnId = -1;
            processedProgress = float.NaN;
            return;
        }

        if (whole_speed.cur_turns_ids.Count == 0)
        {
            return;
        }

        // currentTurn：当前轮到的排期。
        Cur_Turn_Id currentTurn = whole_speed.cur_turns_ids[0];
        if (processedTurnId == currentTurn.turn_id && Mathf.Approximately(processedProgress, currentTurn.cur_percent))
        {
            return;
        }

        processedTurnId = currentTurn.turn_id;
        processedProgress = currentTurn.cur_percent;
        // actor：本次行动的发起角色，用来确定技能归属和所属阵营。
        Shikimanager actor = whole_speed.GetCurrentActor();
        if (actor == null || !actor.IsAlive)
        {
            return;
        }

        // controller：接收本次操作的控制组件。
        BuffController controller = actor.GetComponent<BuffController>();
        // canAct：控制状态处理后角色是否还能行动。
        bool canAct = controller == null || controller.HandleTurnStart();
        if (actor.IsAlive && !canAct)
        {
            skills_active.statusText = actor.GetDisplayName() + " 被控制，跳过行动";
            skills_active.completedActorId = actor.Id;
            firrturn_man.NotifyActionCompleted(actor);
            skills_active.nowactskill = true;
        }
    }
}
