using System;
using System.Linq;
using KarmicCycle.Core.Causality;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;

namespace KarmicCycle.Core.Combat
{
    public enum Training { Mortal, Meditating, Initiated }
    public enum CombatInput { None, Attack, Dodge, SpiritStrike }
    public enum Impact { None, Miss, Hit, Victory, Hurt, Defeat, Evaded, NoEnergy, Dodge }

    [Serializable]
    public sealed class BattleData
    {
        public bool Enabled;
        public int Health, Energy, EnemyHealth, Victories, Defeats;
        public float X, Z, AttackDelay, DodgeDelay, Invulnerable, Windup, EnemyDelay;
        public Training Stage;
        public BattleData Copy() => (BattleData)MemberwiseClone();
    }

    // 练习场地面坐标以米计。战斗冷却使用有效帧秒，修炼使用世界时钟。
    public sealed class Battle
    {
        public const int EnemyMax = 30;
        public const float Reach = 1.85f, Bite = 1.35f, SpawnX = 3.95f, SpawnZ = 2.85f, Camp = -3f;
        public const string Reward = "trial.spirit-herb";
        private readonly BattleData state;
        public BattleRules Rules { get; }
        internal bool Configured { get; }
        private readonly WorldState world;
        public BattleData Capture() => state.Copy();
        public Training Stage => state.Stage;
        public int Power => Stage == Training.Initiated ? Rules.TrainedPower : Rules.InitialPower;
        public int MaxHealth => Stage == Training.Initiated ? Rules.TrainedHealth : Rules.InitialHealth;
        public int MaxEnergy => Stage == Training.Initiated ? Rules.TrainedEnergy : 0;
        public int Cultivation => Stage == Training.Initiated ? Rules.Cultivation : 0;
        public int Defense => Stage == Training.Initiated ? Rules.Defense : 0;
        public static bool AtCamp(GroundPoint p) => p.DistanceSquared(new GroundPoint(-3000,-3000)) <= 1500*1500;
        internal Battle(WorldState owner, BattleRules? rules)
        {
            Rules = rules ?? BattleRules.Standard;
            Rules.Validate();
            Configured = rules.HasValue;
            world = owner;
            state = new BattleData { Enabled = true, Health = Rules.InitialHealth };
            SpawnEnemy();
        }

        private void SpawnEnemy()
        {
            state.AttackDelay = state.Invulnerable = state.DodgeDelay = 0;
            state.EnemyHealth = Rules.EnemyHealth;
            state.X = SpawnX;
            state.Z = SpawnZ;
            state.Windup = state.EnemyDelay = 0;
        }

        private static bool Range(float n, float min, float max) => n >= min && n <= max;
        internal Battle(WorldState owner, BattleData data, BattleRules? rules) : this(owner, rules)
        {
            state = data.Copy();
            var traveller = world.Npcs.All.SingleOrDefault(n => n.Role == Role.Traveller);
            if (traveller == null || !data.Enabled || !Enum.IsDefined(typeof(Training),Stage) ||
                state.Health < 1 || state.Health > MaxHealth || state.Energy < 0 || state.Energy > MaxEnergy ||
                state.EnemyHealth < 0 || state.EnemyHealth > Rules.EnemyHealth || state.Defeats < 0 ||
                state.Victories < 0 || state.Victories > 2 ||
                !Range(state.X,0,4) || !Range(state.Z,0,5) ||
                !Range(state.AttackDelay,0,Rules.AttackCooldown) || !Range(state.Invulnerable,0,Rules.Invulnerability) ||
                !Range(state.DodgeDelay,0,Rules.DodgeCooldown) || !Range(state.Windup,0,Rules.Windup) ||
                !Range(state.EnemyDelay,0,Rules.EnemyCooldown) || (state.Windup > 0 && state.EnemyDelay > 0))
                throw new ArgumentException("无效战斗数据。");

            var started = world.Journal.Has(traveller.Key,FactKind.PracticeStarted);
            var finished = world.Journal.Has(traveller.Key,FactKind.PracticeFinished);
            var alive = state.Victories == 0 || (finished && state.Victories == 1);
            if (started != (Stage != Training.Mortal) || finished != (Stage == Training.Initiated) ||
                (state.Victories > 0) != world.Inventory.HasSource(Reward) ||
                world.Inventory.HerbUsed != started || alive != (state.EnemyHealth > 0) ||
                (!alive && state.Windup > 0) || (state.Victories == 2 && !finished))
                throw new ArgumentException("战斗、灵草与修炼记录不一致。");
        }

        internal bool Rest(GroundPoint foot)
        {
            if (!AtCamp(foot) || Stage == Training.Meditating) return false;
            state.Health = MaxHealth;
            state.Energy = MaxEnergy;
            return true;
        }

        internal void Start() => state.Stage = Training.Meditating;

        internal void ResolveTraining()
        {
            if (Stage != Training.Meditating) return;
            var npc = world.Npcs.All.First(n => n.Role == Role.Traveller);
            if (!world.Journal.Has(npc.Key, FactKind.PracticeFinished)) return;
            state.Stage = Training.Initiated;
            state.Health = MaxHealth;
            state.Energy = MaxEnergy;
            SpawnEnemy();
        }

        private static float Reduce(float value, float dt) => Math.Max(0, value - dt);

        internal Impact Step(float dt, GroundPoint foot, float forwardX, float forwardZ, bool clear, CombatInput input)
        {
            if (!Range(dt,0,1)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (Stage == Training.Meditating) return Impact.None;
            state.AttackDelay = Reduce(state.AttackDelay,dt);
            state.DodgeDelay = Reduce(state.DodgeDelay,dt);
            state.Invulnerable = Reduce(state.Invulnerable,dt);
            state.EnemyDelay = Reduce(state.EnemyDelay,dt);
            float x = foot.X / 1000f, z = foot.Z / 1000f;
            float dx = state.X-x, dz = state.Z-z;
            float distance = MathF.Sqrt(dx*dx + dz*dz);
            var result = Impact.None;
            if (input == CombatInput.Dodge && state.DodgeDelay == 0)
            {
                state.Invulnerable = Rules.Invulnerability;
                state.DodgeDelay = Rules.DodgeCooldown;
                result = Impact.Dodge;
            }
            if (state.EnemyHealth == 0) return result;
            if ((input == CombatInput.Attack || input == CombatInput.SpiritStrike) && state.AttackDelay == 0)
            {
                bool spell = input == CombatInput.SpiritStrike;
                if (spell && state.Energy < Rules.SpiritCost) result = Impact.NoEnergy;
                else
                {
                    if (spell) state.Energy -= Rules.SpiritCost;
                    state.AttackDelay = Rules.AttackCooldown;
                    float length = MathF.Sqrt(forwardX*forwardX + forwardZ*forwardZ);
                    bool facing = distance < .001f || (length > 0 && dx*forwardX+dz*forwardZ >= .5f*distance*length);
                    if (clear && facing && distance <= Rules.AttackReach)
                    {
                        state.EnemyHealth = Math.Max(0,state.EnemyHealth - Power - (spell ? Rules.SpiritBonus : 0));
                        if (state.EnemyHealth == 0)
                        {
                            state.Windup = 0;
                            state.Victories++;
                            return Impact.Victory;
                        }
                        result = Impact.Hit;
                    }
                    else result = Impact.Miss;
                }
            }

            if (state.Windup > 0)
            {
                state.Windup = Reduce(state.Windup,dt);
                if (state.Windup > 0) return result;
                state.EnemyDelay = Rules.EnemyCooldown;
                if (!clear || distance > Rules.BiteRadius || state.Invulnerable > 0)
                    return result == Impact.None ? Impact.Evaded : result;
                state.Health -= Rules.EnemyDamage - Defense;
                if (state.Health > 0) return Impact.Hurt;
                state.Defeats++;
                state.Health = MaxHealth;
                state.Energy = MaxEnergy;
                SpawnEnemy();
                return Impact.Defeat;
            }

            if (clear && distance <= Rules.BiteRadius)
            {
                if (state.EnemyDelay == 0) state.Windup = Rules.Windup;
                return result;
            }
            // 固定练习区内追击，边界留出墙和石墩的碰撞半径。
            bool chase = clear && distance <= Rules.DetectionRange && x >= 0 && z >= 0 && x <= 4 && z <= 5;
            float tx = chase ? x : SpawnX, tz = chase ? z : SpawnZ;
            dx = tx-state.X;
            dz = tz-state.Z;
            float travel = MathF.Sqrt(dx*dx + dz*dz);
            if (travel > .001f)
            {
                float step = Math.Min(Rules.ChaseSpeed*dt, Math.Max(0, travel - (chase ? Math.Min(.95f,Rules.BiteRadius*.75f) : 0)));
                state.X += step * dx/travel;
                state.Z += step * dz/travel;
            }
            return result;
        }
    }
}
