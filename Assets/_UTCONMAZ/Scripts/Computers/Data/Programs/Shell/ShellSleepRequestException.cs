using System;

namespace Utconmaz.Computers {
    public sealed class ShellSleepRequestException : Exception {
        public ShellSleepRequestException(double durationSeconds)
            : base("Shell requested sleep for " + durationSeconds + " seconds.") {
            if (durationSeconds < 0d) {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Sleep duration cannot be negative.");
            }

            DurationSeconds = durationSeconds;
        }

        public double DurationSeconds { get; }
    }
}