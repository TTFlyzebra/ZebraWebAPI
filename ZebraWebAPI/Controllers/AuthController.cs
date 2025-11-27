using Microsoft.AspNetCore.Mvc;
using ZebraWebAPI.DTOs;
using ZebraWebAPI.Services;

namespace ZebraWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IUserService userService,
            IVerificationCodeService verificationCodeService,
            ILogger<AuthController> logger)
        {
            _userService = userService;
            _verificationCodeService = verificationCodeService;
            _logger = logger;
        }

        /// <summary>
        /// 发送验证码
        /// </summary>
        [HttpPost("send-verification-code")]
        public IActionResult SendVerificationCode([FromBody] SendVerificationCodeRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                _verificationCodeService.GenerateCode(request.PhoneNumber);
                return Ok(new { Success = true, Message = "验证码已发送" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "发送验证码失败");
                return StatusCode(500, new { Success = false, Message = "发送验证码失败" });
            }
        }

        /// <summary>
        /// 用户注册
        /// </summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _userService.RegisterAsync(request);
            
            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        /// <summary>
        /// 用户登录
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _userService.LoginAsync(request);
            
            if (result.Success)
            {
                return Ok(result);
            }

            return Unauthorized(result);
        }
    }
}

