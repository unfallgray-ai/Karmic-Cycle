using System;

namespace KarmicCycle.Core.Chronology
{
    [Serializable]
    public sealed class ClockSnapshot
    {
        public int CalendarVersion;
        public TimeStamp Now;
        public int FractionTicks;
        public int Rate;
        public ReminderData[] Reminders;
        public LifeData[] Lives;
    }

    [Serializable]
    public sealed class ReminderData
    {
        public string Id;
        public TimeStamp Due;
        public bool Interrupt;
        public bool Settled;
    }

    [Serializable]
    public sealed class LifeData
    {
        public string CharacterId;
        public TimeStamp Since, InitialAge, InitialSpent, InitialRemaining;
        public bool Immortal;
    }

    public readonly struct LifeReading
    {
        public decimal AgeSeconds { get; }
        public decimal SpentSeconds { get; }
        public decimal? RemainingSeconds { get; }
        public bool Immortal => !RemainingSeconds.HasValue;

        internal LifeReading(decimal age, decimal spent, decimal? remaining)
        {
            AgeSeconds = age;
            SpentSeconds = spent;
            RemainingSeconds = remaining;
        }
    }
}
