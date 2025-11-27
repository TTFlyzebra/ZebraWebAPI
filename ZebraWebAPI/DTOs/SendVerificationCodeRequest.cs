using System.ComponentModel.DataAnnotations;

namespace ZebraWebAPI.DTOs
{
    public class SendVerificationCodeRequest
    {
        [Required(ErrorMessage = "手机号码不能为空")]
        [RegularExpression(@"^1[3-9]\d{9}$", ErrorMessage = "请输入有效的手机号码")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}

