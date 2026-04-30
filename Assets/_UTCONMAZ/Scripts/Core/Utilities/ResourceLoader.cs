using UnityEngine;
using Object = UnityEngine.Object;

namespace Utconmaz.Core {
    public static class ResourceLoader {
        public static T Load<T>(string path, string context = null) where T : Object {
            T resource = Resources.Load<T>(path);

            if (resource != null) {
                return resource;
            }

            string message = string.IsNullOrWhiteSpace(context)
                ? "Could not load required Resources asset '" + path + "' as " + typeof(T).Name + "."
                : context + " could not load required Resources asset '" + path + "' as " + typeof(T).Name + ".";

            throw new MissingReferenceException(message);
        }
    }
}
