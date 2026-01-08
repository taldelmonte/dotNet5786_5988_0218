
using BO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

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
        // Checks if the provided password is strong enough
        internal static void TestStrongPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new BlValidationException("Password is required for new couriers.");


            // Password must be at least 8 characters long, contain uppercase, lowercase, and a digit
            const string special = "!@#$%^&*()-_=+[]{}";
            if (password.Length < 8
                || !password.Any(char.IsUpper)
                || !password.Any(char.IsLower)
                || !password.Any(char.IsDigit)
                || !password.Any(c => special.Contains(c))
)
                throw new BlWeakPasswordException("Password is not strong enough.");
        }

        /// <summary>
        /// Private helper function for password hashing (SHA256).
        /// Bonus: Encrypted storage in the database.
        /// </summary>
        internal static string hashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }


    }
}

