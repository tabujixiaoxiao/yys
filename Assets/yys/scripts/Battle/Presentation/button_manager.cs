// 根据当前行动者刷新技能按钮显示。
using UnityEngine;
using UnityEngine.UI;

public class button_manager : MonoBehaviour
{
    public Button[] btn;
    public int ind;

    void OnEnable()
    {
        BattleStateMachine.CurrentActorChanged += Refresh;
    }

    // 主要调用：BattleRuntimeContext.GetCurrentActor()。
    void Start()
    {
        Refresh(BattleStateMachine.CurrentActor ?? BattleRuntimeContext.Current?.GetCurrentActor());
    }

    void OnDisable()
    {
        BattleStateMachine.CurrentActorChanged -= Refresh;
    }

    void Refresh(Shikimanager actor)
    {
        if (actor == null || actor.curshiki == null || actor.curshiki.shikskill == null || btn == null)
        {
            return;
        }

        int count = Mathf.Min(btn.Length, actor.curshiki.shikskill.Length);
        for (int i = 0; i < count; i++)
        {
            Image image = btn[i] == null ? null : btn[i].GetComponent<Image>();
            SkillData skillData = actor.curshiki.shikskill[i];
            if (image != null)
            {
                image.sprite = skillData == null ? null : skillData.icon;
            }
        }
    }
}
