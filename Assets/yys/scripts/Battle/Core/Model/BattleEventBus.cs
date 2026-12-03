using System;
using System.Collections.Generic;

namespace Yys.Battle.Core
{
    public static class BattleEventBus
    {
        sealed class Subscription : IDisposable
        {
            readonly Type eventType;
            readonly long registrationOrder;
            bool disposed;

            public Subscription(Type eventType, long registrationOrder)
            {
                this.eventType = eventType;
                this.registrationOrder = registrationOrder;
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                Unsubscribe(eventType, registrationOrder);
            }
        }

        sealed class HandlerEntry
        {
            public Delegate Handler;
            public int Priority;
            public long RegistrationOrder;
        }

        static readonly Dictionary<Type, List<HandlerEntry>> handlers = new Dictionary<Type, List<HandlerEntry>>();
        static long nextRegistrationOrder;

        public static Action<Exception> ExceptionSink { get; set; }

        public static IDisposable Subscribe<T>(Action<T> handler, int priority = 0)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            Type type = typeof(T);
            if (!handlers.TryGetValue(type, out List<HandlerEntry> entries))
            {
                entries = new List<HandlerEntry>();
                handlers[type] = entries;
            }

            HandlerEntry entry = new HandlerEntry
            {
                Handler = handler,
                Priority = priority,
                RegistrationOrder = nextRegistrationOrder++
            };
            entries.Add(entry);
            entries.Sort((left, right) =>
            {
                int priorityComparison = right.Priority.CompareTo(left.Priority);
                return priorityComparison != 0
                    ? priorityComparison
                    : left.RegistrationOrder.CompareTo(right.RegistrationOrder);
            });
            return new Subscription(type, entry.RegistrationOrder);
        }

        public static void Publish<T>(T battleEvent)
        {
            if (!handlers.TryGetValue(typeof(T), out List<HandlerEntry> entries)) return;
            HandlerEntry[] snapshot = entries.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                try
                {
                    ((Action<T>)snapshot[i].Handler).Invoke(battleEvent);
                }
                catch (Exception exception)
                {
                    try { ExceptionSink?.Invoke(exception); }
                    catch { }
                }
            }
        }

        public static int GetSubscriberCount<T>()
        {
            return handlers.TryGetValue(typeof(T), out List<HandlerEntry> entries) ? entries.Count : 0;
        }

        public static int TotalSubscriberCount
        {
            get
            {
                int count = 0;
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
            if (!handlers.TryGetValue(eventType, out List<HandlerEntry> entries)) return;
            entries.RemoveAll(entry => entry.RegistrationOrder == registrationOrder);
            if (entries.Count == 0) handlers.Remove(eventType);
        }
    }
}
