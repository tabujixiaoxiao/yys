// 订阅行动队列的变更通知，将单位编号转换为界面中的出手顺序。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yys.Battle.Core;

public class ui_turns_manag : MonoBehaviour
{
    public Button[] btns;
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

        BattleTurnQueue queue = boundContext?.TurnQueue;
        int showCount = queue == null ? 0 : Mathf.Min(btns.Length, queue.Entries.Count);

        for (int i = 0; i < showCount; i++)
        {
            Image curimage = btns[i] == null ? null : btns[i].GetComponent<Image>();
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
        for (int i = showCount; i < btns.Length; i++)
        {
            Image curimage = btns[i] == null ? null : btns[i].GetComponent<Image>();
            if (curimage != null)
            {
                curimage.sprite = null;
            }
        }
    }
}
