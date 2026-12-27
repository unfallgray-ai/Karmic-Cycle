using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Foundation;

namespace KarmicCycle.Core.Chronology
{
    public readonly struct DeadlineReached : ISessionEvent
    {
        public string Id { get; }
        public decimal Due { get; }
        public bool Interrupt { get; }

        internal DeadlineReached(string id, decimal due, bool interrupt)
        {
            Id = id;
            Due = due;
            Interrupt = interrupt;
        }
    }

    public readonly struct AdvanceResult
    {
        public decimal Elapsed { get; }
        public bool Interrupted { get; }
        internal AdvanceResult(decimal elapsed, bool interrupted)
        {
            Elapsed = elapsed;
            Interrupted = interrupted;
        }
    }

    // 只遍历到期事项。已结算的编号保留在本世界，重载时不加入待处理队列。
    public sealed class WorldClock
    {
        private readonly Dictionary<string, DeadlineReached> entries = new Dictionary<string, DeadlineReached>();
        private readonly SortedSet<DeadlineReached> pending = new SortedSet<DeadlineReached>(
            Comparer<DeadlineReached>.Create((a,b) => a.Due != b.Due
                ? a.Due.CompareTo(b.Due) : string.CompareOrdinal(a.Id,b.Id)));
        private readonly Dictionary<CharacterKey, (decimal Since, LifeReading Initial)> lives =
            new Dictionary<CharacterKey, (decimal, LifeReading)>();
        private int fractionTicks;
        internal Action<decimal> CommitTimeline { private get; set; }

        public decimal Seconds { get; private set; }
        public WorldDate Date => new WorldDate(Seconds);
        public int Rate { get; private set; } = 60;
        public int PendingCount => pending.Count;
        internal WorldClock() { }

        internal void SetRate(int rate)
        {
            if (rate <= 0) throw new ArgumentOutOfRangeException(nameof(rate));
            Rate = rate;
        }

        public bool HasSettled(string id) => entries.TryGetValue(id, out var entry) && entry.Due <= Seconds;

        internal bool Schedule(string id, decimal due, bool interrupt)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("请提供稳定事件编号。");
            WorldCalendar.Check(due);
            if (entries.TryGetValue(id, out var previous))
            {
                if (previous.Due != due || previous.Interrupt != interrupt)
                    throw new ArgumentException("同一编号的时间或中断规则冲突。");
                return false;
            }
            if (due <= Seconds) throw new ArgumentException("新事件必须晚于当前时刻。");
            var entry = new DeadlineReached(id, due, interrupt);
            entries.Add(id, entry);
            pending.Add(entry);
            return true;
        }

        internal void Track(CharacterKey key, decimal age, decimal spent, decimal? remaining)
        {
            WorldCalendar.Check(age);
            WorldCalendar.Check(spent);
            WorldCalendar.Check(remaining ?? 0);
            lives.Add(key, (Seconds, new LifeReading(age, spent, remaining)));
        }

        internal bool HasLife(CharacterKey key) => lives.ContainsKey(key);

        internal void ExtendLife(CharacterKey key, decimal seconds)
        {
            WorldCalendar.Check(seconds);
            var life = Life(key);
            if (life.Immortal) return;
            decimal remaining = WorldCalendar.Check(life.RemainingSeconds.Value + seconds);
            lives[key] = (Seconds, new LifeReading(life.AgeSeconds, life.SpentSeconds, remaining));
        }

        public LifeReading Life(CharacterKey key)
        {
            var (since, life) = lives[key];
            decimal elapsed = Seconds - since;
            decimal left = life.RemainingSeconds ?? 0;
            if (!life.Immortal) elapsed = Math.Min(elapsed, left);
            return new LifeReading(life.AgeSeconds + elapsed,
                life.SpentSeconds + (life.Immortal ? 0 : elapsed),
                life.Immortal ? (decimal?)null : left - elapsed);
        }

        internal AdvanceResult Tick(TimeSpan active, CharacterKey player, SessionEvents events)
        {
            if (active < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(active));
            decimal ticks = (decimal)active.Ticks * Rate + fractionTicks;
            int remainder = (int)(ticks % TimeSpan.TicksPerSecond);
            return Advance((ticks - remainder) / TimeSpan.TicksPerSecond, player, events, remainder);
        }

        internal AdvanceResult Advance(decimal duration, CharacterKey player, SessionEvents events, int? remainder = null)
        {
            WorldCalendar.Check(duration);
            decimal start = Seconds;
            decimal end = WorldCalendar.Check(start + duration);
            decimal? limit = lives.ContainsKey(player) ? Life(player).RemainingSeconds : null;
            if (limit.HasValue) end = Math.Min(end, start + limit.Value);
            List<DeadlineReached> due = null;
            bool interrupted = false;
            while (pending.Count != 0 && pending.Min.Due <= end)
            {
                var next = pending.Min;
                pending.Remove(next);
                (due ??= new List<DeadlineReached>()).Add(next);
                if (next.Interrupt)
                {
                    end = next.Due;
                    interrupted = true;
                }
            }

            // 在通知前完整提交本段。同一秒的事项全部结算，回调内快照可直接恢复。
            Seconds = end;
            interrupted |= limit.HasValue && end - start == limit.Value;
            fractionTicks = interrupted ? 0 : remainder ?? fractionTicks;
            CommitTimeline?.Invoke(Seconds);
            if (due != null)
                foreach (var entry in due) events.Publish(entry);
            return new AdvanceResult(end - start, interrupted);
        }

        internal ClockSnapshot Capture() => new ClockSnapshot
        {
            CalendarVersion = WorldCalendar.Version, Now = TimeStamp.From(Seconds),
            Rate = Rate, FractionTicks = fractionTicks,
            Reminders = entries.Values.OrderBy(e => e.Due).ThenBy(e => e.Id, StringComparer.Ordinal)
                .Select(e => new ReminderData { Id = e.Id, Due = TimeStamp.From(e.Due),
                    Interrupt = e.Interrupt, Settled = e.Due <= Seconds }).ToArray(),
            Lives = lives.OrderBy(p => p.Key.InstanceId).Select(p => new LifeData
            {
                CharacterId = p.Key.InstanceId.ToString("N"), Since = TimeStamp.From(p.Value.Since),
                InitialAge = TimeStamp.From(p.Value.Initial.AgeSeconds),
                InitialSpent = TimeStamp.From(p.Value.Initial.SpentSeconds),
                InitialRemaining = TimeStamp.From(p.Value.Initial.RemainingSeconds ?? 0),
                Immortal = p.Value.Initial.Immortal
            }).ToArray()
        };

        internal static WorldClock Restore(ClockSnapshot data, WorldState world)
        {
            if (data?.Now == null || data.CalendarVersion != WorldCalendar.Version ||
                data.Reminders == null || data.Lives == null || data.FractionTicks < 0 ||
                data.FractionTicks >= TimeSpan.TicksPerSecond)
                throw new ArgumentException("时间快照缺失、版本不符或余量无效。");
            var clock = new WorldClock { Seconds = data.Now.Read(), fractionTicks = data.FractionTicks };
            clock.SetRate(data.Rate);
            foreach (var row in data.Reminders)
            {
                if (row?.Due == null || string.IsNullOrWhiteSpace(row.Id) || row.Id != row.Id.Trim())
                    throw new ArgumentException("无效定时事件。");
                decimal due = row.Due.Read();
                if (due == 0 || row.Settled != (due <= clock.Seconds))
                    throw new ArgumentException("定时事件状态与当前时刻不符。");
                var item = new DeadlineReached(row.Id, due, row.Interrupt);
                clock.entries.Add(row.Id, item);
                if (!row.Settled) clock.pending.Add(item);
            }
            foreach (var row in data.Lives)
            {
                if (row?.Since == null || row.InitialAge == null || row.InitialSpent == null ||
                    row.InitialRemaining == null || !Guid.TryParseExact(row.CharacterId, "N", out var id))
                    throw new ArgumentException("生命时间记录不完整。");
                var key = new CharacterKey(world.Id, id);
                var since = row.Since.Read();
                var left = row.InitialRemaining.Read();
                if (!world.TryGet(key, out _) || since > clock.Seconds || (row.Immortal && left != 0) ||
                    (key.Equals(world.Player.Key) && !row.Immortal && clock.Seconds - since > left))
                    throw new ArgumentException("生命记录与世界不一致。");
                clock.lives.Add(key, (since, new LifeReading(row.InitialAge.Read(),
                    row.InitialSpent.Read(), row.Immortal ? (decimal?)null : left)));
            }
            return clock;
        }
    }
}
