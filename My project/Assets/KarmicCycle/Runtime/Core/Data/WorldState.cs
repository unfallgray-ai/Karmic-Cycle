using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Inventory;

namespace KarmicCycle.Core.Data
{
    public sealed class WorldState
    {
        private readonly Dictionary<CharacterKey, Character> characters = new Dictionary<CharacterKey, Character>();

        public Guid Id { get; }
        public Combat.Battle Battle { get; internal set; }

        private void ResolveTime(decimal cutoff)
        {
            Journal.Advance(cutoff);
            Battle?.ResolveTraining();
        }
        public Causality.EventJournal Journal { get; } = new Causality.EventJournal();
        public Social.NpcRoster Npcs { get; } = new Social.NpcRoster();
        public PlayerInventory Inventory { get; private set; }
        public Chronology.WorldClock Clock { get; private set; } = new Chronology.WorldClock();
        public Character Player { get; private set; }
        public int CharacterCount => characters.Count;

        private WorldState(Guid id) => Id = id;

        internal static WorldState Create(string playerDefinition)
        {
            var world = new WorldState(Guid.NewGuid());
            world.Player = world.Register(Guid.NewGuid(), playerDefinition);
            world.Inventory = new PlayerInventory(world.Player.Key);
            world.Clock.CommitTimeline = world.ResolveTime;
            return world;
        }

        public bool TryGet(CharacterKey key, out Character character) =>
            characters.TryGetValue(key, out character);

        internal Character Register(Guid instanceId, string definitionId)
        {
            var key = new CharacterKey(Id, instanceId);
            if (characters.TryGetValue(key, out var existing))
            {
                if (existing.DefinitionId != definitionId)
                    throw new ArgumentException("同一角色实例不能绑定不同配置。");
                return existing;
            }

            var character = new Character(key, definitionId);
            characters.Add(key, character);
            return character;
        }

        public WorldSnapshot Capture() => new WorldSnapshot
        {
            Version = Battle?.Configured == true ? WorldSnapshot.ConfiguredVersion : WorldSnapshot.CurrentVersion,
            Growth = Battle?.Configured == true ? Battle.Growth : default,
            Rules = Battle?.Configured == true ? Battle.Rules : default,
            Battle = Battle?.Capture(),
            History = Journal.Capture(),
            Npcs = Npcs.Capture(),
            Inventory = Inventory.Capture(),
            Clock = Clock.Capture(),
            WorldId = Id.ToString("N"),
            PlayerId = Player.Key.InstanceId.ToString("N"),
            Characters = characters.Values.OrderBy(c => c.Key.InstanceId)
                .Select(c => new CharacterData
                {
                    InstanceId = c.Key.InstanceId.ToString("N"),
                    DefinitionId = c.DefinitionId
                }).ToArray()
        };

        private static Guid ParseId(string value, string field)
        {
            if (!Guid.TryParseExact(value, "N", out var id) || id == Guid.Empty)
                throw new ArgumentException("无效编号：" + field);
            return id;
        }

        internal static WorldState Restore(WorldSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (snapshot.Version < 1 || snapshot.Version > WorldSnapshot.ConfiguredVersion)
                throw new ArgumentException("不支持的世界数据版本：" + snapshot.Version);
            if (snapshot.Characters == null) throw new ArgumentException("缺少角色列表。");

            var world = new WorldState(ParseId(snapshot.WorldId, "WorldId"));
            var playerId = ParseId(snapshot.PlayerId, "PlayerId");
            foreach (var row in snapshot.Characters)
            {
                if (row == null) throw new ArgumentException("角色记录为空。");
                var id = ParseId(row.InstanceId, "InstanceId");
                if (world.characters.ContainsKey(new CharacterKey(world.Id, id)))
                    throw new ArgumentException("重复角色编号：" + row.InstanceId);
                var character = world.Register(id, row.DefinitionId);
                if (id == playerId) world.Player = character;
            }

            if (world.Player == null) throw new ArgumentException("主角引用不存在。");
            if (snapshot.Version == 1)
            {
                if (snapshot.Clock != null) throw new ArgumentException("旧版本不应包含时钟数据。");
            }
            else world.Clock = Chronology.WorldClock.Restore(snapshot.Clock, world);
            if (snapshot.Version < 3)
            {
                var old = snapshot.Inventory;
                if (old != null && (old.Version != 0 || !string.IsNullOrEmpty(old.World) ||
                    !string.IsNullOrEmpty(old.Player) || (old.Operations?.Length ?? 0) != 0))
                    throw new ArgumentException("旧版世界不能携带行囊记录。");
                world.Inventory = new PlayerInventory(world.Player.Key);
            }
            else world.Inventory = PlayerInventory.Restore(world.Player.Key, snapshot.Inventory);
            if (snapshot.Version < 4 && (snapshot.Npcs?.Length ?? 0) > 0)
                throw new ArgumentException("旧版世界不能携带交互记录。");
            world.Npcs.Restore(world, snapshot.Version < 4 ? Array.Empty<Social.NpcData>() : snapshot.Npcs);
            Combat.BattleRules? rules = null;
            var growth = Progression.GrowthRules.Standard;
            if (snapshot.Version == WorldSnapshot.ConfiguredVersion)
            {
                snapshot.Growth.Validate();
                growth = snapshot.Growth;
            }
            else if (!snapshot.Growth.Equals(default(Progression.GrowthRules)))
                throw new ArgumentException("旧档不能携带成长配置。");
            if (snapshot.Version >= WorldSnapshot.LegacyConfiguredVersion)
            {
                if (snapshot.Battle?.Enabled != true) throw new ArgumentException("配置档缺少战斗记录。");
                snapshot.Rules.Validate();
                rules = snapshot.Rules;
                world.Journal.Duration = growth.Duration(snapshot.Rules.TrainingSeconds);
            }
            else if (!snapshot.Rules.Equals(default(Combat.BattleRules)))
                throw new ArgumentException("旧档不能携带自定义战斗配置。");
            if (snapshot.Version < 5)
            {
                if ((snapshot.History?.Length ?? 0) != 0) throw new ArgumentException("旧版快照携带未知事件。");
                world.Journal.Import(world);
            }
            else world.Journal.Restore(world, snapshot.History);
            if (snapshot.Battle?.Enabled == true)
            {
                if (snapshot.Version < 6 || world.Npcs.All.Count(n => n.Role == Social.Role.Traveller) != 1)
                    throw new ArgumentException("战斗场景人物或版本错误。");
                world.Battle = new Combat.Battle(world, snapshot.Battle, rules, growth);
                // v7 的正式入口在首日八时启程，没有单独记录主角年龄。
                world.Battle.BindLife(snapshot.Version == WorldSnapshot.ConfiguredVersion,
                    Math.Max(0m, world.Clock.Seconds - 8 * 3600));
            }
            else if (world.Inventory.HasSource(Combat.Battle.Reward))
                throw new ArgumentException("缺少灵草对应的战斗记录。");
            world.Clock.CommitTimeline = world.ResolveTime;
            return world;
        }
    }
}
