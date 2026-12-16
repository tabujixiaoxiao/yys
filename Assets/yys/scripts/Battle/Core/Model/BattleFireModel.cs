// 维护鬼火数量与回合恢复进度，并通过 Changed 事件通知显示层。
using System;

namespace Yys.Battle.Core
{
    public sealed class BattleFireModel
    {
        public event Action Changed;

        public int CurrentFire { get; private set; }
        public int MaxFire { get; }
        public int TurnProgress { get; private set; }
        public int TurnProgressMax { get; }
        public int TurnReward { get; }

        readonly int startFire;

        public BattleFireModel(int startFire = 4, int maxFire = 8, int turnProgressMax = 5, int turnReward = 3)
        {
            MaxFire = Math.Max(1, maxFire);
            this.startFire = Math.Max(0, Math.Min(MaxFire, startFire));
            TurnProgressMax = Math.Max(1, turnProgressMax);
            TurnReward = Math.Max(0, turnReward);
            Reset();
        }

        public bool CanSpend(int cost)
        {
            return cost <= 0 || CurrentFire >= cost;
        }

        // 先检查余额，再扣除鬼火；余额不足时保留原值。
        public bool TrySpend(int cost)
        {
            if (cost <= 0)
            {
                return true;
            }

            if (!CanSpend(cost))
            {
                return false;
            }

            CurrentFire -= cost;
            Changed?.Invoke();
            return true;
        }

        public int Modify(int delta)
        {
            int before = CurrentFire;
            CurrentFire = Math.Max(0, Math.Min(MaxFire, CurrentFire + delta));
            if (CurrentFire != before)
            {
                Changed?.Invoke();
            }
            return CurrentFire - before;
        }

        // 累加己方行动进度，达到阈值后恢复鬼火并限制在上限内。
        public int CompleteAllyTurn()
        {
            TurnProgress++;
            int recovered = 0;
            if (TurnProgress >= TurnProgressMax)
            {
                TurnProgress = 0;
                int before = CurrentFire;
                CurrentFire = Math.Min(MaxFire, CurrentFire + TurnReward);
                recovered = CurrentFire - before;
            }

            Changed?.Invoke();
            return recovered;
        }

        public void Reset()
        {
            CurrentFire = startFire;
            TurnProgress = 0;
            Changed?.Invoke();
        }
    }
}
