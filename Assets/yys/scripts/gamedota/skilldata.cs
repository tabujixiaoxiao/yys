using UnityEngine;


public enum TargetType
{
    EnemySingle,
    AllySingle,
    Self
}
[CreateAssetMenu(fileName = "NewSkill", menuName = "YYS/Skill Data")]
public class SkillData : ScriptableObject
{
    public string skillId;
    public string skillName;
    public Sprite icon;

    public TargetType targetType;

    [Header("效果参数")]
    public int damage;
    public int heal;
    [Range(0f, 1f)] public float pullBarPercent;
    [Range(0f, 1f)] public float pushBarPercent;
    public int speedBuffValue;
}