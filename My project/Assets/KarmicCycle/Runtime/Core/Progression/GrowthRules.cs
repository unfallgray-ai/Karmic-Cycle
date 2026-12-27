using System;
using KarmicCycle.Core.Combat;

namespace KarmicCycle.Core.Progression
{
    [Serializable]
    public struct Attributes
    {
        public int Strength, Physique, Endurance, Agility, Reaction, Perception, Mind, Will;

        internal void Validate(int minimum)
        {
            foreach (var value in new[] { Strength, Physique, Endurance, Agility, Reaction, Perception, Mind, Will })
                if (value < minimum || value > 10000)
                    throw new ArgumentException("角色基础值或成长值超出范围。");
        }

        public static Attributes operator +(Attributes a, Attributes b) => new Attributes
        {
            Strength = a.Strength + b.Strength, Physique = a.Physique + b.Physique,
            Endurance = a.Endurance + b.Endurance, Agility = a.Agility + b.Agility,
            Reaction = a.Reaction + b.Reaction, Perception = a.Perception + b.Perception,
            Mind = a.Mind + b.Mind, Will = a.Will + b.Will
        };
    }

    [Serializable]
    public struct GrowthRules
    {
        public Attributes Base, FirstGain;
        public int EfficiencyPercent;

        // 开局试算已经包含童年经历与天赋。首次增量供原型调参。
        public static GrowthRules Standard => new GrowthRules
        {
            Base = new Attributes { Strength = 16, Physique = 18, Endurance = 17, Agility = 14,
                Reaction = 14, Perception = 15, Mind = 11, Will = 16 },
            FirstGain = new Attributes { Strength = 1, Physique = 1 },
            EfficiencyPercent = 100
        };

        public void Validate()
        {
            Base.Validate(1);
            FirstGain.Validate(0);
            if (EfficiencyPercent < 1 || EfficiencyPercent > 1000)
                throw new ArgumentException("修炼效率须在 1% 到 1000% 之间。");
        }

        internal int Duration(int seconds) =>
            (int)((seconds * 100L + EfficiencyPercent - 1) / EfficiencyPercent);
    }

    public enum Realm { Mortal, BodyEarly, BodyMiddle, BodyLate, BodyComplete }

    public static class BodyRefinement
    {
        public static int NaturalYears(Realm stage, int innateYears)
        {
            if (innateYears <= 0) throw new ArgumentOutOfRangeException(nameof(innateYears));
            int reference = stage switch
            {
                Realm.Mortal => 0,
                Realm.BodyEarly => 160,
                Realm.BodyMiddle => 180,
                Realm.BodyLate => 195,
                Realm.BodyComplete => 200,
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            };
            return Math.Max(innateYears, reference);
        }
    }

    // 首次突破由经历记录验证过的练习状态决定。读档时重算，不重复发放。
    public readonly struct GrowthReading
    {
        public Realm Stage { get; }
        public Attributes Stats { get; }
        public int NaturalYears => BodyRefinement.NaturalYears(Stage, 150);
        public int Power { get; }
        public int MaxHealth { get; }
        public int MaxEnergy { get; }
        public int Defense { get; }
        public int Cultivation { get; }

        internal GrowthReading(GrowthRules growth, BattleRules rules, bool trained)
        {
            Stage = trained ? Realm.BodyEarly : Realm.Mortal;
            Stats = trained ? growth.Base + growth.FirstGain : growth.Base;
            // 战斗表为标准角色的标定值，只修正与标准八维的差，避免重复计算突破。
            var standard = GrowthRules.Standard;
            var reference = trained ? standard.Base + standard.FirstGain : standard.Base;
            Power = Math.Max(1, (trained ? rules.TrainedPower : rules.InitialPower)
                + Stats.Strength - reference.Strength);
            MaxHealth = Math.Max(1, (trained ? rules.TrainedHealth : rules.InitialHealth)
                + Stats.Physique - reference.Physique);
            MaxEnergy = trained ? rules.TrainedEnergy : 0;
            Defense = trained ? rules.Defense : 0;
            Cultivation = trained ? rules.Cultivation : 0;
        }
    }
}
