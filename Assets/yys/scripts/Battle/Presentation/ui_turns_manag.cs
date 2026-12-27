// 订阅行动队列的变更通知，将单位编号转换为界面中的出手顺序。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yys.Battle.Core;

public class ui_turns_manag : MonoBehaviour
{
    // 按界面顺序保存的按钮集合。
    public Button[] btns;
    // 当前已订阅的战斗上下文，换局时据此解绑。
    BattleRuntimeContext boundContext;

    void OnEnable()
    {
        BattleRuntimeContext.CurrentChanged += BindContext;
        BindContext(BattleRuntimeContext.Current);
    }

    void Start()
    {
        Refresh();
    }

    void OnDisable()
    {
        BattleRuntimeContext.CurrentChanged -= BindContext;
        if (boundContext != null)
        {
            boundContext.TurnQueue.Changed -= Refresh;
        }
    }

    // 将行动条界面绑定到本局队列，队列变化时再刷新。
    void BindContext(BattleRuntimeContext context)
    {
        if (boundContext != null)
        {
            boundContext.TurnQueue.Changed -= Refresh;
        }

        boundContext = context;
        if (boundContext != null)
        {
            boundContext.TurnQueue.Changed += Refresh;
        }

        Refresh();
    }

    // 主要调用：BattleRuntimeContext.GetUnit()。
    void Refresh()
    {
        if (btns == null)
        {
            return;
        }

        // queue：当前操作的行动队列。
        BattleTurnQueue queue = boundContext?.TurnQueue;
        // showCount：界面这次实际展示的项目数。
        int showCount = queue == null ? 0 : Mathf.Min(btns.Length, queue.Entries.Count);

        // i：本轮遍历的下标。
        for (int i = 0; i < showCount; i++)
        {
            // curimage：正在显示的图片组件。
            Image curimage = btns[i] == null ? null : btns[i].GetComponent<Image>();
            // shikiManager：场景中管理该角色的组件。
            Shikimanager shikiManager = boundContext.GetUnit(queue.Entries[i].UnitId);
            if (curimage == null || shikiManager == null ||
                !shikiManager.IsAlive ||
                shikiManager.curshiki == null)
            {
                if (curimage != null)
                {
                    curimage.sprite = null;
                }
                continue;
            }

            curimage.sprite = shikiManager.curshiki.icon;
        }
        // i：遍历 btns 时的下标，从当前位置取出本轮要处理的元素。
        for (int i = showCount; i < btns.Length; i++)
        {
            // curimage：正在显示的图片组件。
            Image curimage = btns[i] == null ? null : btns[i].GetComponent<Image>();
            if (curimage != null)
            {
                curimage.sprite = null;
            }
        }
    }
}
