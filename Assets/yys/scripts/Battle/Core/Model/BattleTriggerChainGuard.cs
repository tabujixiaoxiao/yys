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
        // 本轮触发链中已经排过队的键，用于去重。
        readonly HashSet<string> scheduledKeys = new HashSet<string>();
        // 一条触发链允许处理的行动数上限。
        readonly int maxActions;
        // 允许被动嵌套的最大层数。
        readonly int maxDepth;
        // 这条链已处理的行动次数。
        int resolvedActions;

        // 这条链已处理的行动次数。
        public int ResolvedActions => resolvedActions;
        // 一条触发链允许处理的行动数上限。
        public int MaxActions => maxActions;
        // 允许被动嵌套的最大层数。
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
