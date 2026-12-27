// 保留旧版鬼火按钮配置与可用状态，兼容已有场景引用。
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "NewFire", menuName = "YYS/Fire Data")]
public class perbtn : ScriptableObject
{
    // 兼容旧鬼火界面的按钮集合。
    public Button[] everybtns;
}

public class everyfire : MonoBehaviour
{
    // 旧界面记录的可用状态。
    public bool able;
    // 旧鬼火界面对应的单个按钮。
    public perbtn everybtn;
}
