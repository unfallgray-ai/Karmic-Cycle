using System;

namespace KarmicCycle.Core.Chronology
{
    public enum Season { Spring, Summer, Autumn, Winter }

    // 所有总量均为整数游戏秒。decimal 可精确覆盖 long 年份范围。
    public static class WorldCalendar
    {
        public const int Version = 1;
        public const int Quarter = 900, DoubleHour = 8 * Quarter, Day = 12 * DoubleHour;
        public const int Month = 30 * Day, Year = 12 * Month;
        public const long Hui = 10800, Yuan = 12 * Hui, Minor = 12 * Yuan,
            Medium = 20 * Minor, Major = 4 * Medium, Era = 100 * Major;
        public const decimal Limit = ((decimal)long.MaxValue + 1) * Year;

        public static decimal Years(long years) => years >= 0
            ? (decimal)years * Year : throw new ArgumentOutOfRangeException(nameof(years));

        internal static decimal Check(decimal seconds)
        {
            if (seconds < 0 || seconds >= Limit || decimal.Truncate(seconds) != seconds)
                throw new ArgumentOutOfRangeException(nameof(seconds), "需要范围内的非负整数游戏秒。");
            return seconds;
        }
    }

    public readonly struct WorldDate
    {
        public long YearsElapsed { get; }
        public int SecondOfYear { get; }
        public long EraIndex => YearsElapsed / WorldCalendar.Era;
        public long YearInEra => YearsElapsed % WorldCalendar.Era + 1;
        public int Month => SecondOfYear / WorldCalendar.Month + 1;
        public int Day => SecondOfYear % WorldCalendar.Month / WorldCalendar.Day + 1;
        public Season Season => (Season)((Month - 1) / 3);
        public int SecondOfDay => SecondOfYear % WorldCalendar.Day;
        public int Hour => SecondOfDay / 3600;
        public int Minute => SecondOfDay / 60 % 60;
        public int Second => SecondOfDay % 60;
        public char Branch => "子丑寅卯辰巳午未申酉戌亥"[((Hour + 1) / 2) % 12];
        public int Quarter => (SecondOfDay + 3600) % WorldCalendar.DoubleHour / WorldCalendar.Quarter + 1;

        public WorldDate(decimal seconds)
        {
            WorldCalendar.Check(seconds);
            SecondOfYear = (int)(seconds % WorldCalendar.Year);
            YearsElapsed = (long)((seconds - SecondOfYear) / WorldCalendar.Year);
        }
    }

    [Serializable]
    public sealed class TimeStamp
    {
        public long EraIndex, YearIndex;
        public int SecondOfYear;

        internal static TimeStamp From(decimal seconds)
        {
            var date = new WorldDate(seconds);
            return new TimeStamp { EraIndex = date.EraIndex, YearIndex = date.YearInEra - 1,
                SecondOfYear = date.SecondOfYear };
        }

        internal decimal Read()
        {
            if (EraIndex < 0 || EraIndex > long.MaxValue / WorldCalendar.Era ||
                YearIndex < 0 || YearIndex >= WorldCalendar.Era ||
                SecondOfYear < 0 || SecondOfYear >= WorldCalendar.Year)
                throw new ArgumentException("时间记录超出范围。");
            return WorldCalendar.Check(((decimal)EraIndex * WorldCalendar.Era + YearIndex)
                * WorldCalendar.Year + SecondOfYear);
        }
    }
}
