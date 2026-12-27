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
            // 本次操作携带的数值，含义由所属事件或配置决定。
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
            // order：记录监听者实际执行顺序，供断言比较。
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
            // calls：测试回调被执行的次数。
            int calls = 0;
            // subscription：用于验证退订是否生效的句柄。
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
            // reported：异常回调收集到的结果。
            int reported = 0;
            // calls：测试回调被执行的次数。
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
