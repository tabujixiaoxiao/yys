// 按速度和已有进度推算行动顺序，处理插队、行动完成和阵亡移除。
using System;
using System.Collections.Generic;

namespace Yys.Battle.Core
{
    public readonly struct BattleUnitSnapshot
    {
        public int UnitId { get; }
        public int Speed { get; }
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
        public int UnitId { get; }
        public float Progress { get; internal set; }

        public TurnEntry(int unitId, float progress)
        {
            UnitId = unitId;
            Progress = progress;
        }
    }

    public sealed class BattleTurnQueue
    {
        readonly List<TurnEntry> entries = new List<TurnEntry>();
        readonly Dictionary<int, BattleUnitSnapshot> units = new Dictionary<int, BattleUnitSnapshot>();
        readonly int maxEntries;
        readonly int refillThreshold;

        public event Action Changed;

        public IReadOnlyList<TurnEntry> Entries => entries;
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
            int index = entries.FindIndex(entry => entry.UnitId == unitId);
            if (index < 0)
            {
                return false;
            }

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

            foreach (BattleUnitSnapshot snapshot in snapshots)
            {
                units[snapshot.UnitId] = snapshot;
            }
        }

        void BuildFromOrigin()
        {
            entries.Clear();
            foreach (BattleUnitSnapshot unit in units.Values)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                float speed = Math.Max(1f, unit.Speed);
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
            List<TurnEntry> previous = new List<TurnEntry>(entries);
            float queueHead = previous.Count == 0 ? 0f : previous[0].Progress;
            entries.Clear();

            foreach (BattleUnitSnapshot unit in units.Values)
            {
                if (!unit.IsAlive)
                {
                    continue;
                }

                float speed = Math.Max(1f, unit.Speed);
                float firstProgress = queueHead - (1f / speed);
                for (int i = 0; i < previous.Count; i++)
                {
                    if (previous[i].UnitId == unit.UnitId)
                    {
                        firstProgress = previous[i].Progress;
                        break;
                    }
                }

                entries.Add(new TurnEntry(unit.UnitId, firstProgress));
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
            int aliveCount = 0;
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
                int progressCompare = right.Progress.CompareTo(left.Progress);
                if (progressCompare != 0)
                {
                    return progressCompare;
                }

                int leftSpeed = units.TryGetValue(left.UnitId, out BattleUnitSnapshot leftUnit) ? leftUnit.Speed : 0;
                int rightSpeed = units.TryGetValue(right.UnitId, out BattleUnitSnapshot rightUnit) ? rightUnit.Speed : 0;
                int speedCompare = rightSpeed.CompareTo(leftSpeed);
                return speedCompare != 0 ? speedCompare : left.UnitId.CompareTo(right.UnitId);
            });
        }

        bool IsAlive(int unitId)
        {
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
