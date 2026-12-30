using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace KidsLearnMVC.Helpers
{
    /// <summary>
    /// Stores passwords and PINs as "pbkdf2-sha256$iterations$salt$hash", with salt and hash in Base64.
    /// </summary>
    public static class PasswordHelper
    {
        private const string Algorithm = "pbkdf2-sha256";
        private const int Iterations = 600000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int LegacyHashLength = 64; // SHA-256 written as hexadecimal

        /// <summary>
        /// Hash a password or PIN using PBKDF2 with a new random salt
        /// </summary>
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password cannot be null or empty");

            byte[] salt = new byte[SaltSize];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(salt);
            }

            byte[] hash = DeriveHash(password, salt, Iterations);
            return string.Join("$",
                Algorithm,
                Iterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt),
                Convert.ToBase64String(hash));
        }

        /// <summary>
        /// Verify a password or PIN against a stored hash in the current or the old format
        /// </summary>
        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
                return false;

            if (IsLegacyHash(storedHash))
                return FixedTimeEquals(
                    Encoding.ASCII.GetBytes(LegacyHash(password)),
                    Encoding.ASCII.GetBytes(storedHash.ToUpperInvariant()));

            int iterations;
            byte[] salt;
            byte[] expected;
            if (!TryParse(storedHash, out iterations, out salt, out expected))
                return false;

            return FixedTimeEquals(DeriveHash(password, salt, iterations), expected);
        }

        /// <summary>
        /// True when a stored hash uses the old format or a lower iteration count
        /// </summary>
        public static bool NeedsRehash(string storedHash)
        {
            int iterations;
            byte[] salt;
            byte[] hash;
            return !TryParse(storedHash, out iterations, out salt, out hash) || iterations < Iterations;
        }

        private static byte[] DeriveHash(string password, byte[] salt, int iterations)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(HashSize);
            }
        }

        private static bool TryParse(string storedHash, out int iterations, out byte[] salt, out byte[] hash)
        {
            iterations = 0;
            salt = null;
            hash = null;

            string[] parts = (storedHash ?? "").Split('$');
            if (parts.Length != 4 || parts[0] != Algorithm)
                return false;

            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) || iterations < 1)
                return false;

            try
            {
                salt = Convert.FromBase64String(parts[2]);
                hash = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            return salt.Length == SaltSize && hash.Length == HashSize;
        }

        private static bool IsLegacyHash(string storedHash)
        {
            if (storedHash.Length != LegacyHashLength)
                return false;

            foreach (char c in storedHash)
            {
                if (!Uri.IsHexDigit(c))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Old unsalted format, used only to check accounts that have not been upgraded yet
        /// </summary>
        private static string LegacyHash(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        /// <summary>
        /// Compare without stopping at the first difference, so the time does not depend on the content
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            int difference = 0;
            for (int i = 0; i < a.Length; i++)
            {
                difference |= a[i] ^ b[i];
            }
            return difference == 0;
        }
    }
}
