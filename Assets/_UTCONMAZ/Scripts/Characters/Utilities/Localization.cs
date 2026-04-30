using UnityEngine.Localization;

namespace Utconmaz.Characters {
    public static class StatLocalization {
        public const string Table = "UI";

        public static LocalizedString DisplayName(StatId id) {
            var key = $"stats.{ToKey(id)}.name";
            return new LocalizedString(Table, key);
        }

        public static string ToKey(StatId id) {
            return id.ToString().ToLowerInvariant();
        }
    }
}