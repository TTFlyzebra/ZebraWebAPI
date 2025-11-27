using System.ComponentModel.DataAnnotations;

namespace ZebraWebAPI.DTOs
{
    public class RegisterRequest
    {
        [Required(ErrorMessage = "手机号码不能为空")]
        [RegularExpression(@"^1[3-9]\d{9}$", ErrorMessage = "请输入有效的手机号码")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "验证码不能为空")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "验证码必须是6位数字")]
        public string VerificationCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "密码不能为空")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "密码长度必须在6-100个字符之间")]
        public string Password { get; set; } = string.Empty;

        public string? NickName { get; set; }
    }
}

