// 定义事件载荷，包括回合开始、伤害前后和单位死亡等信息。
public sealed class BeforeDamageEvent
{
    public DamageBattleEffect Effect { get; }
    public int OriginalValue { get; }
    public int Value { get; set; }
    public bool Cancelled { get; set; }

    public BeforeDamageEvent(DamageBattleEffect effect, int value)
    {
        Effect = effect;
        OriginalValue = value;
        Value = value;
    }
}

public sealed class AfterDamageEvent
{
    public DamageBattleEffect Effect { get; }
    public int RequestedDamage { get; }
    public int FinalDamage { get; }
    public int ShieldAbsorbed { get; }
    public int HpBefore { get; }
    public int HpAfter { get; }
    public bool WasDefeated { get; }

    public AfterDamageEvent(DamageBattleEffect effect, int requestedDamage, int finalDamage,
        int shieldAbsorbed, int hpBefore, int hpAfter, bool wasDefeated)
    {
        Effect = effect;
        RequestedDamage = requestedDamage;
        FinalDamage = finalDamage;
        ShieldAbsorbed = shieldAbsorbed;
        HpBefore = hpBefore;
        HpAfter = hpAfter;
        WasDefeated = wasDefeated;
    }
}

public sealed class AfterHealEvent
{
    public HealBattleEffect Effect { get; }
    public int RequestedHeal { get; }
    public int ActualHeal { get; }
    public int HpBefore { get; }
    public int HpAfter { get; }

    public AfterHealEvent(HealBattleEffect effect, int requestedHeal, int actualHeal, int hpBefore, int hpAfter)
    {
        Effect = effect;
        RequestedHeal = requestedHeal;
        ActualHeal = actualHeal;
        HpBefore = hpBefore;
        HpAfter = hpAfter;
    }
}

public sealed class BuffChangedEvent
{
    public BattleEffect Effect { get; }
    public int ChangedCount { get; }

    public BuffChangedEvent(BattleEffect effect, int changedCount)
    {
        Effect = effect;
        ChangedCount = changedCount;
    }
}

public sealed class TurnProgressChangedEvent
{
    public TurnProgressBattleEffect Effect { get; }
    public bool Changed { get; }

    public TurnProgressChangedEvent(TurnProgressBattleEffect effect, bool changed)
    {
        Effect = effect;
        Changed = changed;
    }
}

public sealed class FireChangedEvent
{
    public ModifyFireBattleEffect Effect { get; }
    public int Before { get; }
    public int After { get; }

    public FireChangedEvent(ModifyFireBattleEffect effect, int before, int after)
    {
        Effect = effect;
        Before = before;
        After = after;
    }
}

public sealed class TurnStartEvent
{
    public Shikimanager Actor { get; }
    public int TurnNumber { get; }
    public bool CanAct { get; set; } = true;

    public TurnStartEvent(Shikimanager actor, int turnNumber)
    {
        Actor = actor;
        TurnNumber = turnNumber;
    }
}

public sealed class TurnEndEvent
{
    public Shikimanager Actor { get; }
    public int TurnNumber { get; }

    public TurnEndEvent(Shikimanager actor, int turnNumber)
    {
        Actor = actor;
        TurnNumber = turnNumber;
    }
}

public sealed class SkillUsedEvent
{
    public Shikimanager Actor { get; }
    public Shikimanager PrimaryTarget { get; }
    public SkillData Skill { get; }
    public BattleActionSource ActionSource { get; }

    public SkillUsedEvent(Shikimanager actor, Shikimanager primaryTarget, SkillData skill,
        BattleActionSource actionSource)
    {
        Actor = actor;
        PrimaryTarget = primaryTarget;
        Skill = skill;
        ActionSource = actionSource;
    }
}

public sealed class BuffAddedEvent
{
    public Shikimanager Source { get; }
    public Shikimanager Target { get; }
    public BuffData Buff { get; }
    public bool Refreshed { get; }
    public int StackCount { get; }
    public int Value { get; }

    public BuffAddedEvent(Shikimanager source, Shikimanager target, BuffData buff,
        bool refreshed, int stackCount, int value)
    {
        Source = source;
        Target = target;
        Buff = buff;
        Refreshed = refreshed;
        StackCount = stackCount;
        Value = value;
    }
}

public sealed class BuffRemovedEvent
{
    public Shikimanager Source { get; }
    public Shikimanager Target { get; }
    public BuffData Buff { get; }
    public string Reason { get; }

    public BuffRemovedEvent(Shikimanager source, Shikimanager target, BuffData buff, string reason)
    {
        Source = source;
        Target = target;
        Buff = buff;
        Reason = reason ?? string.Empty;
    }
}

public sealed class UnitDeathEvent
{
    public Shikimanager Source { get; }
    public Shikimanager Unit { get; }
    public SkillData Skill { get; }
    public int FinalDamage { get; }

    public UnitDeathEvent(Shikimanager source, Shikimanager unit, SkillData skill, int finalDamage)
    {
        Source = source;
        Unit = unit;
        Skill = skill;
        FinalDamage = finalDamage;
    }
}
