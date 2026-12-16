// 验证行动先后、进度调整、阵亡移除和队首保持。
using System.Collections.Generic;
using NUnit.Framework;
using Yys.Battle.Core;

namespace Yys.Battle.Core.Tests
{
    public class BattleTurnQueueTests
    {
        [Test]
        public void FasterUnitActsFirst()
        {
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.CurrentUnitId, Is.EqualTo(2));
        }

        // 主要调用：BattleTurnQueue.CompleteTurn()。
        [Test]
        public void CompleteTurnRemovesOnlyActorsCurrentEntry()
        {
            BattleTurnQueue queue = CreateQueue();
            int before = CountEntries(queue, 2);

            Assert.That(queue.CompleteTurn(2), Is.True);
            Assert.That(CountEntries(queue, 2), Is.EqualTo(before - 1));
        }

        // 主要调用：BattleTurnQueue.RemoveUnit()。
        [Test]
        public void RemoveUnitClearsEveryFutureEntry()
        {
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.RemoveUnit(2), Is.True);
            Assert.That(CountEntries(queue, 2), Is.Zero);
            Assert.That(queue.CurrentUnitId, Is.Not.EqualTo(2));
        }

        // 主要调用：BattleTurnQueue.CompleteTurn()、BattleTurnQueue.SyncUnits()。
        [Test]
        public void SpeedSyncPreservesCurrentQueueHead()
        {
            BattleTurnQueue queue = CreateQueue();
            queue.CompleteTurn(queue.CurrentUnitId);
            int expectedNext = queue.CurrentUnitId;

            queue.SyncUnits(new[]
            {
                new BattleUnitSnapshot(1, 40, true),
                new BattleUnitSnapshot(2, 20, true),
                new BattleUnitSnapshot(3, 15, true)
            }, true);

            Assert.That(queue.CurrentUnitId, Is.EqualTo(expectedNext));
        }

        // 主要调用：BattleTurnQueue.AdjustProgress()。
        [Test]
        public void AdjustProgressCanMoveUnitForward()
        {
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.AdjustProgress(1, 1f), Is.True);
            Assert.That(queue.CurrentUnitId, Is.EqualTo(1));
        }

        // 主要调用：BattleTurnQueue.Reset()。
        static BattleTurnQueue CreateQueue()
        {
            BattleTurnQueue queue = new BattleTurnQueue();
            queue.Reset(new[]
            {
                new BattleUnitSnapshot(1, 10, true),
                new BattleUnitSnapshot(2, 20, true),
                new BattleUnitSnapshot(3, 15, true)
            });
            return queue;
        }

        static int CountEntries(BattleTurnQueue queue, int unitId)
        {
            int count = 0;
            for (int i = 0; i < queue.Entries.Count; i++)
            {
                if (queue.Entries[i].UnitId == unitId)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
