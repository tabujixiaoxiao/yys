using UnityEngine;


public enum TargetType
{
    EnemySingle,
    AllySingle,
    Self,
    Frinedsingle,
    zero
}//作用对象群体
[CreateAssetMenu(fileName = "NewSkill", menuName = "YYS/Skill Data")]
public class SkillData : ScriptableObject
{   
    public string skillId;
    public string skillName;
    public Sprite icon;
    public int counts;//作用对象个数
    public int cost;//消耗鬼火;
    public TargetType targetType;
    public string range;
    [Header("效果参数")]
    public int damage;
    public int heal;
    [Range(0f, 1f)] public float pullBarPercent;
    [Range(0f, 1f)] public float pushBarPercent;
    public int speedBuffValue;
    
}