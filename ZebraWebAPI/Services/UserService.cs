using Microsoft.EntityFrameworkCore;
using ZebraWebAPI.Data;
using ZebraWebAPI.DTOs;
using ZebraWebAPI.Models;
using BCrypt.Net;

namespace ZebraWebAPI.Services
{
    public interface IUserService
    {
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task<bool> UserExistsAsync(string phoneNumber);
    }

    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly IJwtService _jwtService;

        public UserService(
            ApplicationDbContext context,
            IVerificationCodeService verificationCodeService,
            IJwtService jwtService)
        {
            _context = context;
            _verificationCodeService = verificationCodeService;
            _jwtService = jwtService;
        }

        public async Task<bool> UserExistsAsync(string phoneNumber)
        {
            return await _context.Users.AnyAsync(u => u.PhoneNumber == phoneNumber);
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            // 验证验证码
            if (!_verificationCodeService.ValidateCode(request.PhoneNumber, request.VerificationCode))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "验证码无效或已过期"
                };
            }

            // 检查用户是否已存在
            if (await UserExistsAsync(request.PhoneNumber))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "该手机号码已被注册"
                };
            }

            // 创建新用户
            var user = new User
            {
                PhoneNumber = request.PhoneNumber,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                NickName = request.NickName ?? $"用户{request.PhoneNumber.Substring(7)}",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // 生成JWT Token
            var token = _jwtService.GenerateToken(user.Id, user.PhoneNumber);

            return new AuthResponse
            {
                Success = true,
                Token = token,
                Message = "注册成功",
                User = new UserInfo
                {
                    Id = user.Id,
                    PhoneNumber = user.PhoneNumber,
                    NickName = user.NickName
                }
            };
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber);

            if (user == null || !user.IsActive)
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "手机号码或密码错误"
                };
            }

            // 验证密码
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return new AuthResponse
                {
                    Success = false,
                    Message = "手机号码或密码错误"
                };
            }

            // 更新最后登录时间
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 生成JWT Token
            var token = _jwtService.GenerateToken(user.Id, user.PhoneNumber);

            return new AuthResponse
            {
                Success = true,
                Token = token,
                Message = "登录成功",
                User = new UserInfo
                {
                    Id = user.Id,
                    PhoneNumber = user.PhoneNumber,
                    NickName = user.NickName
                }
            };
        }
    }
}

