using System;
using System.Linq;
using KarmicCycle.Core.Inventory;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public sealed class InventoryTests
    {
        private GameSession game;
        private PlayerInventory Pack => game.World.Inventory;
        private static readonly GroundPoint Origin = new GroundPoint(0,0);

        [SetUp]
        public void Start()
        {
            game = new GameSession();
            game.StartNew("hero");
        }

        [TearDown]
        public void End() => game.Dispose();

        private ItemStack Spawn(ItemSpec spec, int count = 1, string source = "source")
        {
            game.PlaceItem(Guid.NewGuid(), source, spec, Grade.Common, count, Origin);
            return Pack.Items.Single(i => i.Source == source);
        }

        private bool Move(ItemStack item, Place to, int count = 1) =>
            game.MoveItem(Guid.NewGuid(), game.World.Player.Key, item.Id, item.Location, to, count, Origin);

        [Test]
        public void HundredHerbsOccupyTwentyUnitsAndFiveKilograms()
        {
            var herbs = Spawn(ItemSpec.Herb, 101);
            Assert.Throws<ArgumentException>(() => Move(herbs, Place.Basket, 101));
            Assert.That(herbs.Count, Is.EqualTo(101));
            Move(herbs, Place.Basket, 100);
            Assert.That(Pack.Volume(Place.Basket), Is.EqualTo(2000));
            Assert.That(Pack.Grams(Place.Basket), Is.EqualTo(5000));
            Assert.That(Pack.CarriedGrams, Is.EqualTo(6700));
            Assert.Throws<ArgumentException>(() => Move(herbs, Place.Basket));
            Assert.That(herbs.Count, Is.EqualTo(1));
        }

        [Test]
        public void WeightCanRejectEvenWhenVolumeFits()
        {
            var ore = Spawn(ItemSpec.Ore, 2);
            Assert.Throws<ArgumentException>(() => Move(ore, Place.Basket, 2));
            Move(ore, Place.Basket);
            Assert.That(ore.Count, Is.EqualTo(1));
            Assert.That(Pack.Grams(Place.Basket), Is.EqualTo(16000));
            Assert.Throws<ArgumentException>(() => Move(ore, Place.Basket));
        }

        [Test]
        public void SplitMergeAndDropConserveQuantityAndOwnership()
        {
            var herbs = Spawn(ItemSpec.Herb, 12);
            Move(herbs, Place.Basket, 12);
            Move(herbs, Place.Bag, 3);
            Move(herbs, Place.Bag, 4);
            Assert.That(Pack.Items.Single(i => i.Location == Place.Bag).Count, Is.EqualTo(7));
            Move(herbs, Place.Ground, 2);
            var dropped = Pack.Items.Single(i => i.Location == Place.Ground);
            Assert.That(dropped.Owner, Is.EqualTo(game.World.Player.Key.InstanceId));
            Move(dropped, Place.Basket, 2);
            Assert.That(Pack.Items.Sum(i => i.Count), Is.EqualTo(12));
            Assert.That(Pack.Items.Count(), Is.EqualTo(2));
            Assert.That(herbs.Count, Is.EqualTo(5));
        }

        [Test]
        public void DifferentSourcesKeepIndependentBatches()
        {
            Move(Spawn(ItemSpec.Herb,1,"a"), Place.Basket);
            Move(Spawn(ItemSpec.Herb,1,"b"), Place.Basket);
            Assert.That(Pack.Items.Count(), Is.EqualTo(2));
            Assert.That(Pack.Volume(Place.Basket), Is.EqualTo(40));
        }

        [Test]
        public void EquipAndUnequipPreservePhysicalIdentityAndAvoidDoubleWeight()
        {
            var sword = Spawn(ItemSpec.Sword);
            var second = Spawn(ItemSpec.Sword,1,"second");
            var original = sword.Id;
            Assert.Throws<ArgumentException>(() => Move(sword, Place.Bag));
            Move(sword, Place.Basket);
            Move(second, Place.Basket);
            int weight = Pack.CarriedGrams;
            Move(sword, Place.Hand);
            Assert.Throws<ArgumentException>(() => Move(second, Place.Hand));
            Assert.That(Pack.CarriedGrams, Is.EqualTo(weight));
            Move(sword, Place.Basket);
            Assert.That(sword.Id, Is.EqualTo(original));
            Assert.That(Pack.Items.Count(), Is.EqualTo(2));
        }

        [Test]
        public void RetryAfterConsumptionAndRestoreDoesNotGrantAgain()
        {
            var item = Spawn(ItemSpec.Food);
            var player = game.World.Player.Key;
            Move(item, Place.Bag);
            var request = Guid.NewGuid();
            int notices = 0;
            game.Events.Subscribe<InventoryChanged>(_ => notices++);
            Assert.That(game.MoveItem(request, player, item.Id, Place.Bag, Place.Used, 1, Origin), Is.True);
            Assert.That(game.MoveItem(request, player, item.Id, Place.Bag, Place.Used, 1, Origin), Is.False);
            Assert.That(notices, Is.EqualTo(1));
            using var restored = new GameSession();
            restored.Events.Subscribe<InventoryChanged>(_ => notices++);
            restored.Restore(game.World.Capture());
            Assert.That(restored.MoveItem(request, player, item.Id, Place.Bag, Place.Used, 1, Origin), Is.False);
            Assert.That(restored.PlaceItem(Guid.NewGuid(), "source", ItemSpec.Food, Grade.Common, 1, Origin), Is.False);
            Assert.That(restored.World.Inventory.Items, Is.Empty);
            Assert.That(restored.World.Inventory.MealsUsed, Is.EqualTo(1));
            Assert.That(notices, Is.EqualTo(1));
        }

        [Test]
        public void OutOfRangeWrongActorPausedAndInvalidCountsCannotMove()
        {
            var item = Spawn(ItemSpec.Food, 2);
            var player = game.World.Player.Key;
            Assert.Throws<ArgumentException>(() => game.MoveItem(Guid.NewGuid(), player, item.Id,
                Place.Ground, Place.Basket, 1, new GroundPoint(1751,0)));
            Assert.Throws<ArgumentException>(() => game.MoveItem(Guid.NewGuid(), default, item.Id,
                Place.Ground, Place.Basket, 1, Origin));
            foreach (int count in new[] { -1, 0, 3, int.MaxValue })
                Assert.Throws<ArgumentException>(() => Move(item, Place.Bag, count));
            game.Pause();
            Assert.Throws<InvalidOperationException>(() => Move(item, Place.Basket));
            Assert.That(Pack.Items.Single().Count, Is.EqualTo(2));
        }

        [TestCase("source")]
        [TestCase("count")]
        [TestCase("world")]
        [TestCase("owner")]
        [TestCase("duplicate")]
        [TestCase("missing")]
        public void InvalidHistoryIsRejectedBeforeReplacingSession(string issue)
        {
            Move(Spawn(ItemSpec.Herb), Place.Basket);
            var data = game.World.Capture();
            var inventory = data.Inventory;
            switch (issue)
            {
                case "source": inventory.Operations[0].Definition = "unknown"; break;
                case "count": inventory.Operations[1].Count++; break;
                case "world": inventory.World = Guid.NewGuid().ToString("N"); break;
                case "owner": inventory.Player = Guid.NewGuid().ToString("N"); break;
                case "duplicate": inventory.Operations[1] = inventory.Operations[0]; break;
                case "missing": data.Inventory = null; break;
            }
            using var other = new GameSession();
            Assert.Throws<ArgumentException>(() => other.Restore(data));
            Assert.That(other.State, Is.EqualTo(SessionState.Ready));
            Assert.That(Pack.Items.Single().Count, Is.EqualTo(1));
        }
    }
}
