using System;
using System.Linq;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using NUnit.Framework;

namespace KarmicCycle.Core.Tests
{
    public sealed class BattleTests
    {
        private GameSession game;
        private CharacterKey traveller;
        private static readonly GroundPoint Camp = new GroundPoint(-3000,-3000);
        private static readonly GroundPoint Near = new GroundPoint(2850,2850);
        private BattleData State => game.World.Battle.Capture();
        private Impact Step(float dt, CombatInput action = CombatInput.None) =>
            game.Fight(dt,Near,1,1,true,action);

        [SetUp]
        public void Setup()
        {
            game = new GameSession();
            game.StartNew("hero");
            traveller = new CharacterKey(game.World.Id,Guid.NewGuid());
            game.RegisterNpc(traveller,Role.Traveller);
            game.EnableBattle();
        }

        [TearDown]
        public void Stop() => game.Dispose();

        private void FirstWin()
        {
            Assert.That(Step(.01f,CombatInput.Attack),Is.EqualTo(Impact.Hit));
            Assert.That(Step(.46f,CombatInput.Attack),Is.EqualTo(Impact.Hit));
            Assert.That(Step(.46f,CombatInput.Attack),Is.EqualTo(Impact.Victory));
            Assert.That(State.Victories,Is.EqualTo(1));
        }

        private void TakeHerb()
        {
            var herb = game.World.Inventory.Items.Single(i => i.Spec == ItemSpec.SpiritHerb);
            game.MoveItem(Guid.NewGuid(),game.World.Player.Key,herb.Id,Place.Ground,Place.Basket,1,Near);
        }

        [Test]
        public void AttackChecksFacingReachSightAndCooldown()
        {
            Assert.That(game.Fight(.01f,Near,-1,-1,true,CombatInput.Attack),Is.EqualTo(Impact.Miss));
            Assert.That(Step(.1f,CombatInput.Attack),Is.EqualTo(Impact.None));
            Assert.That(game.Fight(.5f,default,1,1,true,CombatInput.Attack),Is.EqualTo(Impact.Miss));
            Assert.That(game.Fight(.5f,Near,1,1,false,CombatInput.Attack),Is.EqualTo(Impact.Miss));
            Assert.That(State.EnemyHealth,Is.EqualTo(30));
            Assert.That(Step(.5f,CombatInput.Attack),Is.EqualTo(Impact.Hit));
            Assert.That(State.EnemyHealth,Is.EqualTo(20));
        }

        [Test]
        public void ChaseDisengageAndPause()
        {
            game.Fight(.2f,new GroundPoint(2000,2000),1,1,true,CombatInput.None);
            Assert.That(State.X,Is.LessThan(Battle.SpawnX));
            game.Fight(.3f,Camp,1,1,true,CombatInput.None);
            Assert.That(State.X,Is.EqualTo(Battle.SpawnX).Within(.001f));
            game.Pause();
            Assert.Throws<InvalidOperationException>(() => Step(.2f,CombatInput.Attack));
            Assert.That(State.EnemyHealth,Is.EqualTo(30));
        }

        [Test]
        public void TelegraphSurvivesReloadAndDodgeSkipsExactlyOneHit()
        {
            Step(.01f);
            Assert.That(State.Windup,Is.GreaterThan(0));
            using var next = new GameSession();
            next.Restore(game.World.Capture());
            Assert.That(next.Fight(.6f,Near,1,1,true,CombatInput.None),Is.EqualTo(Impact.Hurt));
            Assert.That(next.World.Battle.Capture().Health,Is.EqualTo(45));
            Assert.That(Step(.4f,CombatInput.Dodge),Is.EqualTo(Impact.Dodge));
            Assert.That(Step(.2f),Is.EqualTo(Impact.Evaded));
            Assert.That(State.Health,Is.EqualTo(60));
            Assert.That(Step(.01f,CombatInput.Dodge),Is.EqualTo(Impact.None));
        }

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void OneHerbOneGrowthAndTwoHitRematch(Interaction choice)
        {
            game.Interact(traveller,default,choice);
            FirstWin();
            Assert.That(game.Cultivate(Camp),Is.False);
            TakeHerb();
            Assert.That(game.Cultivate(default),Is.False);
            Assert.That(game.Cultivate(Camp),Is.True);
            Assert.That(game.Cultivate(Camp),Is.False);
            Assert.That(game.World.Inventory.Items,Is.Empty);
            Assert.That(game.World.Inventory.MealsUsed,Is.Zero);
            game.Schedule("stop",1800,true);
            Assert.That(game.AdvanceTime(3600).Elapsed,Is.EqualTo(1800));
            Assert.That(State.Stage,Is.EqualTo(Training.Meditating));
            game.AdvanceTime(1800);
            Assert.That(State.Stage,Is.EqualTo(Training.Initiated));
            Assert.That(State.Health,Is.EqualTo(75));
            Assert.That(State.EnemyHealth,Is.EqualTo(30));
            Assert.That(Step(.1f,CombatInput.Attack),Is.EqualTo(Impact.Hit));
            Assert.That(State.EnemyHealth,Is.EqualTo(15));
            Assert.That(Step(.5f,CombatInput.Attack),Is.EqualTo(Impact.Victory));
            Assert.That(State.Victories,Is.EqualTo(2));
            Assert.That(game.World.Inventory.Items,Is.Empty);
            Assert.That(game.Cultivate(Camp),Is.False);
        }

        [Test]
        public void NormalHerbsAndUnresolvedChoiceCannotStartTraining()
        {
            var id = Guid.NewGuid();
            game.PlaceItem(id,"herbs",ItemSpec.Herb,Grade.Fine,20,Camp);
            game.MoveItem(Guid.NewGuid(),game.World.Player.Key,id,Place.Ground,Place.Bag,20,Camp);
            Assert.That(game.Cultivate(Camp),Is.False);
            FirstWin();
            TakeHerb();
            Assert.That(game.Cultivate(Camp),Is.False);
            game.Interact(traveller,default,Interaction.Help);
            Assert.That(game.BeginPracticeTrial(traveller,Camp),Is.False);
            Assert.That(game.Cultivate(Camp),Is.True);
            Assert.That(game.World.Inventory.Items.Single().Count,Is.EqualTo(20));
        }

        [Test]
        public void SpiritStrikeCostsEnergyAndCampRestRestoresIt()
        {
            game.Interact(traveller,default,Interaction.Help);
            FirstWin();
            TakeHerb();
            game.Cultivate(Camp);
            game.AdvanceTime(3600);
            Assert.That(Step(.5f,CombatInput.SpiritStrike),Is.EqualTo(Impact.Hit));
            Assert.That(State.Energy,Is.EqualTo(20));
            Assert.That(State.EnemyHealth,Is.EqualTo(10));
            Assert.That(game.RestAtCamp(Near),Is.False);
            Assert.That(game.RestAtCamp(Camp),Is.True);
            Assert.That(State.Energy,Is.EqualTo(30));
        }

        [TestCase("health")]
        [TestCase("timer")]
        [TestCase("reward")]
        [TestCase("growth")]
        [TestCase("position")]
        public void InvalidBattleDoesNotStartSession(string defect)
        {
            var save = game.World.Capture();
            switch (defect)
            {
                case "health": save.Battle.Health = 0; break;
                case "timer": save.Battle.Windup = float.NaN; break;
                case "reward": save.Battle.Victories = 1; break;
                case "growth": save.Battle.Stage = Training.Initiated; break;
                case "position": save.Battle.X = -1; break;
            }
            using var next = new GameSession();
            Assert.Throws<ArgumentException>(() => next.Restore(save));
            Assert.That(next.World,Is.Null);
        }
    }
}
