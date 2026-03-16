using System.Security.Cryptography;
using System.Text;

namespace RegApi.Services
{
    public interface IApiCryptoService
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
    }

    public class ApiCryptoService : IApiCryptoService
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public ApiCryptoService(IConfiguration config)
        {
            // We read the RAW string characters as bytes (16 chars = 128 bits)
            var keyString = config["AESSettings:Key"];
            var ivString = config["AESSettings:IV"];

            if (string.IsNullOrEmpty(keyString) || string.IsNullOrEmpty(ivString))
                throw new Exception("AESSettings are missing in appsettings.json");

            _key = Encoding.UTF8.GetBytes(keyString);
            _iv = Encoding.UTF8.GetBytes(ivString);
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return plainText;

            using (var aes = Aes.Create())
            {
                aes.Key = _key;
                aes.IV = _iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;

            // Handle cases where the client sends raw JSON by mistake (Debug friendly)
            if (cipherText.Trim().StartsWith("{")) return cipherText;

            try
            {
                var buffer = Convert.FromBase64String(cipherText);

                using (var aes = Aes.Create())
                {
                    aes.Key = _key;
                    aes.IV = _iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                    using (var ms = new MemoryStream(buffer))
                    using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    using (var sr = new StreamReader(cs))
                    {
                        return sr.ReadToEnd();
                    }
                }
            }
            catch
            {
                // If decryption fails, throw a specific error so we know why
                throw new Exception("Decryption Failed: Invalid Payload or Key.");
            }
        }
    }
}