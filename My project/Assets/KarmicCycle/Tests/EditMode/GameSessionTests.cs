using System;
using System.Collections.Generic;
using System.Linq;
using KarmicCycle.Core.Data;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public class GameSessionTests
    {
        [Test]
        public void LifecycleReportsCommittedStatesAndClosesSubscriptions()
        {
            var game = new GameSession();
            var states = new List<SessionState>();
            game.Events.Subscribe<StateChanged>(change => states.Add(game.State));
            Assert.Throws<InvalidOperationException>(() => game.Pause());
            Assert.Throws<ArgumentException>(() => game.StartNew(" "));
            Assert.That(game.World, Is.Null);
            game.StartNew("hero");
            Assert.Throws<InvalidOperationException>(() => game.StartNew("hero"));
            game.Pause();
            Assert.Throws<InvalidOperationException>(() => game.RegisterCharacter(game.World.Player.Key, "hero"));
            game.Resume();
            game.Dispose();
            game.Dispose();
            Assert.That(states, Is.EqualTo(new[] { SessionState.Running, SessionState.Paused,
                SessionState.Running, SessionState.Stopped }));
            Assert.That(game.World, Is.Null);
            Assert.Throws<ObjectDisposedException>(() => game.Resume());
            Assert.Throws<ObjectDisposedException>(() => game.Events.Subscribe<StateChanged>(_ => { }));
        }

        [Test]
        public void RegistrationIsIdempotentAndWorldScoped()
        {
            using var game = new GameSession();
            game.StartNew("hero");
            var events = new List<Guid>();
            game.Events.Subscribe<CharacterRegistered>(e => events.Add(e.EventId));
            var key = new CharacterKey(game.World.Id, Guid.NewGuid());
            var npc = game.RegisterCharacter(key, "villager");
            Assert.That(game.RegisterCharacter(key, "villager"), Is.SameAs(npc));
            Assert.Throws<ArgumentException>(() => game.RegisterCharacter(key, "other"));
            game.RegisterCharacter(new CharacterKey(game.World.Id, Guid.NewGuid()), "villager");
            var foreign = new CharacterKey(Guid.NewGuid(), key.InstanceId);
            Assert.Throws<ArgumentException>(() => game.RegisterCharacter(foreign, "villager"));
            Assert.That(game.World.TryGet(foreign, out _), Is.False);
            Assert.That(game.World.CharacterCount, Is.EqualTo(3));
            Assert.That(events.Count, Is.EqualTo(2));
            Assert.That(events.Distinct().Count(), Is.EqualTo(2));
        }

        [Test]
        public void PausedSnapshotRestoresIdentitiesWithoutSharingMutableDataOrReplayingEvents()
        {
            using var game = new GameSession();
            game.StartNew("hero");
            var key = new CharacterKey(game.World.Id, Guid.NewGuid());
            game.RegisterCharacter(key, "npc");
            game.Pause();
            var snapshot = game.World.Capture();
            Array.Reverse(snapshot.Characters);
            using var restored = new GameSession();
            int replayed = 0;
            restored.Events.Subscribe<CharacterRegistered>(_ => replayed++);
            restored.Restore(snapshot);
            foreach (var row in snapshot.Characters) row.DefinitionId = "modified";
            Assert.That(restored.State, Is.EqualTo(SessionState.Running));
            Assert.That(restored.World.Player.Key, Is.EqualTo(game.World.Player.Key));
            Assert.That(game.World.Player.DefinitionId, Is.EqualTo("hero"));
            Assert.That(restored.World.TryGet(key, out var npc), Is.True);
            Assert.That(npc.DefinitionId, Is.EqualTo("npc"));
            Assert.That(replayed, Is.Zero);
        }

        [TestCase("version")]
        [TestCase("world")]
        [TestCase("missingPlayer")]
        [TestCase("duplicate")]
        [TestCase("emptyId")]
        [TestCase("definition")]
        [TestCase("nullRow")]
        [TestCase("missingList")]
        public void InvalidSnapshotLeavesSessionReadyForRetry(string defect)
        {
            using var source = new GameSession();
            source.StartNew("hero");
            var data = source.World.Capture();
            var row = data.Characters[0];
            switch (defect)
            {
                case "version": data.Version++; break;
                case "world": data.WorldId = "broken"; break;
                case "missingPlayer": data.PlayerId = Guid.NewGuid().ToString("N"); break;
                case "duplicate": data.Characters = new[] { row, row }; break;
                case "emptyId": row.InstanceId = Guid.Empty.ToString("N"); break;
                case "definition": row.DefinitionId = ""; break;
                case "nullRow": data.Characters[0] = null; break;
                case "missingList": data.Characters = null; break;
            }
            using var target = new GameSession();
            Assert.Throws<ArgumentException>(() => target.Restore(data));
            Assert.That(target.World, Is.Null);
            Assert.That(target.State, Is.EqualTo(SessionState.Ready));
            target.Restore(source.World.Capture());
            Assert.That(target.World.Player.Key, Is.EqualTo(source.World.Player.Key));
        }

        [Test]
        public void ObserverFailuresAndReentryCannotInterruptLaterObservers()
        {
            var errors = new List<Exception>();
            using var game = new GameSession((name, error) => { if (error != null) errors.Add(error); });
            var calls = new List<int>();
            game.Events.Subscribe<StateChanged>(_ => game.Pause());
            IDisposable second = null;
            game.Events.Subscribe<StateChanged>(_ => { calls.Add(1); second.Dispose(); });
            second = game.Events.Subscribe<StateChanged>(_ => calls.Add(2));
            game.StartNew("hero");
            game.Pause();
            Assert.That(calls, Is.EqualTo(new[] { 1, 2, 1 }));
            Assert.That(errors.Count, Is.EqualTo(2));
            Assert.That(game.Events.LastError, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void FailingLoggerDoesNotRollBackCommittedState()
        {
            using var game = new GameSession((name, error) => throw new Exception("log"));
            game.StartNew("hero");
            Assert.That(game.State, Is.EqualTo(SessionState.Running));
            Assert.That(game.Events.LastError.Message, Is.EqualTo("log"));
        }
    }
}
