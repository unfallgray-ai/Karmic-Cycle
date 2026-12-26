using System;
using System.Collections.Generic;
using System.Linq;

namespace KarmicCycle.Core.Data
{
    public sealed class WorldState
    {
        private readonly Dictionary<CharacterKey, Character> characters = new Dictionary<CharacterKey, Character>();

        public Guid Id { get; }
        public Chronology.WorldClock Clock { get; private set; } = new Chronology.WorldClock();
        public Character Player { get; private set; }
        public int CharacterCount => characters.Count;

        private WorldState(Guid id) => Id = id;

        internal static WorldState Create(string playerDefinition)
        {
            var world = new WorldState(Guid.NewGuid());
            world.Player = world.Register(Guid.NewGuid(), playerDefinition);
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
            Version = WorldSnapshot.CurrentVersion,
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
            if (snapshot.Version != WorldSnapshot.CurrentVersion && snapshot.Version != 1)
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
            return world;
        }
    }
}
