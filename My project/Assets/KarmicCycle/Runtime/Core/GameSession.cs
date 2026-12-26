using System;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Inventory;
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
    public sealed partial class GameSession : IDisposable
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

        public bool PlaceItem(Guid request, string source, ItemSpec spec, Grade quality, int count, GroundPoint at)
        {
            Require(SessionState.Running);
            if (spec == ItemSpec.SpiritHerb || source == Combat.Battle.Reward)
                throw new ArgumentException("灵草只能通过首战获得。");
            return ApplyItem(new ItemOperation
            {
                Request = request.ToString("N"), Source = source, Definition = spec?.Id,
                Quality = quality, Count = count, To = Place.Ground, X = at.X, Z = at.Z
            });
        }

        public bool MoveItem(Guid request, CharacterKey actor, Guid stack, Place from, Place to,
            int count, GroundPoint foot)
        {
            Require(SessionState.Running);
            if (!actor.Equals(World.Player.Key)) throw new ArgumentException("行囊不属于当前角色。");
            if (to == Place.Cultivation) throw new ArgumentException("请通过修炼消耗灵草。");
            return ApplyItem(new ItemOperation
            {
                Request = request.ToString("N"), Stack = stack.ToString("N"), From = from,
                To = to, Count = count, X = foot.X, Z = foot.Z
            });
        }

        private bool ApplyItem(ItemOperation operation)
        {
            if (!World.Inventory.Apply(operation)) return false;
            Events.Publish(new InventoryChanged(operation));
            return true;
        }

        public void SetTimeRate(int gameSecondsPerSecond)
        {
            Require(SessionState.Running);
            World.Clock.SetRate(gameSecondsPerSecond);
        }

        public AdvanceResult Tick(TimeSpan active)
        {
            if (State == SessionState.Paused) return default;
            Require(SessionState.Running);
            return World.Clock.Tick(active, World.Player.Key, Events);
        }

        public AdvanceResult AdvanceTime(decimal gameSeconds)
        {
            Require(SessionState.Running);
            return World.Clock.Advance(gameSeconds, World.Player.Key, Events);
        }

        public bool Schedule(string id, decimal dueSecond, bool interrupt = false)
        {
            Require(SessionState.Running);
            return World.Clock.Schedule(id, dueSecond, interrupt);
        }

        // 由角色规则提供基准值。remainingSeconds 为 null 表示已确认的永生状态。
        public void TrackLife(CharacterKey key, decimal ageSeconds, decimal spentSeconds, decimal? remainingSeconds)
        {
            Require(SessionState.Running);
            if (!World.TryGet(key, out _)) throw new ArgumentException("找不到本世界角色。");
            World.Clock.Track(key, ageSeconds, spentSeconds, remainingSeconds);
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
