using System;

namespace Utconmaz.Core {
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ConfigSetting : Attribute {
        public SettingsValueType Type { get; }
        public object DefaultValue { get; }

        public ConfigSetting(bool defaultValue) {
            Type = SettingsValueType.Bool;
            DefaultValue = defaultValue;
        }

        public ConfigSetting(int defaultValue) {
            Type = SettingsValueType.Integer;
            DefaultValue = (long)defaultValue;
        }

        public ConfigSetting(long defaultValue) {
            Type = SettingsValueType.Integer;
            DefaultValue = defaultValue;
        }

        public ConfigSetting(float defaultValue) {
            Type = SettingsValueType.Float;
            DefaultValue = (double)defaultValue;
        }

        public ConfigSetting(double defaultValue) {
            Type = SettingsValueType.Float;
            DefaultValue = defaultValue;
        }

        public ConfigSetting(string defaultValue) {
            Type = SettingsValueType.String;
            DefaultValue = defaultValue;
        }

        public ConfigSetting(SettingsValueType type, string defaultValue) {
            Type = type;
            DefaultValue = defaultValue;
        }

        public SettingsValue ToSettingsValue() {
            return Type switch {
                SettingsValueType.Bool => new SettingsValue((bool)DefaultValue),
                SettingsValueType.Integer => new SettingsValue((long)DefaultValue),
                SettingsValueType.Float => new SettingsValue((double)DefaultValue),
                SettingsValueType.String => new SettingsValue((string)DefaultValue),
                SettingsValueType.DateTime => new SettingsValue(DateTime.Parse((string)DefaultValue)),
                _ => new SettingsValue(string.Empty)
            };
        }
    }
}
