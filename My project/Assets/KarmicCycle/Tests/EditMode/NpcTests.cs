using System;
using System.Linq;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public sealed class NpcTests
    {
        private GameSession game;
        private Npc traveller;
        private CharacterKey Key() => new CharacterKey(game.World.Id, Guid.NewGuid());

        [SetUp]
        public void Setup()
        {
            game = new GameSession();
            game.StartNew("hero");
            traveller = game.RegisterNpc(Key(), Role.Traveller);
        }

        [TearDown]
        public void Stop() => game.Dispose();

        [Test]
        public void StableRegistrationAndForeignKeyProtection()
        {
            Assert.That(game.RegisterNpc(traveller.Key, Role.Traveller), Is.SameAs(traveller));
            Assert.Throws<ArgumentException>(() => game.RegisterNpc(traveller.Key, Role.Herbalist));
            Assert.Throws<ArgumentException>(() => game.RegisterNpc(game.World.Player.Key, Role.Traveller));
            Assert.Throws<ArgumentException>(() => game.Interact(new CharacterKey(Guid.NewGuid(),
                traveller.Key.InstanceId), default, Interaction.Help));
            Assert.That(game.World.CharacterCount, Is.EqualTo(2));
        }

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void GreetingDoesNotDecideAndChoiceSurvivesTimeAndReload(Interaction action)
        {
            game.Interact(traveller.Key, default, Interaction.Greet);
            Assert.That(traveller.Decision, Is.EqualTo(Decision.Undecided));
            game.AdvanceTime(11);
            Assert.That(game.Interact(traveller.Key, default, action), Is.True);
            Assert.That(game.Interact(traveller.Key, default, Interaction.Help), Is.False);
            Assert.That(game.Interact(traveller.Key, default, Interaction.Leave), Is.False);
            game.AdvanceTime(WorldCalendar.Day);
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            var npc = next.World.Npcs.Find(traveller.Key);
            Assert.That(npc.LastContact, Is.EqualTo(11));
            Assert.That(npc.Freed, Is.EqualTo(action == Interaction.Help));
            Assert.That(npc.Decision, Is.EqualTo(action == Interaction.Help ? Decision.Helped : Decision.Left));
        }

        [Test]
        public void RangePauseAndWrongRoleCannotWriteMemory()
        {
            var other = game.RegisterNpc(Key(), Role.Herbalist);
            Assert.Throws<ArgumentException>(() => game.Interact(other.Key, default, Interaction.Help));
            Assert.Throws<ArgumentException>(() => game.Interact(traveller.Key, new GroundPoint(0,-251), Interaction.Leave));
            game.Pause();
            Assert.Throws<InvalidOperationException>(() => game.Interact(traveller.Key, default, Interaction.Help));
            Assert.That(traveller.Met || other.Met, Is.False);
        }

        [Test]
        public void RoutineUsesActualClockCutoffAndRepeatsAfterLongJump()
        {
            var npc = game.RegisterNpc(Key(), Role.Herbalist);
            NpcPose Pose() => npc.Pose(game.World.Clock.Date);
            Assert.That(Pose().Activity, Is.EqualTo(Routine.Home));
            game.Schedule("halt", 8*3600 + 1800 + 150, true);
            game.AdvanceTime(WorldCalendar.Day);
            Assert.That(Pose().Point.Z, Is.EqualTo(-2600));
            Assert.That(Pose().Activity, Is.EqualTo(Routine.Outbound));
            game.AdvanceTime(150);
            Assert.That(Pose().Activity, Is.EqualTo(Routine.Gathering));
            Assert.Throws<ArgumentException>(() => game.Interact(npc.Key, default, Interaction.Greet));
            game.AdvanceTime(WorldCalendar.Years(WorldCalendar.Era));
            Assert.That(Pose().Point.Z, Is.EqualTo(-4400));
            game.AdvanceTime(18*3600 - game.World.Clock.Date.SecondOfDay);
            Assert.That(Pose().Activity, Is.EqualTo(Routine.Returning));
            game.AdvanceTime(300);
            Assert.That(Pose().Activity, Is.EqualTo(Routine.Home));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void GiftMovesOwnershipBeforeNotificationAndCannotRepeat(int count)
        {
            var food = Guid.NewGuid();
            game.PlaceItem(food, "test", ItemSpec.Food, Grade.Fine, count, default);
            Assert.Throws<ArgumentException>(() => game.Interact(traveller.Key, default, Interaction.GiveFood, food));
            game.MoveItem(Guid.NewGuid(), game.World.Player.Key, food, Place.Ground, Place.Bag, count, default);
            WorldSnapshot saved = null;
            game.Events.Subscribe<InventoryChanged>(_ => saved = game.World.Capture());
            game.Interact(traveller.Key, default, Interaction.GiveFood, food);
            Assert.That(traveller.Gift.Id == food, Is.EqualTo(count == 1));
            using var next = new GameSession();
            next.Restore(saved);
            var npc = next.World.Npcs.Find(traveller.Key);
            Assert.That(npc.Gift.Owner, Is.EqualTo(npc.Key.InstanceId));
            Assert.That(npc.Gift.Id, Is.EqualTo(traveller.Gift.Id));
            Assert.That(npc.Gift.Quality, Is.EqualTo(Grade.Fine));
            Assert.That(npc.Gift.Source, Is.EqualTo("test"));
            Assert.That(npc.Decision, Is.EqualTo(Decision.Undecided));
            Assert.That(next.Interact(npc.Key, default, Interaction.GiveFood, food), Is.False);
            Assert.That(next.World.Inventory.Items.Sum(i => i.Count), Is.EqualTo(count-1));
            Assert.That(next.World.Inventory.MealsUsed, Is.Zero);
        }

        [TestCase("missing")]
        [TestCase("duplicate")]
        [TestCase("clock")]
        [TestCase("role")]
        [TestCase("gift")]
        public void InconsistentReferencesFailWithoutChangingLiveSession(string issue)
        {
            var food = Guid.NewGuid();
            game.PlaceItem(food, "ration", ItemSpec.Food, Grade.Common, 1, default);
            game.MoveItem(Guid.NewGuid(), game.World.Player.Key, food, Place.Ground, Place.Bag, 1, default);
            game.Interact(traveller.Key, default, Interaction.GiveFood, food);
            var saved = game.World.Capture();
            var row = saved.Npcs.Single();
            switch (issue)
            {
                case "missing": saved.Npcs = Array.Empty<NpcData>(); break;
                case "duplicate": saved.Npcs = new[] {row, row}; break;
                case "clock": row.LastContact.SecondOfYear++; break;
                case "role": row.Role = Role.Herbalist; break;
                case "gift": saved.Inventory.Operations[2].Recipient = Guid.NewGuid().ToString("N"); break;
            }
            using var next = new GameSession();
            Assert.Throws<ArgumentException>(() => next.Restore(saved));
            Assert.That(next.World, Is.Null);
            Assert.That(traveller.Gift.Id, Is.EqualTo(food));
        }
    }
}
