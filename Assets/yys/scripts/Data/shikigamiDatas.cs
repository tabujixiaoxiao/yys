// 保存式神模板的基础生命、速度、立绘、技能与被动。

using UnityEngine;
[CreateAssetMenu(fileName = "NewShiki", menuName = "YYS/Shiki Data")]
public class shikigamiDatas : ScriptableObject
{
    // 角色配置 ID，同配置的多个实例可以共用。
    public string shikigamiId;
    // 角色显示名称。
    public string shikigamiName;
    // 计算状态修正前的基础速度。
    public int stspeed = 10;
    // 角色生命值上限。
    public int maxHP = 150;
    // 是否为我方单位，影响选敌和鬼火归属。
    public bool friend;
    // 界面展示该配置时使用的图标。
    public Sprite icon;
    // 角色详情或战斗展示的立绘。
    public Sprite lihui;
    // 按技能槽顺序保存的技能配置。
    public SkillData[] shikskill;
    // 角色拥有的被动配置列表。
    public PassiveData[] passives;
}
