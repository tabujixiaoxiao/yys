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
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.CurrentUnitId, Is.EqualTo(2));
        }

        // 主要调用：BattleTurnQueue.CompleteTurn()。
        [Test]
        public void CompleteTurnRemovesOnlyActorsCurrentEntry()
        {
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = CreateQueue();
            // before：操作前保留的值。
            int before = CountEntries(queue, 2);

            Assert.That(queue.CompleteTurn(2), Is.True);
            Assert.That(CountEntries(queue, 2), Is.EqualTo(before - 1));
        }

        // 主要调用：BattleTurnQueue.RemoveUnit()。
        [Test]
        public void RemoveUnitClearsEveryFutureEntry()
        {
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.RemoveUnit(2), Is.True);
            Assert.That(CountEntries(queue, 2), Is.Zero);
            Assert.That(queue.CurrentUnitId, Is.Not.EqualTo(2));
        }

        // 主要调用：BattleTurnQueue.CompleteTurn()、BattleTurnQueue.SyncUnits()。
        [Test]
        public void SpeedSyncPreservesCurrentQueueHead()
        {
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = CreateQueue();
            queue.CompleteTurn(queue.CurrentUnitId);
            // expectedNext：完成当前回合后预期的下一位行动者。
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
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = CreateQueue();

            Assert.That(queue.AdjustProgress(1, 1f), Is.True);
            Assert.That(queue.CurrentUnitId, Is.EqualTo(1));
        }

        // 主要调用：BattleTurnQueue.Reset()。
        static BattleTurnQueue CreateQueue()
        {
            // queue：当前操作的行动队列。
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
            // count：当前满足条件或需要处理的数量。
            int count = 0;
            // i：遍历 queue.Entries 时的下标，从当前位置取出本轮要处理的元素。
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
