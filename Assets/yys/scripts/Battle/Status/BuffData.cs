using UnityEngine;

// Buff 的效果类型。第一版只覆盖战斗闭环最需要的几类状态。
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
