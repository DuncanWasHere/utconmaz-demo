using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class ShellBuiltinRegistry {
        private static readonly Dictionary<string, IShellBuiltin> builtins = new(StringComparer.OrdinalIgnoreCase);
        private static bool initialized;

        public static IReadOnlyDictionary<string, IShellBuiltin> Builtins => builtins;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad() {
            Rebuild();
        }

        public static void Register(IShellBuiltin builtin) {
            if (builtin == null) {
                throw new ArgumentNullException(nameof(builtin), "Cannot register a null builtin.");
            }

            if (string.IsNullOrWhiteSpace(builtin.Name)) {
                throw new InvalidOperationException("Cannot register a builtin with an empty Name.");
            }

            builtins[builtin.Name] = builtin;

            Debug.Log(
                "ShellBuiltinRegistry: Registered builtin '" +
                builtin.Name +
                "' (" +
                builtin.GetType().FullName +
                ")."
            );
        }

        public static bool TryResolve(string builtinName, out IShellBuiltin builtin) {
            EnsureInitialized();

            builtin = null;

            if (string.IsNullOrWhiteSpace(builtinName)) {
                return false;
            }

            var found = builtins.TryGetValue(builtinName, out builtin);

            if (!found) {
                Debug.LogWarning(
                    "ShellBuiltinRegistry: Failed to resolve builtin '" +
                    builtinName +
                    "'. Registered builtins: " +
                    BuildRegisteredBuiltinList()
                );
            }

            return found;
        }

        public static IShellBuiltin Resolve(string builtinName) {
            EnsureInitialized();

            if (string.IsNullOrWhiteSpace(builtinName)) {
                return null;
            }

            if (!builtins.TryGetValue(builtinName, out var builtin)) {
                Debug.LogWarning(
                    "ShellBuiltinRegistry: Failed to resolve builtin '" +
                    builtinName +
                    "'. Registered builtins: " +
                    BuildRegisteredBuiltinList()
                );
                return null;
            }

            return builtin;
        }

        public static void RegisterBuiltins(ShellSession shell) {
            if (shell == null) {
                throw new ArgumentNullException(nameof(shell), "Cannot register builtins on a null shell session.");
            }

            EnsureInitialized();

            foreach (var pair in builtins) {
                shell.RegisterBuiltin(pair.Value);
            }

            Debug.Log(
                "ShellBuiltinRegistry: Registered " +
                builtins.Count +
                " builtins onto shell session for node '" +
                shell.LocalDeviceState.Id +
                "'."
            );
        }

        public static void Clear() {
            builtins.Clear();
            initialized = false;
        }

        public static void Rebuild() {
            builtins.Clear();
            RegisterAllBuiltins();
            initialized = true;

            Debug.Log(
                "ShellBuiltinRegistry: Rebuild complete. Registered builtins: " +
                BuildRegisteredBuiltinList()
            );
        }

        private static void EnsureInitialized() {
            if (initialized) {
                return;
            }

            Rebuild();
        }

        private static void RegisterAllBuiltins() {
            var builtinType = typeof(IShellBuiltin);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (var assemblyIndex = 0; assemblyIndex < assemblies.Length; assemblyIndex++) {
                var assembly = assemblies[assemblyIndex];

                Type[] types;
                try {
                    types = assembly.GetTypes();
                } catch (ReflectionTypeLoadException exception) {
                    types = exception.Types;

                    Debug.LogWarning(
                        "ShellBuiltinRegistry: Partial type load failure while scanning assembly '" +
                        assembly.FullName +
                        "'."
                    );
                }

                if (types == null) {
                    continue;
                }

                for (var typeIndex = 0; typeIndex < types.Length; typeIndex++) {
                    var type = types[typeIndex];

                    if (type == null) {
                        continue;
                    }

                    if (!builtinType.IsAssignableFrom(type)) {
                        continue;
                    }

                    if (type.IsInterface || type.IsAbstract) {
                        continue;
                    }

                    if (type.ContainsGenericParameters) {
                        continue;
                    }

                    var constructor = type.GetConstructor(Type.EmptyTypes);
                    if (constructor == null) {
                        Debug.LogError(
                            "ShellBuiltinRegistry: Could not auto-register builtin type '" +
                            type.FullName +
                            "' because it does not have a public parameterless constructor."
                        );
                        continue;
                    }

                    IShellBuiltin builtinInstance;
                    try {
                        builtinInstance = (IShellBuiltin)Activator.CreateInstance(type);
                    } catch (Exception exception) {
                        Debug.LogError(
                            "ShellBuiltinRegistry: Failed to create builtin type '" +
                            type.FullName +
                            "'. " +
                            exception
                        );
                        continue;
                    }

                    if (builtinInstance == null) {
                        Debug.LogError(
                            "ShellBuiltinRegistry: Activator returned null for builtin type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(builtinInstance.Name)) {
                        Debug.LogError(
                            "ShellBuiltinRegistry: Builtin type '" +
                            type.FullName +
                            "' returned an empty Name."
                        );
                        continue;
                    }

                    if (builtins.ContainsKey(builtinInstance.Name)) {
                        Debug.LogError(
                            "ShellBuiltinRegistry: Duplicate builtin name '" +
                            builtinInstance.Name +
                            "' from type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    builtins.Add(builtinInstance.Name, builtinInstance);

                    Debug.Log(
                        "ShellBuiltinRegistry: Auto-registered builtin '" +
                        builtinInstance.Name +
                        "' from type '" +
                        type.FullName +
                        "'."
                    );
                }
            }
        }

        private static string BuildRegisteredBuiltinList() {
            if (builtins.Count == 0) {
                return "(none)";
            }

            var builder = new StringBuilder();
            var first = true;

            foreach (var pair in builtins) {
                if (!first) {
                    builder.Append(", ");
                }

                builder.Append(pair.Key);
                first = false;
            }

            return builder.ToString();
        }
    }
}