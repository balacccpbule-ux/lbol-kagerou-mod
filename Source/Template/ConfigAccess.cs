using System;
using System.Collections.Generic;
using System.Reflection;

namespace KagerouPrototype
{
    // Unity 6's Mono does not honor the template's IgnoresAccessChecksTo attributes.
    // Configure fresh Sideloader default objects through their private setters instead.
    internal static class ConfigAccess
    {
        private static readonly Dictionary<string, PropertyInfo> properties = new Dictionary<string, PropertyInfo>();
        public static void Set<T>(T config, string name, object value)
        {
            string key = typeof(T).FullName + "." + name;
            if (!properties.TryGetValue(key, out var property))
            {
                property = typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    ?? throw new MissingMemberException(typeof(T).FullName, name);
                properties[key] = property;
            }
            property.SetValue(config, value);
        }
    }
}
