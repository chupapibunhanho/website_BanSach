using System;
using System.Collections.Generic;
using System.Linq;

namespace webstie_BanSach.Security
{
    public static class PasswordPolicy
    {
        private static readonly HashSet<string> Common = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "Password1!", "Password123!", "Password1234!", "Password@123", "P@ssw0rd", "P@ssw0rd!", "P@ssw0rd1", "P@ssw0rd123", "Admin123!", "Admin@123", "Qwerty123!", "Qwerty@123", "Welcome1!", "Welcome123!", "Abc123!@#", "Abc12345!", "12345678Aa!", "Aa123456!", "Test1234!", "Letmein1!"
        };
        public static bool IsValid(string password, string email, string fullName)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 255) return false;
            if (!password.Any(c => c >= 'A' && c <= 'Z') || !password.Any(c => c >= 'a' && c <= 'z') || !password.Any(c => c >= '0' && c <= '9') || !password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c))) return false;
            if (Common.Contains(password)) return false;
            var e = (email ?? "").Trim(); var at = e.IndexOf('@'); var local = at > 0 ? e.Substring(0, at) : e;
            return !string.Equals(password, e, StringComparison.OrdinalIgnoreCase) && !string.Equals(password, fullName, StringComparison.OrdinalIgnoreCase) && (local.Length < 4 || !string.Equals(password, local, StringComparison.OrdinalIgnoreCase));
        }
    }
}