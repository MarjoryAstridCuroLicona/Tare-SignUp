using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using UESAN.Ecommerce.CORE.Core.DTOs;
using UESAN.Ecommerce.CORE.Core.Interfaces;

namespace UESAN.Ecommerce.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpPost("signin")]
        public async Task<IActionResult> SignIn([FromBody] SignInRequestDTO request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email and password are required.");

            var user = await _userService.SignIn(request.Email, request.Password);
            if (user == null)
                return Unauthorized();

            return Ok(user);
        }

        [HttpPost("signup")]
        public async Task<IActionResult> SignUp([FromBody] SignUpRequestDTO signUpRequestDTO)
        {
            if (signUpRequestDTO == null || string.IsNullOrWhiteSpace(signUpRequestDTO.Email) || string.IsNullOrWhiteSpace(signUpRequestDTO.Password))
                return BadRequest("Email and password are required.");

            var user = await _userService.SignUp(signUpRequestDTO);
            if (user == null)
                return BadRequest("Unable to create user.");

            // Return created user with token
            return Created($"/api/user/{user.Id}", user);
        }
    }
}
