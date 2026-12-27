// 根据当前行动者刷新技能按钮显示。
using UnityEngine;
using UnityEngine.UI;

public class button_manager : MonoBehaviour
{
    // 按技能槽排列的按钮数组。
    public Button[] btn;
    // 按钮所代表的下标。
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

        // count：当前满足条件或需要处理的数量。
        int count = Mathf.Min(btn.Length, actor.curshiki.shikskill.Length);
        // i：本轮遍历的下标。
        for (int i = 0; i < count; i++)
        {
            // image：当前操作的图片组件。
            Image image = btn[i] == null ? null : btn[i].GetComponent<Image>();
            // skillData：技能槽绑定的配置。
            SkillData skillData = actor.curshiki.shikskill[i];
            if (image != null)
            {
                image.sprite = skillData == null ? null : skillData.icon;
            }
        }
    }
}
