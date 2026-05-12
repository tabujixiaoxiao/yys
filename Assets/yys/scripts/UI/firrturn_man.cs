using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "NewFire", menuName = "YYS/Fire Data")]
public class perbtn: ScriptableObject
{
    public Button[] everybtns;
}

// 火焰采用动画方式来储存动画
public class everyfire: MonoBehaviour
{
    public bool able;
    public perbtn everybtn;// 存放每个鬼火是否亮以及动画
}

// Updates the fire/turn UI that depends on the current battle actor.
public class firrturn_man : MonoBehaviour
{
    public int turns;// 值域为[0,5]
    public int flag;// 是否进行了一个我方回合
    public int curturn;
    private GameObject[] arrobjes;
    int addcount = 0;
    int lastTurn = -1;
    public everyfire[] btns;// 存放鬼火的按钮

    void Start()
    {
        turns = 0;
        curturn = whole_speed.curturn;
        arrobjes = whole_speed.arrobjes_pub;
        addcount = 0;
        lastTurn = -1;
    }

    void Update()
    {
        if (whole_speed.arrobjes_pub == null || whole_speed.arrobjes_pub.Length == 0)
        {
            return;
        }

        arrobjes = whole_speed.arrobjes_pub;
        curturn = whole_speed.curturn;
        if (curturn < 0 || curturn >= arrobjes.Length || arrobjes[curturn] == null)
        {
            return;
        }

        if (curturn == lastTurn)
        {
            UpdateFireButtons();
            return;
        }

        lastTurn = curturn;
        Shikimanager curshiki = arrobjes[curturn].GetComponent<Shikimanager>();
        if (curshiki != null && curshiki.friend == true)
        {
            turns++;
        }

        if (turns >= 5)
        {
            addcount += 5;
            turns %= 5;
        }

        addcount = Mathf.Max(addcount, 5);
        UpdateFireButtons();
    }

    void UpdateFireButtons()
    {
        if (btns == null)
        {
            return;
        }

        int showCount = Mathf.Min(addcount, btns.Length);
        for (int i = 0; i < showCount; i++)
        {
            if (btns[i] != null)
            {
                btns[i].able = true;
            }
        }
    }
}
