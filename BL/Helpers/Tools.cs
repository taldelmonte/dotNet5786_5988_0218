
using System.Reflection;

namespace Helpers
{
    internal static class Tools
    {

        /// <summary>
        /// Generates a string representation of all public properties of the object using Reflection.
        /// Can be called from any BO entity in its ToString() override.
        /// </summary>
        /// <typeparam name="T">The type of the object.</typeparam>
        /// <param name="t">The instance of the object to inspect.</param>
        /// <returns>A string listing all public property names and their values.</returns>
        public static string ToStringProperty<T>(this T t)
        {
            if (t == null) return "null";

            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var values = props.Select(p => $"{p.Name}={p.GetValue(t)}");
            return string.Join(", ", values);
        }
    }
}

