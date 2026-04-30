using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class ProgramRegistry {
        private static readonly Dictionary<string, IProgram> programs = new(StringComparer.OrdinalIgnoreCase);
        private static bool initialized;

        public static IReadOnlyDictionary<string, IProgram> Programs => programs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad() {
            Rebuild();
        }

        public static void Register(IProgram program) {
            if (program == null) {
                throw new ArgumentNullException(nameof(program), "Cannot register a null program.");
            }

            if (string.IsNullOrWhiteSpace(program.ProgramId)) {
                throw new InvalidOperationException("Cannot register an program with an empty ProgramId.");
            }

            programs[program.ProgramId] = program;

            Debug.Log(
                "ProgramRegistry: Registered program '" +
                program.ProgramId +
                "' (" +
                program.GetType().FullName +
                ")."
            );
        }

        public static IProgram Resolve(string programId) {
            EnsureInitialized();

            if (string.IsNullOrWhiteSpace(programId)) {
                return null;
            }

            if (!programs.TryGetValue(programId, out var program)) {
                Debug.LogWarning(
                    "ProgramRegistry: Failed to resolve program '" +
                    programId +
                    "'. Registered programs: " +
                    BuildRegisteredProgramList()
                );
                return null;
            }

            return program;
        }

        public static void Clear() {
            programs.Clear();
            initialized = false;
        }

        public static void Rebuild() {
            programs.Clear();
            RegisterAllPrograms();
            initialized = true;

            Debug.Log(
                "ProgramRegistry: Rebuild complete. Registered programs: " +
                BuildRegisteredProgramList()
            );
        }

        private static void EnsureInitialized() {
            if (initialized) {
                return;
            }

            Rebuild();
        }

        private static void RegisterAllPrograms() {
            var programType = typeof(IProgram);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (var assemblyIndex = 0; assemblyIndex < assemblies.Length; assemblyIndex++) {
                var assembly = assemblies[assemblyIndex];

                Type[] types;
                try {
                    types = assembly.GetTypes();
                } catch (ReflectionTypeLoadException exception) {
                    types = exception.Types;

                    Debug.LogWarning(
                        "ProgramRegistry: Partial type load failure while scanning assembly '" +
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

                    if (!programType.IsAssignableFrom(type)) {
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
                            "ProgramRegistry: Could not auto-register program type '" +
                            type.FullName +
                            "' because it does not have a public parameterless constructor."
                        );
                        continue;
                    }

                    IProgram programInstance;
                    try {
                        programInstance = (IProgram)Activator.CreateInstance(type);
                    } catch (Exception exception) {
                        Debug.LogError(
                            "ProgramRegistry: Failed to create program type '" +
                            type.FullName +
                            "'. " +
                            exception
                        );
                        continue;
                    }

                    if (programInstance == null) {
                        Debug.LogError(
                            "ProgramRegistry: Activator returned null for program type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(programInstance.ProgramId)) {
                        Debug.LogError(
                            "ProgramRegistry: Program type '" +
                            type.FullName +
                            "' returned an empty ProgramId."
                        );
                        continue;
                    }

                    if (programs.ContainsKey(programInstance.ProgramId)) {
                        Debug.LogError(
                            "ProgramRegistry: Duplicate ProgramId '" +
                            programInstance.ProgramId +
                            "' from type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    programs.Add(programInstance.ProgramId, programInstance);

                    Debug.Log(
                        "ProgramRegistry: Auto-registered program '" +
                        programInstance.ProgramId +
                        "' from type '" +
                        type.FullName +
                        "'."
                    );
                }
            }
        }

        private static string BuildRegisteredProgramList() {
            if (programs.Count == 0) {
                return "(none)";
            }

            var builder = new StringBuilder();
            var first = true;

            foreach (var pair in programs) {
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