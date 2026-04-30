using System;

namespace Utconmaz.Core {
    public readonly struct SettingsValue {
        private readonly object value;

        public SettingsValueType Type { get; }

        public SettingsValue(bool value) {
            this.value = value;
            Type = SettingsValueType.Bool;
        }

        public SettingsValue(long value) {
            this.value = value;
            Type = SettingsValueType.Integer;
        }

        public SettingsValue(double value) {
            this.value = value;
            Type = SettingsValueType.Float;
        }

        public SettingsValue(string value) {
            this.value = value;
            Type = SettingsValueType.String;
        }

        public SettingsValue(DateTime value) {
            this.value = value;
            Type = SettingsValueType.DateTime;
        }

        public bool AsBool(bool fallback = false) {
            return Type switch {
                SettingsValueType.Bool => (bool)value,
                SettingsValueType.Integer => (long)value != 0,
                SettingsValueType.Float => Math.Abs((double)value) > double.Epsilon,
                _ => fallback
            };
        }

        public int AsInt(int fallback = 0) {
            return Type switch {
                SettingsValueType.Integer => (int)(long)value,
                SettingsValueType.Float => (int)(double)value,
                SettingsValueType.Bool => (bool)value ? 1 : 0,
                _ => fallback
            };
        }

        public long AsLong(long fallback = 0) {
            return Type switch {
                SettingsValueType.Integer => (long)value,
                SettingsValueType.Float => (long)(double)value,
                SettingsValueType.Bool => (bool)value ? 1 : 0,
                _ => fallback
            };
        }

        public float AsFloat(float fallback = 0f) {
            return Type switch {
                SettingsValueType.Float => (float)(double)value,
                SettingsValueType.Integer => (long)value,
                SettingsValueType.Bool => (bool)value ? 1f : 0f,
                _ => fallback
            };
        }

        public double AsDouble(double fallback = 0.0) {
            return Type switch {
                SettingsValueType.Float => (double)value,
                SettingsValueType.Integer => (long)value,
                SettingsValueType.Bool => (bool)value ? 1.0 : 0.0,
                _ => fallback
            };
        }

        public string AsString(string fallback = "") {
            return Type == SettingsValueType.String ? (string)value : fallback;
        }

        public DateTime AsDateTime(DateTime fallback) {
            return Type == SettingsValueType.DateTime ? (DateTime)value : fallback;
        }
    }
}
