using System.Collections.Concurrent;

namespace ZebraWebAPI.Services
{
    public interface IVerificationCodeService
    {
        string GenerateCode(string phoneNumber);
        bool ValidateCode(string phoneNumber, string code);
    }

    public class VerificationCodeService : IVerificationCodeService
    {
        private readonly ConcurrentDictionary<string, (string Code, DateTime ExpiryTime)> _codes = new();
        private readonly TimeSpan _codeExpiry = TimeSpan.FromMinutes(5);

        public string GenerateCode(string phoneNumber)
        {
            // 生成6位随机数字验证码
            var random = new Random();
            var code = random.Next(100000, 999999).ToString();

            var expiryTime = DateTime.UtcNow.Add(_codeExpiry);
            _codes.AddOrUpdate(phoneNumber, (code, expiryTime), (key, oldValue) => (code, expiryTime));

            // 在实际项目中，这里应该调用短信服务发送验证码
            // 为了演示，我们直接输出到控制台
            Console.WriteLine($"验证码发送到 {phoneNumber}: {code} (有效期5分钟)");

            return code;
        }

        public bool ValidateCode(string phoneNumber, string code)
        {
            if (!_codes.TryGetValue(phoneNumber, out var stored))
            {
                return false;
            }

            if (DateTime.UtcNow > stored.ExpiryTime)
            {
                _codes.TryRemove(phoneNumber, out _);
                return false;
            }

            if (stored.Code == code)
            {
                _codes.TryRemove(phoneNumber, out _);
                return true;
            }

            return false;
        }
    }
}

