using System;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Foundation;

namespace KarmicCycle.Core
{
    public enum SessionState { Ready, Running, Paused, Stopped }

    public readonly struct StateChanged : ISessionEvent
    {
        public SessionState Previous { get; }
        public SessionState Current { get; }
        internal StateChanged(SessionState previous, SessionState current)
        {
            Previous = previous;
            Current = current;
        }
    }

    public readonly struct CharacterRegistered : ISessionEvent
    {
        public Guid EventId { get; }
        public Character Character { get; }
        internal CharacterRegistered(Character character)
        {
            EventId = Guid.NewGuid();
            Character = character;
        }
    }

    // 每局独立持有世界和订阅。先完成校验和写入，再向观察者报告事实。
    public sealed class GameSession : IDisposable
    {
        public SessionState State { get; private set; } = SessionState.Ready;
        public SessionEvents Events { get; }
        public WorldState World { get; private set; }

        public GameSession(Action<string, Exception> log = null) => Events = new SessionEvents(log);

        public void StartNew(string playerDefinition)
        {
            Require(SessionState.Ready);
            World = WorldState.Create(playerDefinition);
            Transition(SessionState.Running);
        }

        public void Restore(WorldSnapshot snapshot)
        {
            Require(SessionState.Ready);
            World = WorldState.Restore(snapshot);
            Transition(SessionState.Running);
        }

        // 首次请求生成实例编号，重试使用同一编号，避免重复登记。
        public Character RegisterCharacter(CharacterKey key, string definitionId)
        {
            Require(SessionState.Running);
            if (key.WorldId != World.Id) throw new ArgumentException("角色不属于当前世界。");
            var known = World.TryGet(key, out _);
            var character = World.Register(key.InstanceId, definitionId);
            if (!known) Events.Publish(new CharacterRegistered(character));
            return character;
        }

        public void Pause()
        {
            Require(SessionState.Running);
            Transition(SessionState.Paused);
        }

        public void Resume()
        {
            Require(SessionState.Paused);
            Transition(SessionState.Running);
        }

        public void Dispose()
        {
            if (State == SessionState.Stopped) return;
            Require(State);
            Transition(SessionState.Stopped);
            Events.Close();
            World = null;
        }

        private void Require(SessionState expected)
        {
            if (Events.Dispatching) throw new InvalidOperationException("通知期间不能重入会话写操作。");
            if (State == SessionState.Stopped) throw new ObjectDisposedException(nameof(GameSession));
            if (State != expected) throw new InvalidOperationException($"当前状态 {State}，需要 {expected}。");
        }

        private void Transition(SessionState next)
        {
            var previous = State;
            State = next;
            Events.Publish(new StateChanged(previous, next));
        }
    }
}
