
using Konscious.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;



namespace Infrastructura.Security
{
    public static class Encript
    {

        /// <summary>
        /// Codigo utilizado para hashear con Argon 2, Devuelve la contrasena hasheada y el salt utilizado para el hash
        /// </summary>
        /// <param name="codigo">La palabra a codificar o hashear</param>
        /// <returns></returns>
        public static (string hashedPassword, byte[] saltWord) EncriptPassword(string password)
        {
            int saltSize = 32; // Tamaño del salt en bytes
            byte[] saltWord = GenerateRandomSalt(saltSize);
            var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password));

            // Set the parameters
            argon2.Salt = saltWord;
            argon2.DegreeOfParallelism = 5; // Number of threads
            argon2.MemorySize = 15628;      // Amount of memory (in KiB)
            argon2.Iterations = 5;          // Number of iterations

            // Encode the password
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] hashedPassword = argon2.GetBytes(32); // Usar un hash de 32 bytes

            // Convert the hashed password to a string for storage
            string encodedPassword = Convert.ToBase64String(hashedPassword);

            return (encodedPassword, saltWord);
        }

        /// <summary>
        /// Metodo para generar un salt al azar 
        /// </summary>
        /// <param name="size">Tamano del salt</param>
        /// <returns></returns>
        private static byte[] GenerateRandomSalt(int size)
        {
            byte[] salt = new byte[size];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            return salt;
        }

        /// <summary>
        /// Metodo para verificar si una password es igual a la que se tenga guardada
        /// </summary>
        /// <param name="passwordToVerify">password a verificar</param>
        /// <param name="saltWord">Salt utilizado para el hash del password</param>
        /// <param name="hashedPassword">Hash del password real</param>
        /// <returns></returns>
        public static bool VerifyPassword(string passwordToVerify, byte[] saltWord, string hashedPassword)
        {
            var argon2 = new Argon2id(Encoding.UTF8.GetBytes(passwordToVerify));

            // Set the parameters
            argon2.Salt = saltWord;
            argon2.DegreeOfParallelism = 3; // Number of threads
            argon2.MemorySize = 15625;      // Amount of memory (in KiB)
            argon2.Iterations = 3;          // Number of iterations

            // Encode the password
            byte[] passwordBytes = Encoding.UTF8.GetBytes(passwordToVerify);
            byte[] hashedPasswordBytes = Convert.FromBase64String(hashedPassword);

            // Verify the password
            byte[] actualHashedPassword = argon2.GetBytes(hashedPasswordBytes.Length); // Obtener hash con la misma longitud
            bool contraseñasIguales = actualHashedPassword.SequenceEqual(hashedPasswordBytes);

            return contraseñasIguales;
        }
    }
}
