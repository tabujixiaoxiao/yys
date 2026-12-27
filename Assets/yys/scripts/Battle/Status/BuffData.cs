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
    // 辨认同一种状态的配置 ID。
    [Header("Basic Config")]
    public string buffId;
    // 状态显示名称。
    public string buffName;
    // 用于选择状态处理逻辑的类别。
    public BuffType buffType;
    // 是否属于负面状态，会影响驱散筛选。
    public bool isDebuff;
    // 界面展示该配置时使用的图标。
    public Sprite icon;
    // 是否允许被驱散效果移除。
    public bool dispellable = true;

    // 本次操作携带的数值，含义由所属事件或配置决定。
    [Header("Effect Values")]
    public int value;
    // 施加时配置的持续回合数。
    [Min(1)] public int durationTurns = 1;
    // 同一种状态允许叠加的层数上限。
    [Min(1)] public int maxStacks = 1;
    // 重复施加时如何叠层或刷新。
    public BuffStackPolicy stackPolicy = BuffStackPolicy.RefreshDuration;

    // 供界面和日志使用的名称。
    public string DisplayName
    {
        get { return string.IsNullOrEmpty(buffName) ? name : buffName; }
    }
}
