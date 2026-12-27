// 保存附着在单位身上的单个状态实例及剩余信息。
using System;

[Serializable]
public class ActiveBuff
{
    // 当前处理的配置或数据对象。
    public BuffData data;
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public Shikimanager source;
    // 当前操作指向的目标。
    public Shikimanager target;
    // 状态还能持续的回合数。
    public int remainingTurns;
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public int value;
    // 当前已叠加的层数。
    public int stackCount;
    // 本层护盾还能承受的伤害量。
    public int shieldRemaining;

    public ActiveBuff(BuffData data, Shikimanager source, Shikimanager target, int valueOverride = 0)
    {
        this.data = data;
        this.source = source;
        this.target = target;
        remainingTurns = data == null ? 0 : Math.Max(1, data.durationTurns);
        value = valueOverride > 0 ? valueOverride : (data == null ? 0 : data.value);
        stackCount = 1;
        shieldRemaining = data != null && data.buffType == BuffType.Shield ? Math.Max(0, value) : 0;
    }

    // 供界面和日志使用的名称。
    public string DisplayName => data == null ? "未知状态" : data.DisplayName;
    // 用于选择状态处理逻辑的类别。
    public BuffType BuffType => data == null ? BuffType.Speed : data.buffType;
}
