using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
[CreateAssetMenu(fileName = "NewFire", menuName = "YYS/Fire Data")]
public class perbtn: ScriptableObject
{
    public Button[] everybtns;

}//火焰采用动画方式来储存动画
public class everyfire: MonoBehaviour
{
    public bool able;
    public perbtn everybtn;//存放每个鬼火是否亮以及动画
}
public class firrturn_man : MonoBehaviour
{
    public int turns;//值域为[0,5]
    public int flag;//是否进行了一个我方回合
    public int curturn;
    private GameObject[] arrobjes;
    int addcount = 0;
    public everyfire[] btns;//存放鬼火的按钮
    // Start is called before the first frame update
    void Start()
    {
        turns = 0;
        curturn = whole_speed.curturn;
        arrobjes= whole_speed.arrobjes_pub;
        addcount = 0;
    }

    // Update is called once per frame
    void Update()
    {
        curturn = whole_speed.curturn;
        Shikimanager curshiki = arrobjes[curturn].GetComponent<Shikimanager>();
        if (curshiki.friend == true)
        {
            turns++;
        }
        if (turns >= 5)
        {
            addcount += 5;
            turns %= 5;
        }
        addcount=Mathf.Max(addcount, 5);
        for(int i=0; i < addcount; i++)
        {
            btns[i].able = true;
        }
    }
}
