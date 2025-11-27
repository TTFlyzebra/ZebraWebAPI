using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ZebraWebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UserController : ControllerBase
    {
        /// <summary>
        /// 获取当前用户信息
        /// </summary>
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var phoneNumber = User.FindFirstValue(ClaimTypes.MobilePhone);

            return Ok(new
            {
                UserId = userId,
                PhoneNumber = phoneNumber
            });
        }
    }
}

