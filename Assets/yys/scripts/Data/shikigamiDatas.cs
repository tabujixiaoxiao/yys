
using UnityEngine;
[CreateAssetMenu(fileName = "NewShiki", menuName = "YYS/Shiki Data")]
public class shikigamiDatas : ScriptableObject
{
    public string shikigamiId;
    public string shikigamiName;
    public int stspeed = 10;
    public int maxHP = 150;
    public bool friend;
    public Sprite icon;
    public Sprite lihui;
    public SkillData[] shikskill;
    public PassiveData[] passives;
}
