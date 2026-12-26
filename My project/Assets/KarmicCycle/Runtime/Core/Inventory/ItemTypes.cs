using System;

namespace KarmicCycle.Core.Inventory
{
    // 格数以百分之一格计，重量以克计。练习场暂用固定的两个随身容器。
    public enum Place { Ground = 1, Basket, Bag, Hand, Used, Gift, Cultivation }
    public enum Grade { Common = 1, Fine }

    public sealed class ItemSpec
    {
        public string Id { get; }
        public string Name { get; }
        public int Volume { get; }
        public int Grams { get; }
        public bool Equippable { get; }
        public bool Edible { get; }

        private ItemSpec(string id, string name, int volume, int grams, bool weapon = false, bool food = false)
        {
            Id = id;
            Name = name;
            Volume = volume;
            Grams = grams;
            Equippable = weapon;
            Edible = food;
        }

        public static readonly ItemSpec Herb = new ItemSpec("herb", "草药", 20, 50);
        public static readonly ItemSpec SpiritHerb = new ItemSpec("spirit_herb", "灵草", 20, 50);
        public static readonly ItemSpec Food = new ItemSpec("ration", "干粮", 50, 250, food: true);
        public static readonly ItemSpec Sword = new ItemSpec("wood_sword", "木剑", 400, 650, weapon: true);
        public static readonly ItemSpec Ore = new ItemSpec("ore", "矿石", 1000, 16000);

        public static ItemSpec Resolve(string id)
        {
            if (id == Herb.Id) return Herb;
            if (id == SpiritHerb.Id) return SpiritHerb;
            if (id == Food.Id) return Food;
            if (id == Sword.Id) return Sword;
            if (id == Ore.Id) return Ore;
            throw new ArgumentException("未知物品配置。");
        }
    }

    public readonly struct GroundPoint
    {
        public int X { get; }
        public int Z { get; }
        public GroundPoint(int xMillimetres, int zMillimetres)
        {
            X = xMillimetres;
            Z = zMillimetres;
        }

        public double DistanceSquared(GroundPoint other)
        {
            double dx = (double)X - other.X, dz = (double)Z - other.Z;
            return dx * dx + dz * dz;
        }

        public bool InReach(GroundPoint other) => DistanceSquared(other) <= 1750 * 1750;
    }

    public sealed class ItemStack
    {
        public Guid Id { get; }
        public string Source { get; }
        public ItemSpec Spec { get; }
        public Grade Quality { get; }
        public int Count { get; internal set; }
        public Place Location { get; internal set; }
        public GroundPoint Point { get; internal set; }
        public Guid Owner { get; internal set; }

        internal ItemStack(Guid id, string source, ItemSpec spec, Grade quality, int count, GroundPoint point)
        {
            Id = id;
            Source = source;
            Spec = spec;
            Quality = quality;
            Count = count;
            Point = point;
            Location = Place.Ground;
        }
    }

    // v1 按成功操作顺序保存。拆出的新批次沿用本次交接编号，恢复时无需重新生成。
    [Serializable]
    public sealed class InventoryData
    {
        public int Version;
        public string World, Player;
        public ItemOperation[] Operations;
    }

    [Serializable]
    public struct ItemOperation
    {
        public string Request, Source, Definition, Stack, Recipient;
        public Grade Quality;
        public Place From, To;
        public int Count, X, Z;
    }

    public readonly struct InventoryChanged : Foundation.ISessionEvent
    {
        public ItemOperation Operation { get; }
        internal InventoryChanged(ItemOperation operation) => Operation = operation;
    }
}
