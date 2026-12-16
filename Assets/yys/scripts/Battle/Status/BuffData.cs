// 定义状态类型和配置字段，供运行时状态实例引用。
using UnityEngine;

public enum BuffType
{
    Speed,
    DamageOverTime,
    HealOverTime,
    Stun,
    SpeedUp,
    SpeedDown,
    Shield
}

public enum BuffStackPolicy
{
    RefreshDuration,
    AddStacks,
    Replace
}

[CreateAssetMenu(fileName = "NewBuff", menuName = "YYS/Buff Data")]
public class BuffData : ScriptableObject
{
    [Header("Basic Config")]
    public string buffId;
    public string buffName;
    public BuffType buffType;
    public bool isDebuff;
    public Sprite icon;
    public bool dispellable = true;

    [Header("Effect Values")]
    public int value;
    [Min(1)] public int durationTurns = 1;
    [Min(1)] public int maxStacks = 1;
    public BuffStackPolicy stackPolicy = BuffStackPolicy.RefreshDuration;

    public string DisplayName
    {
        get { return string.IsNullOrEmpty(buffName) ? name : buffName; }
    }
}
