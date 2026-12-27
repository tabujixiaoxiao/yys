// 验证初始鬼火、消耗不足、回合恢复和上限。
using NUnit.Framework;
using Yys.Battle.Core;

namespace Yys.Battle.Core.Tests
{
    public class BattleFireModelTests
    {
        [Test]
        public void StartsAtFourOfEight()
        {
            // model：关联的数据模型或表现对象。
            BattleFireModel model = new BattleFireModel();

            Assert.That(model.CurrentFire, Is.EqualTo(4));
            Assert.That(model.MaxFire, Is.EqualTo(8));
            Assert.That(model.TurnProgress, Is.Zero);
        }

        // 主要调用：BattleFireModel.TrySpend()。
        [Test]
        public void SpendingRejectsInsufficientFire()
        {
            // model：关联的数据模型或表现对象。
            BattleFireModel model = new BattleFireModel();

            Assert.That(model.TrySpend(3), Is.True);
            Assert.That(model.CurrentFire, Is.EqualTo(1));
            Assert.That(model.TrySpend(2), Is.False);
            Assert.That(model.CurrentFire, Is.EqualTo(1));
        }

        // 主要调用：BattleFireModel.TrySpend()、BattleFireModel.CompleteAllyTurn()。
        [Test]
        public void FiveAllyTurnsRecoverThreeFire()
        {
            // model：关联的数据模型或表现对象。
            BattleFireModel model = new BattleFireModel();
            model.TrySpend(4);

            // i：本轮遍历的下标。
            for (int i = 0; i < 4; i++)
            {
                Assert.That(model.CompleteAllyTurn(), Is.Zero);
            }

            Assert.That(model.CompleteAllyTurn(), Is.EqualTo(3));
            Assert.That(model.CurrentFire, Is.EqualTo(3));
            Assert.That(model.TurnProgress, Is.Zero);
        }

        // 主要调用：BattleFireModel.CompleteAllyTurn()。
        [Test]
        public void RecoveryDoesNotExceedMaximum()
        {
            // model：关联的数据模型或表现对象。
            BattleFireModel model = new BattleFireModel();

            // i：本轮遍历的下标。
            for (int i = 0; i < 10; i++)
            {
                model.CompleteAllyTurn();
            }

            Assert.That(model.CurrentFire, Is.EqualTo(8));
        }
    }
}
