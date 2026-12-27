using System;
using KarmicCycle.Core.Causality;

namespace KarmicCycle.Core.Combat
{
    // 值类型。新世界复制一份，读取时使用随档保存的数值。
    [Serializable]
    public struct BattleRules
    {
        public int InitialHealth, TrainedHealth, InitialPower, TrainedPower;
        public int TrainedEnergy, Defense, Cultivation, TrainingSeconds;
        public int EnemyHealth, EnemyDamage, SpiritCost, SpiritBonus;
        public float AttackCooldown, DodgeCooldown, Invulnerability, Windup, EnemyCooldown;
        public float AttackReach, BiteRadius, DetectionRange, ChaseSpeed;

        public static BattleRules Standard => new BattleRules
        {
            InitialHealth = 60, TrainedHealth = 75, InitialPower = 10, TrainedPower = 15,
            TrainedEnergy = 30, Defense = 5, Cultivation = 100, TrainingSeconds = EventJournal.PracticeSeconds,
            EnemyHealth = Battle.EnemyMax, EnemyDamage = 15, SpiritCost = 10, SpiritBonus = 5,
            AttackCooldown = .45f, DodgeCooldown = 1.2f, Invulnerability = .32f,
            Windup = .55f, EnemyCooldown = .85f, AttackReach = Battle.Reach, BiteRadius = Battle.Bite,
            DetectionRange = 3.2f, ChaseSpeed = 2.2f
        };

        private static bool Positive(int value) => value > 0 && value <= 1000000;
        private static bool Within(float value, float max = 60f) => value >= .01f && value <= max;

        public void Validate()
        {
            if (!Positive(InitialHealth) || !Positive(TrainedHealth) || TrainedHealth < InitialHealth ||
                !Positive(InitialPower) || !Positive(TrainedPower) || TrainedPower <= InitialPower ||
                !Positive(TrainedEnergy) || !Positive(Cultivation) || !Positive(TrainingSeconds) ||
                !Positive(EnemyHealth) || !Positive(EnemyDamage) || Defense < 0 || Defense >= EnemyDamage ||
                !Positive(SpiritCost) || SpiritCost > TrainedEnergy || !Positive(SpiritBonus) ||
                !Within(AttackCooldown) || !Within(DodgeCooldown) || !Within(Invulnerability,DodgeCooldown) ||
                !Within(Windup) || !Within(EnemyCooldown) || !Within(AttackReach,5) ||
                !Within(BiteRadius,3) || !Within(DetectionRange,5) || DetectionRange < BiteRadius ||
                !Within(ChaseSpeed,20))
                throw new ArgumentException("战斗或修炼配置无效。请检查成长值、资源消耗、时间与距离。");
        }
    }
}
