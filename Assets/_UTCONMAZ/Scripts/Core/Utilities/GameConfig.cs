using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using Tomlyn;
using Tomlyn.Model;
using UnityEngine;

namespace Utconmaz.Core {
    public static class GameConfig {
        private const string ConfigDirectoryName = "config";
        private const string TomlPattern = "*.toml";

        private static readonly Dictionary<string, SettingsValue> values = new();
        private static readonly Dictionary<string, Action<SettingsValue>> changedHandlers = new();

        public static event Action<string, SettingsValue> Changed;

        public static void Initialize() {
            values.Clear();

            Directory.CreateDirectory(GetConfigDirectory());
            LoadConfigFiles();

            if (RegisterAttributedSettings()) {
                SaveAllConfigs();
            }
        }

        public static bool Has(string key) {
            return values.ContainsKey(key);
        }

        public static SettingsValue Get(string key) {
            return values[key];
        }

        public static bool GetBool(string key) {
            return values[key].AsBool();
        }

        public static int GetInt(string key) {
            return values[key].AsInt();
        }

        public static long GetLong(string key) {
            return values[key].AsLong();
        }

        public static float GetFloat(string key) {
            return values[key].AsFloat();
        }

        public static double GetDouble(string key) {
            return values[key].AsDouble();
        }

        public static string GetString(string key) {
            return values[key].AsString();
        }

        public static DateTime GetDateTime(string key) {
            return values[key].AsDateTime(default);
        }

        public static void SetValue(string key, SettingsValue value) {
            values[key] = value;
            NotifyChanged(key, value);
        }

        public static bool RegisterSetting(string key, SettingsValue defaultValue) {
            if (values.ContainsKey(key)) {
                return false;
            }

            values.Add(key, defaultValue);
            return true;
        }

        public static bool RegisterSetting(string key, bool defaultValue) {
            return RegisterSetting(key, new SettingsValue(defaultValue));
        }

        public static bool RegisterSetting(string key, int defaultValue) {
            return RegisterSetting(key, new SettingsValue((long)defaultValue));
        }

        public static bool RegisterSetting(string key, long defaultValue) {
            return RegisterSetting(key, new SettingsValue(defaultValue));
        }

        public static bool RegisterSetting(string key, float defaultValue) {
            return RegisterSetting(key, new SettingsValue((double)defaultValue));
        }

        public static bool RegisterSetting(string key, double defaultValue) {
            return RegisterSetting(key, new SettingsValue(defaultValue));
        }

        public static bool RegisterSetting(string key, string defaultValue) {
            return RegisterSetting(key, new SettingsValue(defaultValue));
        }

        public static bool RegisterSetting(string key, DateTime defaultValue) {
            return RegisterSetting(key, new SettingsValue(defaultValue));
        }

        public static void Subscribe(string key, Action<SettingsValue> handler) {
            if (changedHandlers.TryGetValue(key, out Action<SettingsValue> existingHandler)) {
                changedHandlers[key] = existingHandler + handler;
                return;
            }

            changedHandlers.Add(key, handler);
        }

        public static void Unsubscribe(string key, Action<SettingsValue> handler) {
            if (!changedHandlers.TryGetValue(key, out Action<SettingsValue> existingHandler)) {
                return;
            }

            existingHandler -= handler;

            if (existingHandler == null) {
                changedHandlers.Remove(key);
                return;
            }

            changedHandlers[key] = existingHandler;
        }

        public static void SaveConfig(string fileId) {
            if (string.IsNullOrWhiteSpace(fileId)) {
                return;
            }

            string prefix = fileId + ".";
            TomlTable table = new();

            foreach (KeyValuePair<string, SettingsValue> pair in values) {
                if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal)) {
                    continue;
                }

                InsertTomlValue(table, pair.Key.Substring(prefix.Length), pair.Value);
            }

            string path = GetConfigPath(fileId);

            try {
                Directory.CreateDirectory(GetConfigDirectory());
                File.WriteAllText(path, TomlSerializer.Serialize(table));
            } catch (Exception exception) {
                Debug.LogError("Failed to save config file '" + path + "'.\n" + exception);
            }
        }

        public static void SaveAllConfigs() {
            HashSet<string> fileIds = new();

            foreach (string key in values.Keys) {
                string fileId = GetFileId(key);

                if (!string.IsNullOrWhiteSpace(fileId)) {
                    fileIds.Add(fileId);
                }
            }

            foreach (string fileId in fileIds) {
                SaveConfig(fileId);
            }
        }

        private static void NotifyChanged(string key, SettingsValue value) {
            Changed?.Invoke(key, value);

            if (changedHandlers.TryGetValue(key, out Action<SettingsValue> handler)) {
                handler.Invoke(value);
            }
        }

        private static bool RegisterAttributedSettings() {
            bool changed = false;
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (int assemblyIndex = 0; assemblyIndex < assemblies.Length; assemblyIndex++) {
                Type[] types;

                try {
                    types = assemblies[assemblyIndex].GetTypes();
                } catch (ReflectionTypeLoadException exception) {
                    types = exception.Types;
                }

                for (int typeIndex = 0; typeIndex < types.Length; typeIndex++) {
                    Type type = types[typeIndex];

                    if (type == null) {
                        continue;
                    }

                    FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);

                    for (int fieldIndex = 0; fieldIndex < fields.Length; fieldIndex++) {
                        FieldInfo field = fields[fieldIndex];

                        if (!field.IsLiteral || field.FieldType != typeof(string)) {
                            continue;
                        }

                        ConfigSetting attribute = field.GetCustomAttribute<ConfigSetting>();

                        if (attribute == null) {
                            continue;
                        }

                        string key = (string)field.GetRawConstantValue();

                        if (RegisterSetting(key, attribute.ToSettingsValue())) {
                            changed = true;
                        }
                    }
                }
            }

            return changed;
        }

        private static void LoadConfigFiles() {
            string[] files = Directory.GetFiles(GetConfigDirectory(), TomlPattern, SearchOption.TopDirectoryOnly);

            for (int i = 0; i < files.Length; i++) {
                LoadConfigFile(files[i]);
            }
        }

        private static void LoadConfigFile(string path) {
            try {
                string contents = File.ReadAllText(path);
                TomlTable table = TomlSerializer.Deserialize<TomlTable>(contents);

                if (table == null) {
                    Debug.LogError("Failed to load config because root is not a table: " + path);
                    return;
                }

                string fileId = Path.GetFileNameWithoutExtension(path);
                FlattenAndStore(fileId, table);
            } catch (Exception exception) {
                Debug.LogError("Failed to load config file '" + path + "'.\n" + exception);
            }
        }

        private static void FlattenAndStore(string prefix, TomlTable table) {
            foreach (KeyValuePair<string, object> pair in table) {
                string fullPath = string.IsNullOrEmpty(prefix) ? pair.Key : prefix + "." + pair.Key;

                if (pair.Value is TomlTable subtable) {
                    FlattenAndStore(fullPath, subtable);
                    continue;
                }

                if (!TryConvertTomlValue(pair.Value, out SettingsValue value)) {
                    Debug.LogError("Unsupported config value at '" + fullPath + "'.");
                    continue;
                }

                values[fullPath] = value;
            }
        }

        private static bool TryConvertTomlValue(object value, out SettingsValue settingValue) {
            switch (value) {
                case bool boolValue:
                    settingValue = new SettingsValue(boolValue);
                    return true;

                case byte byteValue:
                    settingValue = new SettingsValue((long)byteValue);
                    return true;

                case short shortValue:
                    settingValue = new SettingsValue((long)shortValue);
                    return true;

                case int intValue:
                    settingValue = new SettingsValue((long)intValue);
                    return true;

                case long longValue:
                    settingValue = new SettingsValue(longValue);
                    return true;

                case float floatValue:
                    settingValue = new SettingsValue((double)floatValue);
                    return true;

                case double doubleValue:
                    settingValue = new SettingsValue(doubleValue);
                    return true;

                case string stringValue:
                    settingValue = new SettingsValue(stringValue);
                    return true;

                case DateTime dateTimeValue:
                    settingValue = new SettingsValue(dateTimeValue);
                    return true;

                case DateTimeOffset dateTimeOffsetValue:
                    settingValue = new SettingsValue(dateTimeOffsetValue.DateTime);
                    return true;
            }

            if (value != null && DateTime.TryParse(
                    value.ToString(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsedDateTime
                )) {
                settingValue = new SettingsValue(parsedDateTime);
                return true;
            }

            settingValue = default;
            return false;
        }

        private static void InsertTomlValue(TomlTable root, string path, SettingsValue value) {
            string[] parts = path.Split('.');
            TomlTable table = root;

            for (int i = 0; i < parts.Length - 1; i++) {
                if (!table.TryGetValue(parts[i], out object child) || child is not TomlTable childTable) {
                    childTable = new TomlTable();
                    table[parts[i]] = childTable;
                }

                table = childTable;
            }

            table[parts[^1]] = ConvertToTomlValue(value);
        }

        private static object ConvertToTomlValue(SettingsValue value) {
            return value.Type switch {
                SettingsValueType.Bool => value.AsBool(),
                SettingsValueType.Integer => value.AsLong(),
                SettingsValueType.Float => value.AsDouble(),
                SettingsValueType.String => value.AsString(),
                SettingsValueType.DateTime => value.AsDateTime(default),
                _ => string.Empty
            };
        }

        private static string GetFileId(string key) {
            int separatorIndex = key.IndexOf('.');

            if (separatorIndex < 0) {
                return key;
            }

            return key.Substring(0, separatorIndex);
        }

        private static string GetConfigPath(string fileId) {
            return Path.Combine(GetConfigDirectory(), fileId + ".toml");
        }

        private static string GetConfigDirectory() {
            return Path.Combine(Application.persistentDataPath, ConfigDirectoryName);
        }
    }
}
