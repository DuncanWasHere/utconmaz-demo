using System;
using System.Collections.Generic;

namespace Utconmaz.Core {
    public static class GameplayEvents {
        private static readonly Dictionary<Type, Delegate> handlers = new();

        public static void Subscribe<T>(Action<T> handler) {
            var type = typeof(T);

            if (handlers.TryGetValue(type, out var existing)) {
                handlers[type] = Delegate.Combine(existing, handler);
            } else {
                handlers[type] = handler;
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) {
            var type = typeof(T);

            if (!handlers.TryGetValue(type, out var existing)) {
                return;
            }

            var updated = Delegate.Remove(existing, handler);

            if (updated == null) {
                handlers.Remove(type);
            } else {
                handlers[type] = updated;
            }
        }

        public static void Raise<T>(T evt) {
            var type = typeof(T);

            if (!handlers.TryGetValue(type, out var existing)) {
                return;
            }

            if (existing is Action<T> callback) {
                callback.Invoke(evt);
            }
        }
    }
}