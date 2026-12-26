using System;
using System.Collections.Generic;

namespace KarmicCycle.Core.Foundation
{
    public interface ISessionEvent { }

    // 主线程同步分发。订阅变更从下一次通知起生效。
    public sealed class SessionEvents
    {
        private readonly Dictionary<Type, List<Delegate>> listeners = new Dictionary<Type, List<Delegate>>();
        private Action<string, Exception> log;
        private bool closed;
        internal bool Dispatching { get; private set; }
        public Exception LastError { get; private set; }

        internal SessionEvents(Action<string, Exception> log) => this.log = log;

        public IDisposable Subscribe<T>(Action<T> listener) where T : ISessionEvent
        {
            if (closed) throw new ObjectDisposedException(nameof(SessionEvents));
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (!listeners.TryGetValue(typeof(T), out var list))
                listeners.Add(typeof(T), list = new List<Delegate>());
            Action<T> entry = value => listener(value);
            list.Add(entry);
            return new Subscription(() => list.Remove(entry));
        }

        internal void Publish<T>(T value) where T : ISessionEvent
        {
            Dispatching = true;
            try
            {
                var name = typeof(T).Name;
                Report(name, null);
                if (!listeners.TryGetValue(typeof(T), out var list)) return;
                foreach (Action<T> listener in list.ToArray())
                {
                    try { listener(value); }
                    catch (Exception error) { Report(name, error); }
                }
            }
            finally { Dispatching = false; }
        }

        private void Report(string name, Exception error)
        {
            if (error != null) LastError = error;
            try { log?.Invoke(name, error); }
            catch (Exception failure) { LastError = failure; }
        }

        internal void Close()
        {
            closed = true;
            foreach (var list in listeners.Values) list.Clear();
            listeners.Clear();
            log = null;
        }

        private sealed class Subscription : IDisposable
        {
            private Action unsubscribe;
            internal Subscription(Action unsubscribe) => this.unsubscribe = unsubscribe;
            public void Dispose()
            {
                unsubscribe?.Invoke();
                unsubscribe = null;
            }
        }
    }
}
