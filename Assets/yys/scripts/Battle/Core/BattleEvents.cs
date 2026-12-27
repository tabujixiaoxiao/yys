// 定义事件载荷，包括回合开始、伤害前后和单位死亡等信息。
public sealed class BeforeDamageEvent
{
    // 当前要解析或记录的单项效果。
    public DamageBattleEffect Effect { get; }
    // 监听者修改之前的原始数值。
    public int OriginalValue { get; }
    // 本次操作携带的数值，含义由所属事件或配置决定。
    public int Value { get; set; }
    // 监听者是否已取消本次效果。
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
    // 当前要解析或记录的单项效果。
    public DamageBattleEffect Effect { get; }
    // 伤害管线最初收到的数值。
    public int RequestedDamage { get; }
    // 最终结算的伤害量。
    public int FinalDamage { get; }
    // 这次伤害由护盾承受的部分。
    public int ShieldAbsorbed { get; }
    // 结算前的生命值。
    public int HpBefore { get; }
    // 结算后的生命值。
    public int HpAfter { get; }
    // 这次伤害是否让存活目标倒下。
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
    // 当前要解析或记录的单项效果。
    public HealBattleEffect Effect { get; }
    // 原计划恢复的生命值。
    public int RequestedHeal { get; }
    // 扣除溢出部分后实际恢复的生命值。
    public int ActualHeal { get; }
    // 结算前的生命值。
    public int HpBefore { get; }
    // 结算后的生命值。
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
    // 当前要解析或记录的单项效果。
    public BattleEffect Effect { get; }
    // 实际发生变化的条目数。
    public int ChangedCount { get; }

    public BuffChangedEvent(BattleEffect effect, int changedCount)
    {
        Effect = effect;
        ChangedCount = changedCount;
    }
}

public sealed class TurnProgressChangedEvent
{
    // 当前要解析或记录的单项效果。
    public TurnProgressBattleEffect Effect { get; }
    // 本次效果是否实际改变了目标状态。
    public bool Changed { get; }

    public TurnProgressChangedEvent(TurnProgressBattleEffect effect, bool changed)
    {
        Effect = effect;
        Changed = changed;
    }
}

public sealed class FireChangedEvent
{
    // 当前要解析或记录的单项效果。
    public ModifyFireBattleEffect Effect { get; }
    // 操作前保留的值。
    public int Before { get; }
    // 操作完成后得到的值。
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
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager Actor { get; }
    // 当前或记录发生时的回合编号。
    public int TurnNumber { get; }
    // 控制状态处理后角色是否还能行动。
    public bool CanAct { get; set; } = true;

    public TurnStartEvent(Shikimanager actor, int turnNumber)
    {
        Actor = actor;
        TurnNumber = turnNumber;
    }
}

public sealed class TurnEndEvent
{
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager Actor { get; }
    // 当前或记录发生时的回合编号。
    public int TurnNumber { get; }

    public TurnEndEvent(Shikimanager actor, int turnNumber)
    {
        Actor = actor;
        TurnNumber = turnNumber;
    }
}

public sealed class SkillUsedEvent
{
    // 本次行动的发起角色，用来确定技能归属和所属阵营。
    public Shikimanager Actor { get; }
    // 请求里的首个目标，多目标技能仍可能影响其他人。
    public Shikimanager PrimaryTarget { get; }
    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    public SkillData Skill { get; }
    // 发起操作的来源类别。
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
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public Shikimanager Source { get; }
    // 当前操作指向的目标。
    public Shikimanager Target { get; }
    // 本次处理的状态或状态配置。
    public BuffData Buff { get; }
    // 本次是否刷新了已有状态。
    public bool Refreshed { get; }
    // 当前已叠加的层数。
    public int StackCount { get; }
    // 本次操作携带的数值，含义由所属事件或配置决定。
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
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public Shikimanager Source { get; }
    // 当前操作指向的目标。
    public Shikimanager Target { get; }
    // 本次处理的状态或状态配置。
    public BuffData Buff { get; }
    // 本次判断的依据或失败原因。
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
    // 操作或效果的来源，用于追踪谁发起了本次处理。
    public Shikimanager Source { get; }
    // 当前处理的战斗单位。
    public Shikimanager Unit { get; }
    // 本次使用的技能配置，决定消耗、目标和要执行的效果。
    public SkillData Skill { get; }
    // 最终结算的伤害量。
    public int FinalDamage { get; }

    public UnitDeathEvent(Shikimanager source, Shikimanager unit, SkillData skill, int finalDamage)
    {
        Source = source;
        Unit = unit;
        Skill = skill;
        FinalDamage = finalDamage;
    }
}
