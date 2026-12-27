// 保存单次结算的成败以及请求值与实际生效值。
public sealed class BattleEffectResult
{
    // 当前要解析或记录的单项效果。
    public BattleEffect Effect { get; }
    // 本次效果是否成功执行。
    public bool Succeeded { get; }
    // 结算前请求的数值。
    public int RequestedValue { get; }
    // 经过限制后实际应用的数值。
    public int AppliedValue { get; }
    // 被护盾等机制抵消的部分。
    public int AbsorbedValue { get; }
    // 用于反馈结果或失败原因的文字。
    public string Message { get; }

    public BattleEffectResult(BattleEffect effect, bool succeeded, int requestedValue = 0,
        int appliedValue = 0, int absorbedValue = 0, string message = null)
    {
        Effect = effect;
        Succeeded = succeeded;
        RequestedValue = requestedValue;
        AppliedValue = appliedValue;
        AbsorbedValue = absorbedValue;
        Message = message;
    }

    public static BattleEffectResult Failed(BattleEffect effect, string message)
    {
        return new BattleEffectResult(effect, false, message: message);
    }
}
