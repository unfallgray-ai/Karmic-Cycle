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
        private readonly WorldState world;
        public BattleData Capture() => state.Copy();
        public Training Stage => state.Stage;
        public int Power => Stage == Training.Initiated ? 15 : 10;
        public int MaxHealth => Stage == Training.Initiated ? 75 : 60;
        public int MaxEnergy => Stage == Training.Initiated ? 30 : 0;
        public int Cultivation => Stage == Training.Initiated ? 100 : 0;
        public int Defense => Stage == Training.Initiated ? 5 : 0;
        public static bool AtCamp(GroundPoint p) => p.DistanceSquared(new GroundPoint(-3000,-3000)) <= 1500*1500;
        internal Battle(WorldState owner)
        {
            world = owner;
            state = new BattleData { Enabled = true, Health = 60 };
            SpawnEnemy();
        }

        private void SpawnEnemy()
        {
            state.AttackDelay = state.Invulnerable = state.DodgeDelay = 0;
            state.EnemyHealth = EnemyMax;
            state.X = SpawnX;
            state.Z = SpawnZ;
            state.Windup = state.EnemyDelay = 0;
        }

        private static bool Range(float n, float min, float max) => n >= min && n <= max;
        internal Battle(WorldState owner, BattleData data)
        {
            world = owner;
            state = data.Copy();
            var traveller = world.Npcs.All.SingleOrDefault(n => n.Role == Role.Traveller);
            if (traveller == null || !data.Enabled || !Enum.IsDefined(typeof(Training),Stage) ||
                state.Health < 1 || state.Health > MaxHealth || state.Energy < 0 || state.Energy > MaxEnergy ||
                state.EnemyHealth < 0 || state.EnemyHealth > EnemyMax || state.Defeats < 0 ||
                state.Victories < 0 || state.Victories > 2 ||
                !Range(state.X,0,4) || !Range(state.Z,0,5) ||
                !Range(state.AttackDelay,0,.45f) || !Range(state.Invulnerable,0,.32f) ||
                !Range(state.DodgeDelay,0,1.2f) || !Range(state.Windup,0,.55f) ||
                !Range(state.EnemyDelay,0,.85f) || (state.Windup > 0 && state.EnemyDelay > 0))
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
                state.Invulnerable = .32f;
                state.DodgeDelay = 1.2f;
                result = Impact.Dodge;
            }
            if (state.EnemyHealth == 0) return result;
            if ((input == CombatInput.Attack || input == CombatInput.SpiritStrike) && state.AttackDelay == 0)
            {
                bool spell = input == CombatInput.SpiritStrike;
                if (spell && state.Energy < 10) result = Impact.NoEnergy;
                else
                {
                    if (spell) state.Energy -= 10;
                    state.AttackDelay = .45f;
                    float length = MathF.Sqrt(forwardX*forwardX + forwardZ*forwardZ);
                    bool facing = distance < .001f || (length > 0 && dx*forwardX+dz*forwardZ >= .5f*distance*length);
                    if (clear && facing && distance <= Reach)
                    {
                        state.EnemyHealth = Math.Max(0,state.EnemyHealth - Power - (spell ? 5 : 0));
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
                state.EnemyDelay = .85f;
                if (!clear || distance > Bite || state.Invulnerable > 0)
                    return result == Impact.None ? Impact.Evaded : result;
                state.Health -= 15 - Defense;
                if (state.Health > 0) return Impact.Hurt;
                state.Defeats++;
                state.Health = MaxHealth;
                state.Energy = MaxEnergy;
                SpawnEnemy();
                return Impact.Defeat;
            }

            if (clear && distance <= Bite)
            {
                if (state.EnemyDelay == 0) state.Windup = .55f;
                return result;
            }
            // 固定练习区内追击，边界留出墙和石墩的碰撞半径。
            bool chase = clear && distance <= 3.2f && x >= 0 && z >= 0 && x <= 4 && z <= 5;
            float tx = chase ? x : SpawnX, tz = chase ? z : SpawnZ;
            dx = tx-state.X;
            dz = tz-state.Z;
            float travel = MathF.Sqrt(dx*dx + dz*dz);
            if (travel > .001f)
            {
                float step = Math.Min(2.2f*dt, Math.Max(0, travel - (chase ? .95f : 0)));
                state.X += step * dx/travel;
                state.Z += step * dz/travel;
            }
            return result;
        }
    }
}
