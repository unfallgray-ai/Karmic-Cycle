using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Chronology;

namespace KarmicCycle.Core.Social
{
    public enum Role { Traveller = 1, Herbalist }
    public enum Decision { Undecided, Helped, Left }
    public enum Interaction { Greet, Help, Leave, GiveFood }
    public enum Routine { Trapped, Resting, Outbound, Gathering, Returning, Home }

    public readonly struct NpcPose
    {
        public GroundPoint Point { get; }
        public Routine Activity { get; }
        public NpcPose(int x, int z, Routine activity)
        {
            Point = new GroundPoint(x, z);
            Activity = activity;
        }
    }

    [Serializable]
    public sealed class NpcData
    {
        public string Id;
        public Role Role;
        public Decision Decision;
        public bool Met;
        public TimeStamp LastContact;
    }

    public sealed class Npc
    {
        public CharacterKey Key { get; }
        public Role Role { get; }
        public Decision Decision { get; internal set; }
        public decimal? LastContact { get; internal set; }
        public bool Met => LastContact.HasValue;
        public bool Freed => Decision == Decision.Helped;
        public ItemStack Gift { get; internal set; }
        public bool Grateful => Freed || Gift != null;

        internal Npc(CharacterKey key, Role role) { Key = key; Role = role; }

        // 练习场路线只经过空地。按当前时刻直接求位置，跨日或恢复时无需逐帧追赶。
        public NpcPose Pose(WorldDate date)
        {
            if (Role == Role.Traveller)
                return new NpcPose(0, 1500, Freed ? Routine.Resting : Routine.Trapped);
            int second = date.SecondOfDay;
            const int depart = 8 * 3600 + 1800, back = 18 * 3600, duration = 300;
            if (second < depart || second >= back + duration)
                return new NpcPose(-1250, -800, Routine.Home);
            if (second < depart + duration)
                return new NpcPose(-1250, -800 - (second - depart) * 12, Routine.Outbound);
            if (second < back) return new NpcPose(-1250, -4400, Routine.Gathering);
            return new NpcPose(-1250, -4400 + (second - back) * 12, Routine.Returning);
        }

        internal NpcData Capture() => new NpcData
        {
            Id = Key.InstanceId.ToString("N"), Role = Role, Decision = Decision,
            Met = Met, LastContact = TimeStamp.From(LastContact ?? 0)
        };
    }

    public readonly struct InteractionCompleted : Foundation.ISessionEvent
    {
        public CharacterKey Target { get; }
        public Interaction Action { get; }
        internal InteractionCompleted(CharacterKey key, Interaction action) { Target = key; Action = action; }
    }

    public sealed class NpcRoster
    {
        private readonly Dictionary<CharacterKey, Npc> roster = new Dictionary<CharacterKey, Npc>();
        public IEnumerable<Npc> All => roster.Values;
        public Npc Find(CharacterKey key) => roster.TryGetValue(key, out var npc) ? npc : null;
        internal static string Definition(Role role) => role switch
        {
            Role.Traveller => "lab.traveller",
            Role.Herbalist => "lab.herbalist",
            _ => throw new ArgumentException("未知人物类型。")
        };

        internal Npc Add(CharacterKey key, Role role)
        {
            var npc = new Npc(key, role);
            roster.Add(key, npc);
            return npc;
        }

        internal NpcData[] Capture() => All.OrderBy(n => n.Key.InstanceId).Select(n => n.Capture()).ToArray();

        internal void Restore(WorldState world, NpcData[] rows)
        {
            if (rows == null) throw new ArgumentException("缺少人物档案。");
            foreach (var row in rows)
            {
                if (row?.LastContact == null || !Guid.TryParseExact(row.Id, "N", out var id))
                    throw new ArgumentException("人物记录不完整。");
                var key = new CharacterKey(world.Id, id);
                decimal time = row.LastContact.Read();
                if (!world.TryGet(key, out var actor) || key.Equals(world.Player.Key) ||
                    actor.DefinitionId != Definition(row.Role) || time > world.Clock.Seconds ||
                    !Enum.IsDefined(typeof(Decision), row.Decision) || (!row.Met && time != 0) ||
                    (row.Decision != Decision.Undecided && (!row.Met || row.Role != Role.Traveller)))
                    throw new ArgumentException("人物身份或记忆无效。");
                var npc = Add(key, row.Role);
                npc.Decision = row.Decision;
                if (row.Met) npc.LastContact = time;
            }
            foreach (var gift in world.Inventory.Gifts)
            {
                var target = Find(new CharacterKey(world.Id, gift.Owner));
                if (target == null || !target.Met) throw new ArgumentException("赠礼缺少收礼人。");
                target.Gift = gift;
            }
        }
    }
}
