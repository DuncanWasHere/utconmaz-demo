using System;

namespace Utconmaz.Core {
    public static class GameTime {
        [ConfigSetting(SettingsValueType.DateTime, "2099-12-20 12:00:00")]
        public const string StartDateTimeSetting = "game.time.start_date_time";
        [ConfigSetting(0.12)]
        public const string SecondsPerTickSetting = "game.time.seconds_per_tick";

        public static DateTime gameDateTime;
        
        public static DateTime StartDateTime { get; private set; }
        public static double SecondsPerTick { get; private set; }

        /// <summary>
        /// Number of in-game days passed since the start of the game.
        /// Useful for timer logic because it is only incremented by Advance().
        /// </summary>
        public static int GameDaysPassed { get; private set; }
        
        internal static void Initialize() {
            StartDateTime = GameConfig.GetDateTime(StartDateTimeSetting);
            gameDateTime = StartDateTime;
            SecondsPerTick = GameConfig.GetDouble(SecondsPerTickSetting);
        }

        internal static void Tick() {
            Advance(TimeSpan.FromSeconds(SecondsPerTick));
        }

        /// <summary>
        /// Advances game time incrementing GameDaysPassed for each calendar day crossed.
        /// TimeSpan cannot be negative.
        /// </summary>
        public static void Advance(TimeSpan time) {
            if (time < TimeSpan.Zero) {
                throw new ArgumentOutOfRangeException(nameof(time), time,
                    "Game time cannot be advanced by a negative TimeSpan.");
            }

            DateTime previousDate = gameDateTime.Date;

            gameDateTime = gameDateTime.Add(time);

            DateTime currentDate = gameDateTime.Date;

            if (currentDate > previousDate) {
                GameDaysPassed += (currentDate - previousDate).Days;
            }
        }
    }
}
