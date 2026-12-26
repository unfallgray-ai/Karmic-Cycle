using System;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;

namespace KarmicCycle.Core
{
    public sealed partial class GameSession
    {
        public Npc RegisterNpc(CharacterKey key, Role role)
        {
            Require(SessionState.Running);
            if (key.WorldId != World.Id || key.Equals(World.Player.Key))
                throw new ArgumentException("人物不属于当前世界或与主角重复。");
            var definition = NpcRoster.Definition(role);
            var known = World.Npcs.Find(key);
            if (known != null && known.Role == role) return known;
            if (World.TryGet(key, out _)) throw new ArgumentException("人物编号已占用。");
            var actor = World.Register(key.InstanceId, definition);
            var npc = World.Npcs.Add(key, role);
            Events.Publish(new CharacterRegistered(actor));
            return npc;
        }

        public bool BeginPracticeTrial(CharacterKey traveller, GroundPoint foot)
        {
            Require(SessionState.Running);
            return World.Battle == null && World.Journal.Begin(World.Npcs.Find(traveller), World.Clock.Seconds, foot);
        }

        public bool Interact(CharacterKey target, GroundPoint foot, Interaction action, Guid ration = default)
        {
            Require(SessionState.Running);
            var npc = World.Npcs.Find(target);
            if (npc == null || !foot.InReach(npc.Pose(World.Clock.Date).Point))
                throw new ArgumentException("目标不在交互范围内。");
            ItemOperation gift = default;
            switch (action)
            {
                case Interaction.Greet:
                    break;
                case Interaction.Help:
                case Interaction.Leave:
                    if (npc.Role != Role.Traveller) throw new ArgumentException("目标不是受困行人。");
                    if (npc.Decision != Decision.Undecided) return false;
                    npc.Decision = action == Interaction.Help ? Decision.Helped : Decision.Left;
                    break;
                case Interaction.GiveFood:
                    if (npc.Gift != null) return false;
                    var item = System.Linq.Enumerable.FirstOrDefault(World.Inventory.Items, i => i.Id == ration);
                    if (item == null) throw new ArgumentException("找不到随身干粮。");
                    gift = new ItemOperation
                    {
                        Request = Guid.NewGuid().ToString("N"), Stack = ration.ToString("N"),
                        From = item.Location, To = Place.Gift, Recipient = target.InstanceId.ToString("N"),
                        X = foot.X, Z = foot.Z, Count = 1
                    };
                    World.Inventory.Apply(gift);
                    npc.Gift = World.Inventory.GiftFor(target.InstanceId);
                    break;
                default: throw new ArgumentException("未知交互。");
            }
            // 先提交双方状态，保证任何通知回调里的快照都包含完整交接。
            npc.LastContact = World.Clock.Seconds;
            World.Journal.Contact(npc, action, World.Clock.Seconds, foot);
            if (action == Interaction.GiveFood) Events.Publish(new InventoryChanged(gift));
            Events.Publish(new InteractionCompleted(target, action));
            return true;
        }
    }
}
