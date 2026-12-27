// 按速度和已有进度推算行动顺序，处理插队、行动完成和阵亡移除。
using System;
using System.Collections.Generic;

namespace Yys.Battle.Core
{
    public readonly struct BattleUnitSnapshot
    {
        // 本局用于查找单位的 ID。
        public int UnitId { get; }
        // 决定行动间隔的速度。
        public int Speed { get; }
        // 该单位是否仍然存活。
        public bool IsAlive { get; }

        public BattleUnitSnapshot(int unitId, int speed, bool isAlive)
        {
            UnitId = unitId;
            Speed = Math.Max(1, speed);
            IsAlive = isAlive;
        }
    }

    public sealed class TurnEntry
    {
        // 本局用于查找单位的 ID。
        public int UnitId { get; }
        // 当前进度值。
        public float Progress { get; internal set; }

        public TurnEntry(int unitId, float progress)
        {
            UnitId = unitId;
            Progress = progress;
        }
    }

    public sealed class BattleTurnQueue
    {
        // 已经排好顺序的未来行动，同一角色能占多项，队首先行动。
        readonly List<TurnEntry> entries = new List<TurnEntry>();
        // 按单位编号保存的快照，排序只需要速度和存活信息，不必直接读取场景组件。
        readonly Dictionary<int, BattleUnitSnapshot> units = new Dictionary<int, BattleUnitSnapshot>();
        // 队列允许保留的最大排期数。
        readonly int maxEntries;
        // 剩余排期不足时触发补充的阈值。
        readonly int refillThreshold;

        // 事件 Changed：排期变化时通知行动条界面和兼容层重新同步。
        public event Action Changed;

        // 当前保存的条目列表。
        public IReadOnlyList<TurnEntry> Entries => entries;
        // 队首即将行动的单位 ID。
        public int CurrentUnitId => entries.Count == 0 ? -1 : entries[0].UnitId;

        public BattleTurnQueue(int maxEntries = 80, int refillThreshold = 12)
        {
            this.maxEntries = Math.Max(1, maxEntries);
            this.refillThreshold = Math.Max(1, refillThreshold);
        }

        public void Reset(IEnumerable<BattleUnitSnapshot> snapshots)
        {
            ReplaceUnits(snapshots);
            BuildFromOrigin();
            NotifyChanged();
        }

        // 根据最新的存活单位和速度同步队列，按参数决定是否保留已有进度。
        public void SyncUnits(IEnumerable<BattleUnitSnapshot> snapshots, bool preserveProgress)
        {
            ReplaceUnits(snapshots);
            entries.RemoveAll(entry => !IsAlive(entry.UnitId));
            if (preserveProgress && entries.Count > 0)
            {
                RebuildPreservingProgress();
            }
            else
            {
                BuildFromOrigin();
            }

            NotifyChanged();
        }

        // 仅消费本次行动对应的条目，保留该单位未来的出手机会。
        public bool CompleteTurn(int unitId)
        {
            // index：要操作的那次排期的位置，FindIndex 返回 -1 代表队列中找不到该单位。
            int index = unitId < 0 ? 0 : entries.FindIndex(entry => entry.UnitId == unitId);
            if (index < 0 || index >= entries.Count)
            {
                return false;
            }

            entries.RemoveAt(index);
            EnsureQueueReady();
            SortEntries();
            TrimEntries();
            NotifyChanged();
            return true;
        }

        // 清除该单位的全部后续出手条目，用于阵亡离场。
        public bool RemoveUnit(int unitId)
        {
            // removed：本次移除的内容或数量。
            int removed = entries.RemoveAll(entry => entry.UnitId == unitId);
            units.Remove(unitId);
            if (removed <= 0)
            {
                return false;
            }

            EnsureQueueReady();
            SortEntries();
            TrimEntries();
            NotifyChanged();
            return true;
        }

        public bool AdjustProgress(int unitId, float delta)
        {
            // index：要操作的那次排期的位置，FindIndex 返回 -1 代表队列中找不到该单位。
            int index = entries.FindIndex(entry => entry.UnitId == unitId);
            if (index < 0)
            {
                return false;
            }

            // queueHead：以队首进度作为调整其他排期的参照点。
            float queueHead = entries.Count == 0 ? 0f : entries[0].Progress;
            entries[index].Progress = Math.Max(-999f, Math.Min(queueHead + 1f, entries[index].Progress + delta));
            SortEntries();
            NotifyChanged();
            return true;
        }

        void ReplaceUnits(IEnumerable<BattleUnitSnapshot> snapshots)
        {
            units.Clear();
            if (snapshots == null)
            {
                return;
            }

            // snapshot：当前时刻复制出的数据，后续遍历以此为准。
            foreach (BattleUnitSnapshot snapshot in snapshots)
            {
                units[snapshot.UnitId] = snapshot;
            }
        }

        void BuildFromOrigin()
        {
            entries.Clear();
            // unit：当前处理的战斗单位。
            foreach (BattleUnitSnapshot unit in units.Values)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                // speed：决定行动间隔的速度。
                float speed = Math.Max(1f, unit.Speed);
                // 每个单位先生成多次未来行动。Progress 用负值表示排期，数值越大越靠前。例如速度 200 的前两次是 -0.005 和 -0.01，速度 100 的第一次是 -0.01。
                // 所有单位一起排序，同进度先比较速度，再按单位 ID 从小到大排。最后只保留队列容量允许的近期行动。
                // turnIndex：同一单位未来第几次行动。
                for (int turnIndex = 1; turnIndex <= maxEntries; turnIndex++)
                {
                    entries.Add(new TurnEntry(unit.UnitId, -(turnIndex / speed)));
                }
            }

            SortEntries();
            TrimEntries();
        }

        void RebuildPreservingProgress()
        {
            // previous：修改之前保留的数据。
            List<TurnEntry> previous = new List<TurnEntry>(entries);
            // queueHead：以队首进度作为调整其他排期的参照点。
            float queueHead = previous.Count == 0 ? 0f : previous[0].Progress;
            entries.Clear();

            // unit：当前处理的战斗单位。
            foreach (BattleUnitSnapshot unit in units.Values)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                // speed：决定行动间隔的速度。
                float speed = Math.Max(1f, unit.Speed);
                // 速度变化后先找这个单位在旧队列里最近的一次行动。找到就保留原进度，只让新速度影响后面的间隔。
                // 下面的初始值给旧队列里找不到的单位使用，让它从当前队首往后等待一个行动间隔。
                // firstProgress：该单位距离最近的一次出手排期。
                float firstProgress = queueHead - (1f / speed);
                // i：遍历 previous 时的下标，从当前位置取出本轮要处理的元素。
                for (int i = 0; i < previous.Count; i++)
                {
                    if (previous[i].UnitId == unit.UnitId)
                    {
                        firstProgress = previous[i].Progress;
                        break;
                    }
                }

                entries.Add(new TurnEntry(unit.UnitId, firstProgress));
                // turnIndex：同一单位未来第几次行动。
                for (int turnIndex = 1; turnIndex < maxEntries; turnIndex++)
                {
                    entries.Add(new TurnEntry(unit.UnitId, firstProgress - (turnIndex / speed)));
                }
            }

            SortEntries();
            TrimEntries();
        }

        void EnsureQueueReady()
        {
            // aliveCount：当前仍然存活的单位数。
            int aliveCount = 0;
            // unit：当前处理的战斗单位。
            foreach (BattleUnitSnapshot unit in units.Values)
            {
                if (unit.IsAlive)
                {
                    aliveCount++;
                }
            }

            if (aliveCount == 0)
            {
                entries.Clear();
                return;
            }

            if (entries.Count < Math.Min(refillThreshold, aliveCount))
            {
                if (entries.Count == 0)
                {
                    BuildFromOrigin();
                }
                else
                {
                    RebuildPreservingProgress();
                }
            }
        }

        void SortEntries()
        {
            entries.Sort((left, right) =>
            {
                // progressCompare：先比较行动进度得到的排序结果。
                int progressCompare = right.Progress.CompareTo(left.Progress);
                if (progressCompare != 0)
                {
                    return progressCompare;
                }

                // leftSpeed：左侧单位的速度。
                // leftUnit：排序时查到的左侧单位信息。
                int leftSpeed = units.TryGetValue(left.UnitId, out BattleUnitSnapshot leftUnit) ? leftUnit.Speed : 0;
                // rightSpeed：右侧单位的速度。
                // rightUnit：排序时查到的右侧单位信息。
                int rightSpeed = units.TryGetValue(right.UnitId, out BattleUnitSnapshot rightUnit) ? rightUnit.Speed : 0;
                // speedCompare：进度相同时再比较双方速度。
                int speedCompare = rightSpeed.CompareTo(leftSpeed);
                return speedCompare != 0 ? speedCompare : left.UnitId.CompareTo(right.UnitId);
            });
        }

        bool IsAlive(int unitId)
        {
            // unit：当前处理的战斗单位。
            return units.TryGetValue(unitId, out BattleUnitSnapshot unit) && unit.IsAlive;
        }

        void TrimEntries()
        {
            if (entries.Count > maxEntries)
            {
                entries.RemoveRange(maxEntries, entries.Count - maxEntries);
            }
        }

        void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
