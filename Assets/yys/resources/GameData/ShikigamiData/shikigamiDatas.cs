
using UnityEngine;
[CreateAssetMenu(fileName = "NewShiki", menuName = "YYS/Shiki Data")]
public class shikigamiDatas : ScriptableObject
{
    public int shikigamiId;
    public string shikigamiName;
    public int stspeed;
    public bool friend;
    public Sprite icon;
    public Sprite lihui;
    public SkillData[] shikskill;
    public float loca_turn;
}
