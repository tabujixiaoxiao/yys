// 维护鬼火数量与回合恢复进度，并通过 Changed 事件通知显示层。
using System;

namespace Yys.Battle.Core
{
    public sealed class BattleFireModel
    {
        // 事件 Changed：鬼火或回火进度改变时通知订阅者重新读取模型。
        public event Action Changed;

        // 当前可用的鬼火点数。
        public int CurrentFire { get; private set; }
        // 鬼火能累积的上限。
        public int MaxFire { get; }
        // 本方已累计的回合数，达到 TurnProgressMax 后清零并尝试恢复鬼火。
        public int TurnProgress { get; private set; }
        // 回火前需要累计的本方回合数。
        public int TurnProgressMax { get; }
        // 进度满时计划恢复的鬼火点数。
        public int TurnReward { get; }

        // 开局或重置时持有的鬼火点数。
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
            // before：本次鬼火变化前的余额，用于判断余额是否改变或计算实际增量。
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
            // recovered：受鬼火上限限制后实际增加的点数，可能小于配置的奖励。
            int recovered = 0;
            // BattleRuntimeContext 已按行动者阵营选好资源池。默认累计本方 5 次回合进度后恢复 3 点，上限 8 点。
            // 例如当前有 7 点，本次只能补到 8 点，所以返回的 recovered 为 1，界面可以据此显示实际增量。
            if (TurnProgress >= TurnProgressMax)
            {
                TurnProgress = 0;
                // before：本次鬼火变化前的余额，用于判断余额是否改变或计算实际增量。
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
