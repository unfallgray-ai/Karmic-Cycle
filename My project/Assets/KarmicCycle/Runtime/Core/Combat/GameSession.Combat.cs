using System;
using System.Linq;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;

namespace KarmicCycle.Core
{
    public sealed partial class GameSession
    {
        public void EnableBattle(BattleRules? rules = null, Progression.GrowthRules? growth = null)
        {
            Require(SessionState.Running);
            if (World.Battle != null) return;
            if (World.Npcs.All.Count(n => n.Role == Role.Traveller) != 1 ||
                World.Journal.History.Any(f => f.Kind == Causality.FactKind.PracticeStarted))
                throw new InvalidOperationException("需要独立的初战场景。");
            if (!rules.HasValue && growth.HasValue) throw new ArgumentException("成长配置需要战斗配置。");
            var battle = new Battle(World, rules, growth ?? Progression.GrowthRules.Standard);
            battle.BindLife(false);
            World.Battle = battle;
            World.Journal.Duration = battle.Growth.Duration(battle.Rules.TrainingSeconds);
        }

        public Impact Fight(float seconds, GroundPoint foot, float facingX, float facingZ, bool clear, CombatInput input)
        {
            Require(SessionState.Running);
            var battle = World.Battle ?? throw new InvalidOperationException("战斗未启用。");
            var result = battle.Step(seconds,foot,facingX,facingZ,clear,input);
            if (result == Impact.Victory && !World.Inventory.HasSource(Battle.Reward))
            {
                var enemy = battle.Capture();
                ApplyItem(new ItemOperation
                {
                    Request = Guid.NewGuid().ToString("N"), Source = Battle.Reward, Definition = ItemSpec.SpiritHerb.Id,
                    Quality = Grade.Fine, Count = 1, To = Place.Ground,
                    X = (int)Math.Round(enemy.X*1000), Z = (int)Math.Round(enemy.Z*1000)
                });
            }
            return result;
        }

        public bool RestAtCamp(GroundPoint foot)
        {
            Require(SessionState.Running);
            return World.Battle != null && World.Battle.Rest(foot);
        }

        public bool Cultivate(GroundPoint foot)
        {
            Require(SessionState.Running);
            var battle = World.Battle;
            if (battle == null || battle.Stage != Training.Mortal || !Battle.AtCamp(foot)) return false;
            if (battle.Configured && World.Clock.Life(World.Player.Key).RemainingSeconds <= World.Journal.Duration)
                return false;
            var herb = World.Inventory.Items.FirstOrDefault(i => i.Source == Battle.Reward &&
                i.Spec == ItemSpec.SpiritHerb && (i.Location == Place.Bag || i.Location == Place.Basket));
            if (herb == null) return false;
            var traveller = World.Npcs.All.Single(n => n.Role == Role.Traveller);
            if (!World.Journal.Begin(traveller,World.Clock.Seconds,foot)) return false;
            battle.Start();
            ApplyItem(new ItemOperation
            {
                Request = Guid.NewGuid().ToString("N"), Stack = herb.Id.ToString("N"), Count = 1,
                From = herb.Location, To = Place.Cultivation, X = foot.X, Z = foot.Z
            });
            return true;
        }
    }
}
