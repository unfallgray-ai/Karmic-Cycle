using System;
using System.Collections.Generic;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Data;
using NUnit.Framework;
using static KarmicCycle.Core.Chronology.WorldCalendar;

namespace KarmicCycle.Core.Tests
{
    public class ClockTests
    {
        private GameSession game;
        private WorldClock Clock => game.World.Clock;
        private CharacterKey Player => game.World.Player.Key;

        [SetUp]
        public void Start()
        {
            game = new GameSession();
            game.StartNew("test.hero");
        }

        [TearDown]
        public void Stop() => game.Dispose();

        [Test]
        public void MidnightChangesDayWithinSameBranch()
        {
            game.AdvanceTime(23 * 3600);
            Assert.That(Clock.Date.Branch, Is.EqualTo('子'));
            Assert.That(Clock.Date.Quarter, Is.EqualTo(1));
            game.AdvanceTime(3600);
            Assert.That(Clock.Date.Branch, Is.EqualTo('子'));
            Assert.That(Clock.Date.Quarter, Is.EqualTo(5));
            Assert.That(Clock.Date.Day, Is.EqualTo(2));
            game.AdvanceTime(3600);
            Assert.That(Clock.Date.Branch, Is.EqualTo('丑'));
            Assert.That(Clock.Date.Quarter, Is.EqualTo(1));
        }

        [Test]
        public void AllSeasonsAndYearRollover()
        {
            foreach (Season season in Enum.GetValues(typeof(Season)))
            {
                Assert.That(Clock.Date.Season, Is.EqualTo(season));
                game.AdvanceTime(3 * Month);
            }
            Assert.That(Clock.Date.YearInEra, Is.EqualTo(2));
            Assert.That(Clock.Date.Month, Is.EqualTo(1));
            Assert.That(Clock.Date.Day, Is.EqualTo(1));
        }

        [Test]
        public void PauseAndRestorePreserveFractionWithoutOfflineCatchup()
        {
            game.SetTimeRate(3);
            game.Tick(TimeSpan.FromMilliseconds(500));
            game.Pause();
            game.Tick(TimeSpan.FromDays(9));
            Assert.Throws<InvalidOperationException>(() => game.AdvanceTime(1));
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            Assert.That(next.World.Clock.Seconds, Is.EqualTo(1));
            next.Tick(TimeSpan.FromMilliseconds(500));
            Assert.That(next.World.Clock.Seconds, Is.EqualTo(3));
            game.Resume();
            game.Tick(TimeSpan.FromMilliseconds(500));
            Assert.That(Clock.Seconds, Is.EqualTo(3));
        }

        [Test]
        public void InterruptCommitsSameSecondAndLeavesLaterEventForRestore()
        {
            var ids = new List<string>();
            WorldSnapshot saved = null;
            game.Events.Subscribe<DeadlineReached>(e => { ids.Add(e.Id); saved ??= game.World.Capture(); });
            game.Schedule("z", Day);
            game.Schedule("a", Day, true);
            game.Schedule("later", Day + 1);
            game.Schedule("early", 1);
            var result = game.AdvanceTime(Years(100));
            Assert.That(result.Interrupted, Is.True);
            Assert.That(result.Elapsed, Is.EqualTo(Day));
            CollectionAssert.AreEqual(new[] { "early","a","z" }, ids);
            using var next = new GameSession();
            next.Restore(saved);
            Assert.That(next.World.Clock.PendingCount, Is.EqualTo(1));
            Assert.That(next.Schedule("a", Day, true), Is.False);
            Assert.Throws<ArgumentException>(() => next.Schedule("a", Day + 2));
            next.Events.Subscribe<DeadlineReached>(e => ids.Add(e.Id));
            next.AdvanceTime(Year);
            CollectionAssert.AreEqual(new[] { "early","a","z","later" }, ids);
            Assert.That(next.World.Clock.HasSettled("later"), Is.True);
        }

        [Test]
        public void LifespanStopsAtActualCutoffAndRestoresIndependently()
        {
            game.TrackLife(Player, Years(15), Years(18), Years(100));
            game.Schedule("warning", Years(90), true);
            game.AdvanceTime(Years(200));
            Assert.That(Clock.Life(Player).AgeSeconds, Is.EqualTo(Years(105)));
            Assert.That(Clock.Life(Player).SpentSeconds, Is.EqualTo(Years(108)));
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            var result = next.AdvanceTime(Years(20));
            Assert.That(result.Elapsed, Is.EqualTo(Years(10)));
            Assert.That(result.Interrupted, Is.True);
            Assert.That(next.World.Clock.Life(Player).RemainingSeconds, Is.Zero);
            Assert.That(next.Tick(TimeSpan.FromSeconds(1)).Elapsed, Is.Zero);
        }

        [Test]
        public void TwoErasKeepLastSecondAndImmortalAge()
        {
            Assert.That(Era, Is.EqualTo(12441600000L));
            game.TrackLife(Player, 7, 4, null);
            game.AdvanceTime(Years(2 * Era) - 1);
            Assert.That(Clock.Date.EraIndex, Is.EqualTo(1));
            Assert.That(Clock.Date.YearInEra, Is.EqualTo(Era));
            Assert.That(Clock.Date.Second, Is.EqualTo(59));
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            next.AdvanceTime(1);
            var clock = next.World.Clock;
            Assert.That(clock.Date.EraIndex, Is.EqualTo(2));
            Assert.That(clock.Date.YearInEra, Is.EqualTo(1));
            Assert.That(clock.Life(Player).Immortal, Is.True);
            Assert.That(clock.Life(Player).SpentSeconds, Is.EqualTo(4));
            Assert.That(clock.Life(Player).AgeSeconds, Is.EqualTo(Years(2 * Era) + 7));
        }

        [Test]
        public void RejectsOverflowWithoutConsumingPendingEvents()
        {
            game.Schedule("last", Limit - 1);
            game.AdvanceTime(Limit - 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => game.AdvanceTime(2));
            Assert.That(Clock.PendingCount, Is.EqualTo(1));
            game.AdvanceTime(1);
            Assert.That(Clock.Date.YearsElapsed, Is.EqualTo(long.MaxValue));
            Assert.That(Clock.HasSettled("last"), Is.True);
        }

        [Test]
        public void LegacyWorldStartsAtZeroAndWritesCurrentVersion()
        {
            var old = game.World.Capture();
            old.Version = 1;
            old.Inventory = null;
            old.Clock = null;
            using var next = new GameSession();
            next.Restore(old);
            Assert.That(next.World.Clock.Seconds, Is.Zero);
            Assert.That(next.World.Capture().Version, Is.EqualTo(WorldSnapshot.CurrentVersion));
        }

        [TestCase("calendar")]
        [TestCase("fraction")]
        [TestCase("future")]
        [TestCase("duplicate")]
        [TestCase("unknown")]
        [TestCase("date")]
        public void BadClockIsRejectedAtomically(string defect)
        {
            game.Schedule("item", Day);
            game.TrackLife(Player, 1, 2, 3);
            var data = game.World.Capture();
            var c = data.Clock;
            switch (defect)
            {
                case "calendar": c.CalendarVersion++; break;
                case "fraction": c.FractionTicks = 10000000; break;
                case "future": c.Reminders[0].Settled = true; break;
                case "duplicate": c.Reminders = new[] { c.Reminders[0], c.Reminders[0] }; break;
                case "unknown": c.Lives[0].CharacterId = Guid.NewGuid().ToString("N"); break;
                case "date": c.Now.SecondOfYear = Year; break;
            }
            using var next = new GameSession();
            Assert.Throws<ArgumentException>(() => next.Restore(data));
            Assert.That(next.World, Is.Null);
            next.Restore(game.World.Capture());
            Assert.That(next.World.Clock.PendingCount, Is.EqualTo(1));
        }
    }
}
