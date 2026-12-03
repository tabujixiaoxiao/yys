using UnityEngine;

// Fallback for old scenes that run without BattleStateMachine.
public sealed class LegacyTurnFlow
{
    int processedTurnId = -1;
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

        Cur_Turn_Id currentTurn = whole_speed.cur_turns_ids[0];
        if (processedTurnId == currentTurn.turn_id && Mathf.Approximately(processedProgress, currentTurn.cur_percent))
        {
            return;
        }

        processedTurnId = currentTurn.turn_id;
        processedProgress = currentTurn.cur_percent;
        Shikimanager actor = whole_speed.GetCurrentActor();
        if (actor == null || !actor.IsAlive)
        {
            return;
        }

        BuffController controller = actor.GetComponent<BuffController>();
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
