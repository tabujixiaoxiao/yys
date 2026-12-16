// 验证事件优先级、注销订阅和监听异常隔离。
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Yys.Battle.Core;

namespace Yys.Battle.Core.Tests
{
    public class BattleEventBusTests
    {
        sealed class TestEvent
        {
            public int Value;
        }

        // 主要调用：BattleEventBus.Reset()。
        [SetUp]
        public void SetUp()
        {
            BattleEventBus.Reset();
        }

        // 主要调用：BattleEventBus.Reset()。
        [TearDown]
        public void TearDown()
        {
            BattleEventBus.Reset();
        }

        // 主要调用：BattleEventBus.Subscribe()、BattleEventBus.Publish()。
        [Test]
        public void Publish_UsesPriorityThenRegistrationOrder()
        {
            List<int> order = new List<int>();
            BattleEventBus.Subscribe<TestEvent>(_ => order.Add(1), 0);
            BattleEventBus.Subscribe<TestEvent>(_ => order.Add(2), 10);
            BattleEventBus.Subscribe<TestEvent>(_ => order.Add(3), 10);

            BattleEventBus.Publish(new TestEvent());

            CollectionAssert.AreEqual(new[] { 2, 3, 1 }, order);
        }

        // 主要调用：BattleEventBus.Subscribe()、BattleEventBus.Publish()。
        [Test]
        public void DisposeAndReset_RemoveSubscriptions()
        {
            int calls = 0;
            IDisposable subscription = BattleEventBus.Subscribe<TestEvent>(_ => calls++);
            subscription.Dispose();
            BattleEventBus.Publish(new TestEvent());
            Assert.AreEqual(0, calls);

            BattleEventBus.Subscribe<TestEvent>(_ => calls++);
            BattleEventBus.Reset();
            BattleEventBus.Publish(new TestEvent());
            Assert.AreEqual(0, calls);
        }

        // 主要调用：BattleEventBus.Subscribe()、BattleEventBus.Publish()。
        [Test]
        public void ListenerException_DoesNotStopLaterListeners()
        {
            int reported = 0;
            int calls = 0;
            BattleEventBus.ExceptionSink = _ => reported++;
            BattleEventBus.Subscribe<TestEvent>(_ => throw new InvalidOperationException());
            BattleEventBus.Subscribe<TestEvent>(_ => calls++);

            BattleEventBus.Publish(new TestEvent { Value = 1 });

            Assert.AreEqual(1, reported);
            Assert.AreEqual(1, calls);
        }
    }
}
