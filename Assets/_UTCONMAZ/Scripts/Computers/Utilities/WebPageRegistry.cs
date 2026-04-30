using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Utconmaz.Computers {
    public static class WebPageRegistry {
        private static readonly Dictionary<string, Func<IWebPageController>> factories =
            new(StringComparer.OrdinalIgnoreCase);

        private static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad() {
            Rebuild();
        }

        public static void Register(string pageId, Func<IWebPageController> factory) {
            if (string.IsNullOrWhiteSpace(pageId)) {
                throw new ArgumentException("Page ID cannot be null or empty.", nameof(pageId));
            }

            if (factory == null) {
                throw new ArgumentNullException(nameof(factory), "Cannot register a null web page factory.");
            }

            factories[pageId] = factory;
        }

        public static bool TryCreate(string pageId, out IWebPageController controller) {
            EnsureInitialized();

            controller = null;

            if (string.IsNullOrWhiteSpace(pageId)) {
                return false;
            }

            if (!factories.TryGetValue(pageId, out var factory)) {
                return false;
            }

            controller = factory();
            return controller != null;
        }

        public static IWebPageController Create(string pageId) {
            if (!TryCreate(pageId, out var controller)) {
                throw new InvalidOperationException("No web page controller registered for page ID '" + pageId + "'.");
            }

            return controller;
        }

        public static void Clear() {
            factories.Clear();
            initialized = false;
        }

        public static void Rebuild() {
            factories.Clear();
            RegisterAllPages();
            initialized = true;
        }

        private static void EnsureInitialized() {
            if (initialized) {
                return;
            }

            Rebuild();
        }

        private static void RegisterAllPages() {
            var controllerType = typeof(IWebPageController);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (var assemblyIndex = 0; assemblyIndex < assemblies.Length; assemblyIndex++) {
                var assembly = assemblies[assemblyIndex];

                Type[] types;
                try {
                    types = assembly.GetTypes();
                } catch (ReflectionTypeLoadException exception) {
                    types = exception.Types;
                }

                if (types == null) {
                    continue;
                }

                for (var typeIndex = 0; typeIndex < types.Length; typeIndex++) {
                    var type = types[typeIndex];

                    if (type == null) {
                        continue;
                    }

                    if (!controllerType.IsAssignableFrom(type)) {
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
                            "WebPageRegistry: Could not auto-register web page controller type '" +
                            type.FullName +
                            "' because it does not have a public parameterless constructor."
                        );
                        continue;
                    }

                    var pageId = ResolvePageId(type);
                    if (string.IsNullOrWhiteSpace(pageId)) {
                        Debug.LogError(
                            "WebPageRegistry: Could not resolve a page ID from controller type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    if (factories.ContainsKey(pageId)) {
                        Debug.LogError(
                            "WebPageRegistry: Duplicate page ID '" +
                            pageId +
                            "' from type '" +
                            type.FullName +
                            "'."
                        );
                        continue;
                    }

                    factories.Add(pageId, () => {
                        try {
                            return (IWebPageController)Activator.CreateInstance(type);
                        } catch (Exception exception) {
                            Debug.LogError(
                                "WebPageRegistry: Failed to create web page controller type '" +
                                type.FullName +
                                "'. " +
                                exception
                            );
                            return null;
                        }
                    });
                }
            }
        }

        private static string ResolvePageId(Type type) {
            var typeName = type.Name;

            if (typeName.EndsWith("Controller", StringComparison.Ordinal)) {
                return typeName.Substring(0, typeName.Length - "Controller".Length);
            }

            return typeName;
        }
    }
}