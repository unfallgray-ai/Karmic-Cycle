using System;
using System.Linq;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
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

        [Test]
        public void CustomRulesSurviveSaveDuringTraining()
        {
            using var game = new GameSession();
            var key = Start(game);
            var rules = BattleRules.Standard;
            rules.InitialPower = 12;
            rules.EnemyHealth = 12;
            rules.TrainedPower = 19;
            rules.TrainedHealth = 88;
            rules.TrainingSeconds = 120;
            game.EnableBattle(rules);
            rules.InitialPower = 1;
            Assert.That(game.World.Battle.Power, Is.EqualTo(12));
            game.Interact(key, default, Interaction.Help);
            var foot = new GroundPoint(2850,2850);
            Assert.That(game.Fight(0,foot,1,1,true,CombatInput.Attack), Is.EqualTo(Impact.Victory));
            var herb = game.World.Inventory.Items.Single();
            game.MoveItem(Guid.NewGuid(),game.World.Player.Key,herb.Id,Place.Ground,Place.Basket,1,foot);
            Assert.That(game.Cultivate(new GroundPoint(-3000,-3000)), Is.True);
            game.AdvanceTime(119);
            var snapshot = game.World.Capture();
            Assert.That(snapshot.Version, Is.EqualTo(WorldSnapshot.ConfiguredVersion));
            using var restored = new GameSession();
            restored.Restore(snapshot);
            snapshot.Rules.TrainingSeconds = 900;
            Assert.That(restored.World.Battle.Stage, Is.EqualTo(Training.Meditating));
            restored.AdvanceTime(1);
            Assert.That(restored.World.Battle.Stage, Is.EqualTo(Training.Initiated));
            Assert.That(restored.World.Battle.MaxHealth, Is.EqualTo(88));
            Assert.That(restored.World.Battle.Power, Is.EqualTo(19));
            using var final = new GameSession();
            final.Restore(restored.World.Capture());
            Assert.That(final.World.Battle.Rules.TrainingSeconds, Is.EqualTo(120));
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
