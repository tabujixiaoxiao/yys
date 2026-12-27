// 根据当前行动者刷新角色立绘。
using UnityEngine;
using UnityEngine.UI;

public class lihui_manager : MonoBehaviour
{
    // 绑定点击行为的按钮。
    public Button btn;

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
        if (actor == null || actor.curshiki == null || btn == null)
        {
            return;
        }

        // image：当前操作的图片组件。
        Image image = btn.GetComponent<Image>();
        if (image != null)
        {
            image.sprite = actor.curshiki.lihui;
        }
    }
}
