// 保存灵印模板的名称、图标和套装加成配置。
using UnityEngine;

[CreateAssetMenu(fileName = "NewEquipment", menuName = "YYS/Equipment Data")]
public class EquipmentData : ScriptableObject
{
    public string equipmentId;
    public string displayName;
    public string setName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public Color accentColor = new Color(0.76f, 0.28f, 0.18f, 1f);
    public string twoPieceStat = "hp";
    public int twoPieceValue;
    public string fourPieceStat = "hp";
    public int fourPieceValue;
}
