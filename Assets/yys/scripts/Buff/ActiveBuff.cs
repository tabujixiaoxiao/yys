using System;

// BuffData 是配置资产，ActiveBuff 是战斗中真正挂在单位身上的运行时状态。
[Serializable]
public class ActiveBuff
{
    public BuffData data;
    public Shikimanager source;
    public Shikimanager target;
    public int remainingTurns;
    public int value;

    public ActiveBuff(BuffData data, Shikimanager source, Shikimanager target)
    {
        this.data = data;
        this.source = source;
        this.target = target;
        remainingTurns = data == null ? 0 : data.durationTurns;
        value = data == null ? 0 : data.value;
    }

    public string DisplayName
    {
        get { return data == null ? "未知状态" : data.DisplayName; }
    }

    public BuffType BuffType
    {
        get { return data == null ? BuffType.Speed : data.buffType; }
    }
}
