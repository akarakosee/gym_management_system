using System.Security.Cryptography;

namespace FitnessCenter.Web.Helpers
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;

        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        // Şifre doğrulaması yapıyorum
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword))
                return false;

            if (!hashedPassword.Contains('.'))
                return password == hashedPassword;

            var parts = hashedPassword.Split('.');
            if (parts.Length != 3)
                return password == hashedPassword;

            if (!int.TryParse(parts[0], out var iterations))
                return false;

            var salt = Convert.FromBase64String(parts[1]);
            var hash = Convert.FromBase64String(parts[2]);

            var testHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                hash.Length);

            return CryptographicOperations.FixedTimeEquals(hash, testHash);
        }

        public static bool NeedsRehash(string hashedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword))
                return true;

            if (!hashedPassword.Contains('.'))
                return true;

            var parts = hashedPassword.Split('.');
            if (parts.Length != 3)
                return true;

            if (!int.TryParse(parts[0], out var iterations))
                return true;

            return iterations < Iterations;
        }
    }
}
