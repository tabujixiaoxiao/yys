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
