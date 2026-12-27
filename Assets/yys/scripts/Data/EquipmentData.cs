// 保存灵印模板的名称、图标和套装加成配置。
using UnityEngine;

[CreateAssetMenu(fileName = "NewEquipment", menuName = "YYS/Equipment Data")]
public class EquipmentData : ScriptableObject
{
    // 装备配置编号。
    public string equipmentId;
    // 供界面和日志使用的名称。
    public string displayName;
    // 用于统计套装件数的名称。
    public string setName;
    // 配置在详情页显示的说明。
    [TextArea(2, 4)] public string description;
    // 界面展示该配置时使用的图标。
    public Sprite icon;
    // 界面强调该装备的颜色。
    public Color accentColor = new Color(0.76f, 0.28f, 0.18f, 1f);
    // 凑齐两件时增加的属性类型。
    public string twoPieceStat = "hp";
    // 两件套对应的属性加成。
    public int twoPieceValue;
    // 凑齐四件时增加的属性类型。
    public string fourPieceStat = "hp";
    // 四件套对应的属性加成。
    public int fourPieceValue;
}
