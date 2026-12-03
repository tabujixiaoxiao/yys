using NUnit.Framework;
using Yys.Battle.Core;

namespace Yys.Battle.Core.Tests
{
    public class BattleCoreTests
    {
        [Test]
        public void FireModel_SpendsAndRecoversWithinBounds()
        {
            BattleFireModel fire = new BattleFireModel();
            Assert.AreEqual(4, fire.CurrentFire);
            Assert.IsTrue(fire.TrySpend(3));
            Assert.IsFalse(fire.TrySpend(2));
            for (int i = 0; i < 5; i++) fire.CompleteAllyTurn();
            Assert.AreEqual(4, fire.CurrentFire);
            Assert.AreEqual(0, fire.TurnProgress);
        }

        [Test]
        public void FireModel_ModifyClampsToZeroAndMaximum()
        {
            BattleFireModel fire = new BattleFireModel();
            Assert.AreEqual(-4, fire.Modify(-99));
            Assert.AreEqual(0, fire.CurrentFire);
            Assert.AreEqual(8, fire.Modify(99));
            Assert.AreEqual(8, fire.CurrentFire);
        }

        [Test]
        public void TurnQueue_CompleteTurnRemovesExactlyOneEntry()
        {
            BattleTurnQueue queue = new BattleTurnQueue(20, 4);
            queue.Reset(new[]
            {
                new BattleUnitSnapshot(1, 20, true),
                new BattleUnitSnapshot(2, 10, true)
            });
            int actor = queue.CurrentUnitId;
            int before = Count(queue, actor);
            Assert.IsTrue(queue.CompleteTurn(actor));
            Assert.AreEqual(before - 1, Count(queue, actor));
        }

        [Test]
        public void TurnQueue_RemovesDefeatedUnitFromAllFutureEntries()
        {
            BattleTurnQueue queue = new BattleTurnQueue(20, 4);
            queue.Reset(new[]
            {
                new BattleUnitSnapshot(1, 20, true),
                new BattleUnitSnapshot(2, 10, true)
            });
            Assert.IsTrue(queue.RemoveUnit(1));
            Assert.AreEqual(0, Count(queue, 1));
        }

        [Test]
        public void TriggerGuard_RejectsDuplicatesDepthAndOverflow()
        {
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
            int count = 0;
            for (int i = 0; i < queue.Entries.Count; i++)
                if (queue.Entries[i].UnitId == unitId) count++;
            return count;
        }
    }
}
