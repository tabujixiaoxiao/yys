// 保存单次结算的成败以及请求值与实际生效值。
public sealed class BattleEffectResult
{
    public BattleEffect Effect { get; }
    public bool Succeeded { get; }
    public int RequestedValue { get; }
    public int AppliedValue { get; }
    public int AbsorbedValue { get; }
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
