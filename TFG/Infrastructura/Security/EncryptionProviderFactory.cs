using SoftFluent.EntityFrameworkCore.DataEncryption.Providers;
using SoftFluent.EntityFrameworkCore.DataEncryption;
using System.Security.Cryptography;

namespace Infrastructura.Security
{
    class EncryptionProviderFactory
    {
        internal static IEncryptionProvider CreateProviderFromString(string keyWord)
        {
            byte[] salt = "CLEONC0722TFG"u8.ToArray();

            int iterations = 73;

            byte[] key = Rfc2898DeriveBytes.Pbkdf2(keyWord, salt, iterations, HashAlgorithmName.SHA3_512, 32);
            byte[] iv = Rfc2898DeriveBytes.Pbkdf2(keyWord, salt, iterations, HashAlgorithmName.SHA3_512, 16);

            return new AesProvider(key, iv);
        }
    }
}
