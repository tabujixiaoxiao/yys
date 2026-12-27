// 验证鬼火边界、队列移除和被动反应链限制。
using NUnit.Framework;
using Yys.Battle.Core;

namespace Yys.Battle.Core.Tests
{
    public class BattleCoreTests
    {
        // 主要调用：BattleFireModel.TrySpend()、BattleFireModel.CompleteAllyTurn()。
        [Test]
        public void FireModel_SpendsAndRecoversWithinBounds()
        {
            // fire：当前使用的鬼火模型。
            BattleFireModel fire = new BattleFireModel();
            Assert.AreEqual(4, fire.CurrentFire);
            Assert.IsTrue(fire.TrySpend(3));
            Assert.IsFalse(fire.TrySpend(2));
            // i：本轮遍历的下标。
            for (int i = 0; i < 5; i++) fire.CompleteAllyTurn();
            Assert.AreEqual(4, fire.CurrentFire);
            Assert.AreEqual(0, fire.TurnProgress);
        }

        // 主要调用：BattleFireModel.Modify()。
        [Test]
        public void FireModel_ModifyClampsToZeroAndMaximum()
        {
            // fire：当前使用的鬼火模型。
            BattleFireModel fire = new BattleFireModel();
            Assert.AreEqual(-4, fire.Modify(-99));
            Assert.AreEqual(0, fire.CurrentFire);
            Assert.AreEqual(8, fire.Modify(99));
            Assert.AreEqual(8, fire.CurrentFire);
        }

        // 主要调用：BattleTurnQueue.Reset()、BattleTurnQueue.CompleteTurn()。
        [Test]
        public void TurnQueue_CompleteTurnRemovesExactlyOneEntry()
        {
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = new BattleTurnQueue(20, 4);
            queue.Reset(new[]
            {
                new BattleUnitSnapshot(1, 20, true),
                new BattleUnitSnapshot(2, 10, true)
            });
            // actor：测试开始时队首的单位 ID，用来核对只消耗一次排期。
            int actor = queue.CurrentUnitId;
            // before：操作前保留的值。
            int before = Count(queue, actor);
            Assert.IsTrue(queue.CompleteTurn(actor));
            Assert.AreEqual(before - 1, Count(queue, actor));
        }

        // 主要调用：BattleTurnQueue.Reset()、BattleTurnQueue.RemoveUnit()。
        [Test]
        public void TurnQueue_RemovesDefeatedUnitFromAllFutureEntries()
        {
            // queue：当前操作的行动队列。
            BattleTurnQueue queue = new BattleTurnQueue(20, 4);
            queue.Reset(new[]
            {
                new BattleUnitSnapshot(1, 20, true),
                new BattleUnitSnapshot(2, 10, true)
            });
            Assert.IsTrue(queue.RemoveUnit(1));
            Assert.AreEqual(0, Count(queue, 1));
        }

        // 主要调用：BattleTriggerChainGuard.TrySchedule()、BattleTriggerChainGuard.TryConsumeAction()。
        [Test]
        public void TriggerGuard_RejectsDuplicatesDepthAndOverflow()
        {
            // guard：测试中限制重复触发和嵌套深度的对象。
            BattleTriggerChainGuard guard = new BattleTriggerChainGuard(2, 2);
            Assert.AreEqual(TriggerScheduleResult.Accepted, guard.TrySchedule("unit:passive", 1));
            Assert.AreEqual(TriggerScheduleResult.Duplicate, guard.TrySchedule("unit:passive", 1));
            Assert.AreEqual(TriggerScheduleResult.DepthExceeded, guard.TrySchedule("other", 3));
            Assert.IsTrue(guard.TryConsumeAction());
            Assert.IsTrue(guard.TryConsumeAction());
            Assert.IsFalse(guard.TryConsumeAction());
            Assert.AreEqual(TriggerScheduleResult.ActionLimitExceeded, guard.TrySchedule("third", 1));
        }

        static int Count(BattleTurnQueue queue, int unitId)
        {
            // count：当前满足条件或需要处理的数量。
            int count = 0;
            // i：遍历 queue.Entries 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < queue.Entries.Count; i++)
                if (queue.Entries[i].UnitId == unitId) count++;
            return count;
        }
    }
}
