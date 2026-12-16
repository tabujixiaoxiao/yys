// 保存附着在单位身上的单个状态实例及剩余信息。
using System;

[Serializable]
public class ActiveBuff
{
    public BuffData data;
    public Shikimanager source;
    public Shikimanager target;
    public int remainingTurns;
    public int value;
    public int stackCount;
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

    public string DisplayName => data == null ? "未知状态" : data.DisplayName;
    public BuffType BuffType => data == null ? BuffType.Speed : data.buffType;
}
