// 按事件类型维护订阅，发布时按优先级和注册顺序通知监听者。
using System;
using System.Collections.Generic;

namespace Yys.Battle.Core
{
    public static class BattleEventBus
    {
        sealed class Subscription : IDisposable
        {
            // 用于区分事件类别，决定记录或分发方式。
            readonly Type eventType;
            // 订阅顺序，相同优先级时先注册的先执行。
            readonly long registrationOrder;
            // 是否已解除订阅，避免重复清理。
            bool disposed;

            public Subscription(Type eventType, long registrationOrder)
            {
                this.eventType = eventType;
                this.registrationOrder = registrationOrder;
            }

            // 释放本次订阅，避免对象离开后仍收到通知。
            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                Unsubscribe(eventType, registrationOrder);
            }
        }

        sealed class HandlerEntry
        {
            // 收到事件时调用的回调函数。
            public Delegate Handler;
            // 决定多个监听者的执行顺序。
            public int Priority;
            // 订阅顺序，相同优先级时先注册的先执行。
            public long RegistrationOrder;
        }

        // 按事件类型分组保存的监听者。
        static readonly Dictionary<Type, List<HandlerEntry>> handlers = new Dictionary<Type, List<HandlerEntry>>();
        // 分给下一个订阅者的顺序号。
        static long nextRegistrationOrder;

        // 回调异常时接收异常的委托，开局绑定 Unity 日志，便于定位出错的监听者。
        public static Action<Exception> ExceptionSink { get; set; }

        // 注册监听者，返回可用 Dispose 取消的订阅凭据。
        public static IDisposable Subscribe<T>(Action<T> handler, int priority = 0)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            // type：事件或对象的类型标识。
            Type type = typeof(T);
            // entries：同一种事件对应的监听者列表，用于按优先级和注册顺序分发。
            if (!handlers.TryGetValue(type, out List<HandlerEntry> entries))
            {
                entries = new List<HandlerEntry>();
                handlers[type] = entries;
            }

            // entry：当前遍历的条目。
            HandlerEntry entry = new HandlerEntry
            {
                Handler = handler,
                Priority = priority,
                RegistrationOrder = nextRegistrationOrder++
            };
            entries.Add(entry);
            entries.Sort((left, right) =>
            {
                // priorityComparison：先比较监听者优先级，同分再按订阅顺序处理。
                int priorityComparison = right.Priority.CompareTo(left.Priority);
                return priorityComparison != 0
                    ? priorityComparison
                    : left.RegistrationOrder.CompareTo(right.RegistrationOrder);
            });
            return new Subscription(type, entry.RegistrationOrder);
        }

        // 同步通知同类型事件的监听者；真正执行反击的时机由状态机控制。
        public static void Publish<T>(T battleEvent)
        {
            // entries：同一种事件对应的监听者列表，用于按优先级和注册顺序分发。
            if (!handlers.TryGetValue(typeof(T), out List<HandlerEntry> entries)) return;
            // snapshot：当前时刻复制出的数据，后续遍历以此为准。
            HandlerEntry[] snapshot = entries.ToArray();
            // i：遍历 snapshot 时的下标，从当前位置取出本轮要处理的元素。
            for (int i = 0; i < snapshot.Length; i++)
            {
                try
                {
                    ((Action<T>)snapshot[i].Handler).Invoke(battleEvent);
                }
                // exception：当前捕获的异常。
                catch (Exception exception)
                {
                    try { ExceptionSink?.Invoke(exception); }
                    catch { }
                }
            }
        }

        public static int GetSubscriberCount<T>()
        {
            // entries：同一种事件对应的监听者列表，用于按优先级和注册顺序分发。
            return handlers.TryGetValue(typeof(T), out List<HandlerEntry> entries) ? entries.Count : 0;
        }

        // 所有事件类型当前的订阅数量合计。
        public static int TotalSubscriberCount
        {
            get
            {
                // count：当前满足条件或需要处理的数量。
                int count = 0;
                // entries：同一种事件对应的监听者列表，用于按优先级和注册顺序分发。
                foreach (List<HandlerEntry> entries in handlers.Values) count += entries.Count;
                return count;
            }
        }

        public static void Reset()
        {
            handlers.Clear();
            nextRegistrationOrder = 0;
            ExceptionSink = null;
        }

        static void Unsubscribe(Type eventType, long registrationOrder)
        {
            // entries：同一种事件对应的监听者列表，用于按优先级和注册顺序分发。
            if (!handlers.TryGetValue(eventType, out List<HandlerEntry> entries)) return;
            entries.RemoveAll(entry => entry.RegistrationOrder == registrationOrder);
            if (entries.Count == 0) handlers.Remove(eventType);
        }
    }
}
