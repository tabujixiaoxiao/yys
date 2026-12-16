// 把本次执行所需的行动者、目标和技能交给具体效果。
public sealed class BattleEffectContext
{
    public BattleSkillRequest Request { get; }
    public BattleRuntimeContext Runtime { get; }
    public Shikimanager Actor { get; }
    public Shikimanager Target { get; }
    public SkillData Skill { get; }
    public PassiveData Passive { get; }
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
