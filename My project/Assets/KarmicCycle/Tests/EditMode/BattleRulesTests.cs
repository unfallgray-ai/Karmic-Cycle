using System;
using System.Linq;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using KarmicCycle.Core.Progression;
using KarmicCycle.Core.Chronology;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public sealed class BattleRulesTests
    {
        private static CharacterKey Start(GameSession session)
        {
            session.StartNew("hero.wanderer");
            var key = new CharacterKey(session.World.Id, Guid.NewGuid());
            session.RegisterNpc(key, Role.Traveller);
            return key;
        }

        [TestCase(100, 0, 120)]
        [TestCase(200, 2, 60)]
        public void CustomRulesSurviveSaveDuringTraining(int efficiency, int bonus, int duration)
        {
            using var game = new GameSession();
            var key = Start(game);
            var rules = BattleRules.Standard;
            rules.InitialPower = 12;
            rules.EnemyHealth = 12;
            rules.TrainedPower = 19;
            rules.TrainedHealth = 88;
            rules.TrainingSeconds = 120;
            var growth = GrowthRules.Standard;
            growth.EfficiencyPercent = efficiency;
            growth.FirstGain.Strength += bonus;
            game.EnableBattle(rules, growth);
            growth.FirstGain.Strength = 0;
            Assert.That(game.World.Journal.Duration, Is.EqualTo(duration));
            rules.InitialPower = 1;
            Assert.That(game.World.Battle.Power, Is.EqualTo(12));
            game.Interact(key, default, Interaction.Help);
            var foot = new GroundPoint(2850,2850);
            Assert.That(game.Fight(0,foot,1,1,true,CombatInput.Attack), Is.EqualTo(Impact.Victory));
            var herb = game.World.Inventory.Items.Single();
            game.MoveItem(Guid.NewGuid(),game.World.Player.Key,herb.Id,Place.Ground,Place.Basket,1,foot);
            Assert.That(game.Cultivate(new GroundPoint(-3000,-3000)), Is.True);
            game.AdvanceTime(duration - 1);
            var snapshot = game.World.Capture();
            Assert.That(snapshot.Version, Is.EqualTo(WorldSnapshot.ConfiguredVersion));
            using var restored = new GameSession();
            restored.Restore(snapshot);
            snapshot.Rules.TrainingSeconds = 900;
            Assert.That(restored.World.Battle.Stage, Is.EqualTo(Training.Meditating));
            restored.AdvanceTime(1);
            Assert.That(restored.World.Battle.Stage, Is.EqualTo(Training.Initiated));
            Assert.That(restored.World.Battle.MaxHealth, Is.EqualTo(88));
            Assert.That(restored.World.Battle.Power, Is.EqualTo(19 + bonus));
            Assert.That(restored.World.Battle.Current.Stage, Is.EqualTo(Realm.BodyEarly));
            Assert.That(restored.World.Battle.Current.Stats.Strength, Is.EqualTo(17 + bonus));
            using var final = new GameSession();
            final.Restore(restored.World.Capture());
            Assert.That(final.World.Battle.Rules.TrainingSeconds, Is.EqualTo(120));
            final.AdvanceTime(1);
            var life = final.World.Clock.Life(final.World.Player.Key);
            Assert.That(life.AgeSeconds, Is.EqualTo(WorldCalendar.Years(16) + duration + 1));
            Assert.That(life.RemainingSeconds, Is.EqualTo(WorldCalendar.Years(144) - duration - 1));
            Assert.That(final.World.Battle.Power, Is.EqualTo(19 + bonus));
        }

        [Test]
        public void VersionSevenUsesElapsedTimeAndDoesNotResetAgeOnReload()
        {
            using var game = new GameSession();
            Start(game);
            game.AdvanceTime(8 * 3600);
            game.EnableBattle(BattleRules.Standard);
            game.AdvanceTime(42);
            var old = game.World.Capture();
            old.Version = WorldSnapshot.LegacyConfiguredVersion;
            old.Growth = default;
            old.Clock.Lives = Array.Empty<LifeData>();
            using var restored = new GameSession();
            restored.Restore(old);
            var saved = restored.World.Capture();
            Assert.That(saved.Version, Is.EqualTo(WorldSnapshot.ConfiguredVersion));
            using var again = new GameSession();
            again.Restore(saved);
            var life = again.World.Clock.Life(again.World.Player.Key);
            Assert.That(life.RemainingSeconds, Is.EqualTo(WorldCalendar.Years(134) - 42));
            saved.Clock.Lives = Array.Empty<LifeData>();
            using var bad = new GameSession();
            Assert.Throws<ArgumentException>(() => bad.Restore(saved));
        }

        [Test]
        public void GrowthValidatesEfficiencyAndRoundsUpToAWholeSecond()
        {
            using var game = new GameSession();
            Start(game);
            var rules = GrowthRules.Standard;
            rules.EfficiencyPercent = 0;
            Assert.Throws<ArgumentException>(() => game.EnableBattle(BattleRules.Standard, rules));
            rules.EfficiencyPercent = 175;
            game.EnableBattle(BattleRules.Standard, rules);
            Assert.That(game.World.Journal.Duration, Is.EqualTo(2058));
            Assert.That(BodyRefinement.NaturalYears(Realm.BodyEarly, 180), Is.EqualTo(180));
        }

        [Test]
        public void InvalidRulesCannotStartOrRestoreBattle()
        {
            using var game = new GameSession();
            Start(game);
            var rules = BattleRules.Standard;
            rules.DodgeCooldown = float.NaN;
            Assert.Throws<ArgumentException>(() => game.EnableBattle(rules));
            Assert.That(game.World.Battle, Is.Null);
            game.EnableBattle(BattleRules.Standard);
            var snapshot = game.World.Capture();
            snapshot.Rules.TrainingSeconds = 0;
            using var restored = new GameSession();
            Assert.Throws<ArgumentException>(() => restored.Restore(snapshot));
            Assert.That(restored.World, Is.Null);
        }

        [Test]
        public void DefaultBattleKeepsVersionSixAndRejectsInjectedRules()
        {
            using var game = new GameSession();
            Start(game);
            game.EnableBattle();
            var snapshot = game.World.Capture();
            Assert.That(snapshot.Version, Is.EqualTo(6));
            using var restored = new GameSession();
            restored.Restore(snapshot);
            Assert.That(restored.World.Battle.Rules, Is.EqualTo(BattleRules.Standard));
            snapshot.Rules = BattleRules.Standard;
            using var bad = new GameSession();
            Assert.Throws<ArgumentException>(() => bad.Restore(snapshot));
        }
    }
}
