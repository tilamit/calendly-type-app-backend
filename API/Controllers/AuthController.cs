using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;

namespace MeetingScheduler.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet("google")]
        public async Task<IActionResult> InitiateGoogleAuth([FromQuery] string redirectUri = "http://localhost:4200/auth/callback")
        {
            var response = await _authService.GetGoogleAuthUrlAsync(redirectUri);
            return Ok(response);
        }

        [HttpPost("google/callback")]
        public async Task<IActionResult> GoogleCallback([FromBody] GoogleAuthRequest request)
        {
            request.RedirectUri = "http://localhost:4200/auth/callback";
            var response = await _authService.HandleGoogleCallbackAsync(request);
            return Ok(response);
        }

        [HttpGet("validate")]
        public async Task<IActionResult> ValidateToken([FromQuery] string token)
        {
            var isValid = await _authService.ValidateTokenAsync(token);
            return Ok(new { isValid });
        }
    }
}