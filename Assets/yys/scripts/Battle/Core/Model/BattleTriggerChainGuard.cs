// 限制同一反应链的重复触发、嵌套深度和可执行动作数。
using System;
using System.Collections.Generic;

namespace Yys.Battle.Core
{
    public enum TriggerScheduleResult
    {
        Accepted,
        Duplicate,
        DepthExceeded,
        ActionLimitExceeded
    }

    public sealed class BattleTriggerChainGuard
    {
        readonly HashSet<string> scheduledKeys = new HashSet<string>();
        readonly int maxActions;
        readonly int maxDepth;
        int resolvedActions;

        public int ResolvedActions => resolvedActions;
        public int MaxActions => maxActions;
        public int MaxDepth => maxDepth;

        public BattleTriggerChainGuard(int maxActions = 32, int maxDepth = 8)
        {
            this.maxActions = Math.Max(1, maxActions);
            this.maxDepth = Math.Max(1, maxDepth);
        }

        public TriggerScheduleResult TrySchedule(string key, int depth)
        {
            if (depth > maxDepth)
            {
                return TriggerScheduleResult.DepthExceeded;
            }
            if (resolvedActions >= maxActions)
            {
                return TriggerScheduleResult.ActionLimitExceeded;
            }
            return scheduledKeys.Add(key ?? string.Empty)
                ? TriggerScheduleResult.Accepted
                : TriggerScheduleResult.Duplicate;
        }

        public bool TryConsumeAction()
        {
            if (resolvedActions >= maxActions)
            {
                return false;
            }
            resolvedActions++;
            return true;
        }

        public void Reset()
        {
            scheduledKeys.Clear();
            resolvedActions = 0;
        }
    }
}
