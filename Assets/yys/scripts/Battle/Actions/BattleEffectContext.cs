// 把本次执行所需的行动者、目标和技能交给具体效果。
public sealed class BattleEffectContext
{
    // 本次操作携带的请求数据。
    public BattleSkillRequest Request { get; }
    // 本局运行时上下文。
    public BattleRuntimeContext Runtime { get; }
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager Actor { get; }
    // 当前操作指向的目标。
    public Shikimanager Target { get; }
    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    public SkillData Skill { get; }
    // 本次检查或触发的被动配置。
    public PassiveData Passive { get; }
    // 触发这次被动的原始事件，供效果选择目标和读取触发条件。
    public BattleTriggerEvent TriggerEvent { get; }

    public BattleEffectContext(
        BattleSkillRequest request,
        Shikimanager target,
        BattleRuntimeContext runtime,
        BattleTriggerEvent triggerEvent = null,
        PassiveData passive = null)
    {
        Request = request;
        Runtime = runtime;
        Actor = request == null ? null : request.actor;
        Skill = request == null ? null : request.skill;
        Target = target;
        TriggerEvent = triggerEvent;
        Passive = passive;
    }
}
