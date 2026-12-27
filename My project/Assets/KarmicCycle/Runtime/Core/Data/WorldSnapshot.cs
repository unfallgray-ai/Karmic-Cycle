using System;

namespace KarmicCycle.Core.Data
{
    // 传输对象只用于导入和导出，运行时不持有外部传入的引用。
    [Serializable]
    public sealed class WorldSnapshot
    {
        // 实验场沿用 v6。正式入口读 v7，写 v8。
        public const int CurrentVersion = 6;
        public const int LegacyConfiguredVersion = 7;
        public const int ConfiguredVersion = 8;
        public Progression.GrowthRules Growth;
        public Combat.BattleRules Rules;
        public Combat.BattleData Battle;
        public Causality.FactData[] History;
        public Social.NpcData[] Npcs;
        public Inventory.InventoryData Inventory;
        public Chronology.ClockSnapshot Clock;
        public int Version;
        public string WorldId;
        public string PlayerId;
        public CharacterData[] Characters;
    }

    [Serializable]
    public sealed class CharacterData
    {
        public string InstanceId;
        public string DefinitionId;
    }

    public readonly struct CharacterKey : IEquatable<CharacterKey>
    {
        public Guid WorldId { get; }
        public Guid InstanceId { get; }

        public CharacterKey(Guid worldId, Guid instanceId)
        {
            if (worldId == Guid.Empty || instanceId == Guid.Empty)
                throw new ArgumentException("世界和角色实例编号均不能为空。");
            WorldId = worldId;
            InstanceId = instanceId;
        }

        public bool Equals(CharacterKey other) =>
            WorldId == other.WorldId && InstanceId == other.InstanceId;
        public override bool Equals(object obj) => obj is CharacterKey key && Equals(key);
        public override int GetHashCode() => HashCode.Combine(WorldId, InstanceId);
    }

    public sealed class Character
    {
        public CharacterKey Key { get; }
        public string DefinitionId { get; }

        internal Character(CharacterKey key, string definitionId)
        {
            if (string.IsNullOrWhiteSpace(definitionId) || definitionId != definitionId.Trim())
                throw new ArgumentException("角色配置编号不能为空或带首尾空白。", nameof(definitionId));
            Key = key;
            DefinitionId = definitionId;
        }
    }
}
