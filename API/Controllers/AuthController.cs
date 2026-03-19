using Google.Apis.Auth.OAuth2.Requests;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.Tasks;
using RefreshTokenRequest = MeetingScheduler.Application.DTOs.RefreshTokenRequest;

namespace MeetingScheduler.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly GoogleAuthService _googleAuthService;

        public AuthController(IAuthService authService, GoogleAuthService googleAuthService)
        {
            _authService = authService;
            _googleAuthService = googleAuthService;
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
            var result = await _googleAuthService.ValidateTokenWithGoogleStatusAsync(token);
            return Ok(new
            {
                isValid = result.IsValid,
                requiresRefresh = result.RequiresRefresh
            });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            try
            {
                var response = await _googleAuthService.RefreshJwtTokenAsync(request.UserId);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { error = ex.Message, requiresReauth = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to refresh token" });
            }
        }
    }
}