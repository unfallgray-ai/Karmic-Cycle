using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Data;

namespace KarmicCycle.Core.Inventory
{
    public sealed class PlayerInventory
    {
        private readonly Dictionary<Guid, ItemStack> items = new Dictionary<Guid, ItemStack>();
        private readonly Dictionary<Guid, ItemStack> gifts = new Dictionary<Guid, ItemStack>();
        internal IEnumerable<ItemStack> Gifts => gifts.Values;
        internal ItemStack GiftFor(Guid recipient) => gifts[recipient];
        private readonly Dictionary<string, ItemOperation> origins = new Dictionary<string, ItemOperation>();
        private readonly Dictionary<Guid, ItemOperation> requests = new Dictionary<Guid, ItemOperation>();
        private readonly List<ItemOperation> history = new List<ItemOperation>();
        private readonly CharacterKey player;

        internal PlayerInventory(CharacterKey owner) => player = owner;
        public IEnumerable<ItemStack> Items => items.Values;
        public int MealsUsed { get; private set; }
        internal bool HerbUsed { get; private set; }
        public bool HasSource(string source) => origins.ContainsKey(source);
        public int Volume(Place place) => Items.Where(i => i.Location == place).Sum(i => i.Count * i.Spec.Volume);
        public int Grams(Place place) => Items.Where(i => i.Location == place).Sum(i => i.Count * i.Spec.Grams);
        public int CarriedGrams => 1700 + Grams(Place.Bag) + Grams(Place.Basket) + Grams(Place.Hand);
        public static int MaxVolume(Place place) => place == Place.Basket ? 2000 : place == Place.Bag ? 800 : 0;
        public static int MaxGrams(Place place) => place == Place.Basket ? 30000 : place == Place.Bag ? 8000 : 0;
        public static int SuggestedGrams(Place place) => place == Place.Basket ? 20000 : place == Place.Bag ? 5000 : 0;

        private static Guid Parse(string text)
        {
            if (!Guid.TryParseExact(text, "N", out var id) || id == Guid.Empty)
                throw new ArgumentException("无效物品或交接编号。");
            return id;
        }

        internal bool Apply(ItemOperation op)
        {
            op.Stack ??= "";
            op.Recipient ??= "";
            if (op.To != Place.Gift && op.Recipient.Length != 0)
                throw new ArgumentException("非交接操作不能指定收礼人。");
            op.Source ??= "";
            op.Definition ??= "";
            var request = Parse(op.Request);
            if (requests.TryGetValue(request, out var previous))
            {
                if (!previous.Equals(op)) throw new ArgumentException("同一交接编号对应不同操作。");
                return false;
            }
            if (op.Count <= 0) throw new ArgumentException("物品数量必须为正数。");
            var point = new GroundPoint(op.X, op.Z);
            if (op.From == 0)
            {
                if (string.IsNullOrWhiteSpace(op.Source) || op.Source != op.Source.Trim() ||
                    op.To != Place.Ground || !string.IsNullOrEmpty(op.Stack) ||
                    (op.Quality != Grade.Common && op.Quality != Grade.Fine))
                    throw new ArgumentException("物品来源或品质无效。");
                var spec = ItemSpec.Resolve(op.Definition);
                if ((op.Source == Combat.Battle.Reward || spec == ItemSpec.SpiritHerb) &&
                    (op.Source != Combat.Battle.Reward || spec != ItemSpec.SpiritHerb || op.Count != 1))
                    throw new ArgumentException("灵草来源或数量无效。");
                if (spec.Equippable && op.Count != 1) throw new ArgumentException("装备必须逐件登记。");
                if (origins.TryGetValue(op.Source, out var origin))
                {
                    op.Request = origin.Request;
                    if (!origin.Equals(op)) throw new ArgumentException("同一来源的物品记录冲突。");
                    return false;
                }
                origins.Add(op.Source, op);
                items.Add(request, new ItemStack(request, op.Source, spec, op.Quality, op.Count, point));
            }
            else Move(request, op, point);

            history.Add(op);
            requests.Add(request, op);
            return true;
        }

        private void Move(Guid request, ItemOperation op, GroundPoint actor)
        {
            if (!string.IsNullOrEmpty(op.Source) || !string.IsNullOrEmpty(op.Definition) || op.Quality != 0 ||
                !items.TryGetValue(Parse(op.Stack), out var item) || item.Location != op.From ||
                op.Count > item.Count || op.From == op.To)
                throw new ArgumentException("物品位置或数量已变化。");
            if (op.From == Place.Ground && !actor.InReach(item.Point))
                throw new ArgumentException("离物品太远。");
            if (op.From != Place.Ground && item.Owner != player.InstanceId)
                throw new ArgumentException("无权操作此物品。");

            Guid recipient = Guid.Empty;
            switch (op.To)
            {
                case Place.Gift:
                    recipient = Parse(op.Recipient);
                    if (recipient == player.InstanceId || gifts.ContainsKey(recipient) ||
                        !item.Spec.Edible || op.Count != 1 || (op.From != Place.Bag && op.From != Place.Basket))
                        throw new ArgumentException("仅可交给对方一份随身干粮。");
                    break;
                case Place.Hand:
                    if (!item.Spec.Equippable || op.From == Place.Ground)
                        throw new ArgumentException("请先收起可装备的武器。");
                    if (Items.Any(i => i.Location == Place.Hand)) throw new ArgumentException("请先卸下手中装备。");
                    break;
                case Place.Basket:
                case Place.Bag:
                    if (op.To == Place.Bag && item.Spec.Equippable) throw new ArgumentException("布包开口放不下木剑。");
                    if (Volume(op.To) + (long)item.Spec.Volume * op.Count > MaxVolume(op.To))
                        throw new ArgumentException("容器剩余空间不足。");
                    if (Grams(op.To) + (long)item.Spec.Grams * op.Count > MaxGrams(op.To))
                        throw new ArgumentException("超过容器极限承重。");
                    break;
                case Place.Cultivation:
                    if (HerbUsed || item.Spec != ItemSpec.SpiritHerb || op.Count != 1 ||
                        (op.From != Place.Bag && op.From != Place.Basket) || !Combat.Battle.AtCamp(actor))
                        throw new ArgumentException("修炼消耗记录无效。");
                    break;
                case Place.Used:
                    if (!item.Spec.Edible || op.From == Place.Ground || op.Count != 1)
                        throw new ArgumentException("只能食用一份已携带的干粮。");
                    if (MealsUsed == int.MaxValue) throw new ArgumentException("食用记录已满。");
                    break;
                case Place.Ground:
                    break;
                default:
                    throw new ArgumentException("未知物品位置。");
            }

            // 全部条件通过后再扣源。仅同源同归属批次合并，重要实物始终保留原编号。
            var point = op.To == Place.Ground ? actor : default;
            var dest = Items.FirstOrDefault(i => i.Source == item.Source && i.Location == op.To &&
                i.Owner == player.InstanceId && i.Point.X == point.X && i.Point.Z == point.Z);
            bool whole = op.Count == item.Count;
            if (whole) items.Remove(item.Id);
            else item.Count -= op.Count;
            if (op.To == Place.Used) MealsUsed++;
            else if (op.To == Place.Cultivation) HerbUsed = true;
            else if (dest != null) dest.Count += op.Count;
            else
            {
                var moved = whole ? item : new ItemStack(request, item.Source, item.Spec, item.Quality, op.Count, point);
                moved.Location = op.To;
                moved.Point = point;
                moved.Owner = op.To == Place.Gift ? recipient : player.InstanceId;
                if (op.To == Place.Gift) gifts.Add(recipient, moved);
                else items.Add(moved.Id, moved);
            }
        }

        internal InventoryData Capture() => new InventoryData
        {
            Version = 1, World = player.WorldId.ToString("N"), Player = player.InstanceId.ToString("N"),
            Operations = history.ToArray()
        };

        internal static PlayerInventory Restore(CharacterKey player, InventoryData data)
        {
            if (data?.Version != 1 || data.Operations == null || Parse(data.World) != player.WorldId ||
                Parse(data.Player) != player.InstanceId)
                throw new ArgumentException("行囊记录缺失、版本或归属不匹配。");
            var inventory = new PlayerInventory(player);
            foreach (var op in data.Operations)
                if (!inventory.Apply(op)) throw new ArgumentException("行囊中存在重复交接。");
            return inventory;
        }
    }
}
