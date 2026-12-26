using System;
using System.Linq;
using KarmicCycle.Core.Causality;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public sealed class EventJournalTests
    {
        private GameSession game;
        private CharacterKey person;
        private EventJournal Log => game.World.Journal;
        private static readonly GroundPoint Away = new GroundPoint(0,-2000);

        [SetUp]
        public void Start()
        {
            game = new GameSession();
            game.StartNew("test.hero");
            person = new CharacterKey(game.World.Id, Guid.NewGuid());
            game.RegisterNpc(person, Role.Traveller);
        }

        [TearDown]
        public void End() => game.Dispose();

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void VisitRequiresChoiceDepartureElapsedTimeAndSamePerson(Interaction choice)
        {
            bool rescued = choice == Interaction.Help;
            game.Interact(person, default, Interaction.Greet);
            Assert.That(game.BeginPracticeTrial(person,Away), Is.False);
            game.Interact(person, default, choice);
            Assert.That(game.BeginPracticeTrial(person,default), Is.False);
            Assert.That(game.BeginPracticeTrial(person,Away), Is.True);
            Assert.That(game.BeginPracticeTrial(person,Away), Is.False);
            game.AdvanceTime(3599);
            game.Interact(person,default,Interaction.Greet);
            Assert.That(Log.Has(person,FactKind.Revisited), Is.False);
            game.AdvanceTime(WorldCalendar.Years(WorldCalendar.Era));
            Assert.That(Log.Get(person,FactKind.PracticeFinished).At, Is.EqualTo(3600));
            var another = new CharacterKey(game.World.Id, Guid.NewGuid());
            game.RegisterNpc(another,Role.Traveller);
            game.Interact(another,default,Interaction.Greet);
            Assert.That(Log.Has(person,FactKind.Revisited), Is.False);
            game.Interact(person,default,Interaction.Greet);
            Assert.That(Log.Has(person,FactKind.ShortcutLearned), Is.EqualTo(rescued));
            Assert.That(Log.Has(person,FactKind.Recognized), Is.EqualTo(!rescued));
            var outcome = Log.History.Last();
            var chain = Log.Trace(outcome.Id).Reverse().Select(f => f.Kind);
            CollectionAssert.AreEqual(new[] { FactKind.Met, rescued ? FactKind.Help : FactKind.Left,
                rescued ? FactKind.Freed : FactKind.StillTrapped, FactKind.PracticeStarted,
                FactKind.PracticeFinished, FactKind.Revisited, rescued ? FactKind.ShortcutLearned : FactKind.Recognized }, chain);
            var ids = Log.History.Select(f => f.Id).ToArray();
            using var restored = new GameSession();
            restored.Restore(game.World.Capture());
            restored.Interact(person,default,Interaction.Greet);
            CollectionAssert.AreEqual(ids, restored.World.Journal.History.Select(f => f.Id));
        }

        [Test]
        public void InterruptedAdvanceCanResumeAfterSnapshotWithoutEarlyOrDuplicateOutcome()
        {
            game.Interact(person,default,Interaction.Help);
            game.BeginPracticeTrial(person,Away);
            game.Schedule("break",1200,true);
            game.Schedule("end",3600);
            var result = game.AdvanceTime(7200);
            Assert.That(result.Elapsed,Is.EqualTo(1200));
            Assert.That(Log.Has(person,FactKind.PracticeFinished),Is.False);
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            next.Pause();
            next.Tick(TimeSpan.FromHours(5));
            next.Resume();
            WorldSnapshot observed = null;
            next.Events.Subscribe<DeadlineReached>(_ => observed = next.World.Capture());
            next.AdvanceTime(2400);
            Assert.That(observed.History.Count(row => row.Kind == FactKind.PracticeFinished), Is.EqualTo(1));
            Assert.That(observed.History.Any(row => row.Kind == FactKind.ShortcutLearned), Is.False);
        }

        [Test]
        public void LegacyImportUsesOnlyKnownOutcomes()
        {
            game.Interact(person,default,Interaction.Help);
            game.AdvanceTime(WorldCalendar.Day);
            var old = game.World.Capture();
            old.Version = 4;
            old.History = null;
            using var next = new GameSession();
            next.Restore(old);
            Assert.That(next.World.Journal.History.All(f => f.Imported), Is.True);
            Assert.That(next.World.Journal.Has(person,FactKind.Freed),Is.True);
            Assert.That(next.World.Journal.Has(person,FactKind.ShortcutLearned),Is.False);
            next.BeginPracticeTrial(person,Away);
            using var again = new GameSession();
            again.Restore(next.World.Capture());
            again.AdvanceTime(3600);
            again.Interact(person,default,Interaction.Greet);
            Assert.That(again.World.Journal.Has(person,FactKind.ShortcutLearned),Is.True);
        }

        [TestCase("loop")]
        [TestCase("identity")]
        [TestCase("person")]
        [TestCase("time")]
        [TestCase("outcome")]
        [TestCase("early")]
        [TestCase("branch")]
        [TestCase("missing")]
        public void InvalidHistoryRejectedBeforeSessionStart(string defect)
        {
            game.Interact(person,default,Interaction.Help);
            game.BeginPracticeTrial(person,Away);
            game.AdvanceTime(7200);
            game.Interact(person,default,Interaction.Greet);
            var snapshot = game.World.Capture();
            var rows = snapshot.History;
            switch (defect)
            {
                case "loop": rows[1].Parent = rows[1].Id; break;
                case "identity": rows[1].Id = rows[0].Id; break;
                case "person": rows[0].Person = snapshot.PlayerId; break;
                case "time": rows[6].At.SecondOfYear++; break;
                case "outcome": snapshot.History = rows.Take(6).ToArray(); break;
                case "early": rows[4].At.SecondOfYear--; break;
                case "branch": rows[6].Kind = FactKind.Recognized; break;
                case "missing": snapshot.History = rows.Take(4).ToArray(); break;
            }
            using var next = new GameSession();
            Assert.Throws<ArgumentException>(() => next.Restore(snapshot));
            Assert.That(next.World, Is.Null);
            next.Restore(game.World.Capture());
            Assert.That(next.World.Journal.Has(person,FactKind.ShortcutLearned),Is.True);
        }
    }
}
