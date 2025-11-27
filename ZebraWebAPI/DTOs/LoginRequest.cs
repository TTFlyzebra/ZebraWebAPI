using System.ComponentModel.DataAnnotations;

namespace ZebraWebAPI.DTOs
{
    public class LoginRequest
    {
        [Required(ErrorMessage = "手机号码不能为空")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "密码不能为空")]
        public string Password { get; set; } = string.Empty;
    }
}

