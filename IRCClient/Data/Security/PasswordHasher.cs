using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace IRCClient.Data.Security
{
    public static class PasswordHasher
    {
        // PBKDF2
        public static void CreateHash(string password, out byte[] hash, out byte[] salt)
        {
            salt = RandomNumberGenerator.GetBytes(16);

            using var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                salt,
                100_000,
                HashAlgorithmName.SHA256
            );

            hash = pbkdf2.GetBytes(32); // 256-bit
        }

        public static bool Verify(string password, byte[] storedHash, byte[] storedSalt)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(
                password,
                storedSalt,
                100_000,
                HashAlgorithmName.SHA256
            );

            var computed = pbkdf2.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(computed, storedHash);
        }
    }
}

