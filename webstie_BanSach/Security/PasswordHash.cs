using System;
using System.Security.Cryptography;

namespace webstie_BanSach.Security
{
    public static class PasswordHash
    {
        private const string Prefix = "$pbkdf2-sha256$210000$";
        public static string Create(string password)
        {
            var salt = new byte[16]; using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var kdf = new Rfc2898DeriveBytes(password, salt, 210000, HashAlgorithmName.SHA256))
                return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(kdf.GetBytes(32));
        }
        public static bool Verify(string stored, string password)
        {
            if (String.IsNullOrEmpty(stored) || String.IsNullOrEmpty(password)) return false;
            bool legacy = stored.StartsWith("pbkdf2:", StringComparison.Ordinal);
            if (!legacy && !stored.StartsWith(Prefix, StringComparison.Ordinal))
                return AuthSessions.FixedTimeEquals(stored, password);
            try {
                var parts = legacy ? stored.Substring(7).Split(':') : stored.Substring(Prefix.Length).Split('$');
                if (parts.Length != 2) return false;
                var salt = Convert.FromBase64String(parts[0]); var expected = Convert.FromBase64String(parts[1]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                using (var kdf = new Rfc2898DeriveBytes(password, salt, legacy ? 600000 : 210000, HashAlgorithmName.SHA256)) {
                    var actual = kdf.GetBytes(32); var diff = 0;
                    for (var i = 0; i < expected.Length; i++) diff |= actual[i] ^ expected[i];
                    return diff == 0;
                }
            } catch (FormatException) { return false; }
        }
    }
}