// 保留旧版鬼火按钮配置与可用状态，兼容已有场景引用。
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "NewFire", menuName = "YYS/Fire Data")]
public class perbtn : ScriptableObject
{
    public Button[] everybtns;
}

public class everyfire : MonoBehaviour
{
    public bool able;
    public perbtn everybtn;
}
