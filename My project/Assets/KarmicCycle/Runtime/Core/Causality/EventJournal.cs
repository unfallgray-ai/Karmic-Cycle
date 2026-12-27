using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;

namespace KarmicCycle.Core.Causality
{
    public enum FactKind
    {
        Met = 1, Help, Left, Freed, StillTrapped, GaveFood, PracticeStarted,
        PracticeFinished, Revisited, ShortcutLearned, Recognized
    }

    [Serializable]
    public sealed class FactData
    {
        public string Id, Parent, Person, Item;
        public FactKind Kind;
        public TimeStamp At;
        public int X, Z;
        public bool Imported;
    }

    public sealed class Fact
    {
        public Guid Id { get; }
        public Guid Parent { get; }
        public CharacterKey Person { get; }
        public Guid Item { get; }
        public FactKind Kind { get; }
        public decimal At { get; }
        public GroundPoint Point { get; }
        public bool Imported { get; }

        internal Fact(Guid id, Guid parent, CharacterKey person, Guid item, FactKind kind,
            decimal at, GroundPoint point, bool imported)
        {
            Id = id;
            Parent = parent;
            Person = person;
            Item = item;
            Kind = kind;
            At = at;
            Point = point;
            Imported = imported;
        }

        internal FactData Capture() => new FactData
        {
            Id = Id.ToString("N"), Parent = Parent.ToString("N"), Person = Person.InstanceId.ToString("N"),
            Item = Item.ToString("N"), Kind = Kind, At = TimeStamp.From(At), X = Point.X, Z = Point.Z,
            Imported = Imported
        };
    }

    // 目前每位行人只经历一次原型故事。编号用于追溯，人物和事实类型用于防重。
    public sealed class EventJournal
    {
        public const int PracticeSeconds = 3600;
        public int Duration { get; internal set; } = PracticeSeconds;
        private readonly List<Fact> history = new List<Fact>();
        private readonly Dictionary<Guid, Fact> byId = new Dictionary<Guid, Fact>();
        private readonly Dictionary<(CharacterKey, FactKind), Fact> byKind =
            new Dictionary<(CharacterKey, FactKind), Fact>();
        private readonly SortedDictionary<decimal, List<Fact>> pending = new SortedDictionary<decimal, List<Fact>>();
        public IReadOnlyList<Fact> History { get; }

        internal EventJournal() => History = history.AsReadOnly();
        public Fact Get(CharacterKey person, FactKind kind) =>
            byKind.TryGetValue((person, kind), out var fact) ? fact : null;
        public bool Has(CharacterKey person, FactKind kind) => Get(person, kind) != null;

        public IEnumerable<Fact> Trace(Guid id)
        {
            while (byId.TryGetValue(id, out var fact))
            {
                yield return fact;
                id = fact.Parent;
            }
        }

        private static FactKind ParentKind(FactKind kind, bool rescued) => kind switch
        {
            FactKind.Met => 0,
            FactKind.Help or FactKind.Left or FactKind.GaveFood => FactKind.Met,
            FactKind.Freed => FactKind.Help,
            FactKind.StillTrapped => FactKind.Left,
            FactKind.PracticeStarted => rescued ? FactKind.Freed : FactKind.StillTrapped,
            FactKind.PracticeFinished => FactKind.PracticeStarted,
            FactKind.Revisited => FactKind.PracticeFinished,
            FactKind.ShortcutLearned or FactKind.Recognized => FactKind.Revisited,
            _ => throw new ArgumentException("未知因果记录。")
        };

        private void Index(Fact fact)
        {
            byId.Add(fact.Id, fact);
            byKind.Add((fact.Person, fact.Kind), fact);
            history.Add(fact);
        }

        private Fact Record(CharacterKey key, FactKind kind, decimal now, GroundPoint foot,
            Guid item = default, bool imported = false)
        {
            var existing = Get(key, kind);
            if (existing != null) return existing;
            var required = ParentKind(kind, Has(key, FactKind.Freed));
            var parent = required == 0 ? Guid.Empty : byKind[(key, required)].Id;
            var fact = new Fact(Guid.NewGuid(), parent, key, item, kind, now, foot, imported);
            Index(fact);
            return fact;
        }

        internal void Contact(Npc npc, Interaction action, decimal now, GroundPoint foot, bool imported = false)
        {
            var key = npc.Key;
            Record(key, FactKind.Met, now, foot, imported: imported);
            if (action == Interaction.Help || action == Interaction.Leave)
            {
                Record(key, npc.Freed ? FactKind.Help : FactKind.Left, now, foot, imported: imported);
                Record(key, npc.Freed ? FactKind.Freed : FactKind.StillTrapped, now, foot, imported: imported);
            }
            if (action == Interaction.GiveFood)
                Record(key, FactKind.GaveFood, now, foot, npc.Gift.Id, imported);
            if (action == Interaction.Greet && Has(key, FactKind.PracticeFinished))
            {
                Record(key, FactKind.Revisited, now, foot);
                Record(key, npc.Freed ? FactKind.ShortcutLearned : FactKind.Recognized, now, foot);
            }
        }

        private void Queue(Fact start)
        {
            decimal due = WorldCalendar.Check(start.At + Duration);
            if (!pending.TryGetValue(due, out var list)) pending.Add(due, list = new List<Fact>());
            list.Add(start);
        }

        internal bool Begin(Npc person, decimal now, GroundPoint foot)
        {
            if (person == null || person.Decision == Decision.Undecided ||
                Has(person.Key, FactKind.PracticeStarted) || foot.InReach(person.Pose(new WorldDate(now)).Point))
                return false;
            WorldCalendar.Check(now + Duration);
            Queue(Record(person.Key, FactKind.PracticeStarted, now, foot));
            return true;
        }

        // 时钟完成中断判定后、任何外部通知前调用。跨过多个节点也保留真实到期秒。
        internal void Advance(decimal cutoff)
        {
            while (pending.Count > 0)
            {
                var first = pending.First();
                if (first.Key > cutoff) break;
                foreach (var start in first.Value)
                    Record(start.Person, FactKind.PracticeFinished, first.Key, start.Point);
                pending.Remove(first.Key);
            }
        }

        internal FactData[] Capture() => history.Select(f => f.Capture()).ToArray();

        internal void Import(WorldState world)
        {
            // v4 没有原始发生时间与位置。只保留已知事实，标明为导入时刻。
            foreach (var npc in world.Npcs.All.Where(n => n.Met))
            {
                var action = npc.Decision == Decision.Undecided ? Interaction.Greet :
                    npc.Freed ? Interaction.Help : Interaction.Leave;
                Contact(npc, action, world.Clock.Seconds, default, true);
                if (npc.Gift != null) Contact(npc, Interaction.GiveFood, world.Clock.Seconds, default, true);
            }
        }

        private static Guid Parse(string value) => Guid.TryParseExact(value, "N", out var id)
            ? id : throw new ArgumentException("事件编号无效。");

        internal void Restore(WorldState world, FactData[] rows)
        {
            if (rows == null) throw new ArgumentException("缺少因果历史。");
            decimal previous = 0;
            foreach (var row in rows)
            {
                if (row?.At == null) throw new ArgumentException("缺少事件时刻。");
                var key = new CharacterKey(world.Id, Parse(row.Person));
                var npc = world.Npcs.Find(key);
                var id = Parse(row.Id);
                var at = row.At.Read();
                var kind = row.Kind;
                if (npc == null || !npc.Met || id == Guid.Empty || at < previous || at > world.Clock.Seconds ||
                    (row.Imported && kind > FactKind.GaveFood))
                    throw new ArgumentException("事件人物或时刻无效。");
                var required = ParentKind(kind, npc.Freed);
                var parent = Get(key, required);
                if ((required != 0 && parent == null) || Parse(row.Parent) != (parent?.Id ?? Guid.Empty))
                    throw new ArgumentException("事件前因缺失或不匹配。");
                var point = new GroundPoint(row.X, row.Z);
                bool practice = kind == FactKind.PracticeStarted || kind == FactKind.PracticeFinished;
                if (!row.Imported && ((!practice && at > npc.LastContact.Value) ||
                    point.InReach(npc.Pose(new WorldDate(at)).Point) == practice))
                    throw new ArgumentException("事件超出交互范围或时间。");
                if (kind == FactKind.PracticeFinished && (at != parent.At + Duration ||
                    point.DistanceSquared(parent.Point) != 0))
                    throw new ArgumentException("练习完成时刻或位置不匹配。");
                if ((kind == FactKind.Freed || kind == FactKind.StillTrapped ||
                    kind == FactKind.ShortcutLearned || kind == FactKind.Recognized) &&
                    (at != parent.At || point.DistanceSquared(parent.Point) != 0))
                    throw new ArgumentException("即时结果与前因不一致。");
                var item = Parse(row.Item);
                if (kind == FactKind.GaveFood ? npc.Gift == null || item != npc.Gift.Id : item != Guid.Empty)
                    throw new ArgumentException("事件与实物交接不匹配。");
                Index(new Fact(id, Parse(row.Parent), key, item, kind, at, point, row.Imported));
                previous = at;
            }

            foreach (var npc in world.Npcs.All)
            {
                var key = npc.Key;
                var left = npc.Decision == Decision.Left;
                if (Has(key, FactKind.Met) != npc.Met || Has(key, FactKind.Help) != npc.Freed ||
                    Has(key, FactKind.Freed) != npc.Freed || Has(key, FactKind.Left) != left ||
                    Has(key, FactKind.StillTrapped) != left || Has(key, FactKind.GaveFood) != (npc.Gift != null) ||
                    Has(key, FactKind.ShortcutLearned) != (Has(key, FactKind.Revisited) && npc.Freed) ||
                    Has(key, FactKind.Recognized) != (Has(key, FactKind.Revisited) && left))
                    throw new ArgumentException("事件与人物记忆不一致。");
                var start = Get(key, FactKind.PracticeStarted);
                if (start == null || Has(key, FactKind.PracticeFinished)) continue;
                if (start.At + Duration <= world.Clock.Seconds)
                    throw new ArgumentException("已到期的练习缺少完成记录。");
                Queue(start);
            }
        }
    }
}
