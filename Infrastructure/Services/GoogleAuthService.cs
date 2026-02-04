using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Google.Apis.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Oauth2.v2;
using Google.Apis.Oauth2.v2.Data;
using Google.Apis.Services;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace MeetingScheduler.Infrastructure.Services
{
    public class GoogleAuthService : IAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly IUserService _userService;

        public GoogleAuthService(IConfiguration configuration, ApplicationDbContext context, IUserService userService)
        {
            _configuration = configuration;
            _context = context;
            _userService = userService;
        }

        public Task<LoginResponse> GetGoogleAuthUrlAsync(string redirectUri)
        {
            var googleConfig = _configuration.GetSection("Google");
            var clientId = googleConfig["ClientId"];
            
            var authUrl = $"https://accounts.google.com/o/oauth2/v2/auth?" +
                $"client_id={clientId}&" +
                $"redirect_uri={Uri.EscapeDataString(redirectUri)}&" +
                $"response_type=code&" +
                $"scope={Uri.EscapeDataString("openid email profile https://www.googleapis.com/auth/calendar")}&" +
                $"access_type=offline&" +
                $"prompt=consent";

            return Task.FromResult(new LoginResponse { AuthUrl = authUrl });
        }

        public async Task<AuthResponse> HandleGoogleCallbackAsync(GoogleAuthRequest request)
        {
            var googleConfig = _configuration.GetSection("Google");
            var clientId = googleConfig["ClientId"];
            var clientSecret = googleConfig["ClientSecret"];

            // Exchange authorization code for tokens
            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = clientId,
                    ClientSecret = clientSecret
                },
                Scopes = new[] { 
                    "openid", 
                    "email", 
                    "profile", 
                    "https://www.googleapis.com/auth/calendar" 
                }
            });

            var tokenResponse = await flow.ExchangeCodeForTokenAsync(
                "user",
                request.Code,
                request.RedirectUri,
                CancellationToken.None
            );

            //Get user info from Google
            var credential = new UserCredential(flow, "user", tokenResponse);
            var service = new Oauth2Service(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "Meeting Scheduler"
            });

            var userInfo = await service.Userinfo.Get().ExecuteAsync();

            //Create or update user
            var userDto = new UserDto
            {
                Email = userInfo.Email,
                Name = userInfo.Name,
                ProfilePicture = userInfo.Picture
            };

            var user = await _userService.CreateOrUpdateUserAsync(userDto);

            //Save calendar sync information
            var calendarSync = await _context.CalendarSyncs
                .FirstOrDefaultAsync(cs => cs.UserId == user.Id);

            if (calendarSync == null)
            {
                calendarSync = new CalendarSync
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    GoogleAccessToken = tokenResponse.AccessToken,
                    GoogleRefreshToken = tokenResponse.RefreshToken,
                    TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600),
                    CreatedAt = DateTime.UtcNow
                };
                _context.CalendarSyncs.Add(calendarSync);
            }
            else
            {
                calendarSync.GoogleAccessToken = tokenResponse.AccessToken;
                calendarSync.GoogleRefreshToken = tokenResponse.RefreshToken;
                calendarSync.TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600);
                calendarSync.UpdatedAt = DateTime.UtcNow;
                _context.CalendarSyncs.Update(calendarSync);
            }

            await _context.SaveChangesAsync();

            //Generate JWT token
            var jwtToken = GenerateJwtToken(user);

            return new AuthResponse
            {
                Token = jwtToken,
                RefreshToken = tokenResponse.RefreshToken,
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                User = user
            };
        }

        private string GenerateJwtToken(UserDto user)
        {
            var jwtConfig = _configuration.GetSection("Jwt");
            var secret = jwtConfig["Secret"] ?? "your-super-secret-key-with-at-least-32-characters";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.Name),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtConfig["Issuer"] ?? "MeetingScheduler",
                audience: jwtConfig["Audience"] ?? "MeetingSchedulerUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public Task<bool> ValidateTokenAsync(string token)
        {
            var jwtConfig = _configuration.GetSection("Jwt");
            var secret = jwtConfig["Secret"] ?? "your-super-secret-key-with-at-least-32-characters";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = jwtConfig["Issuer"] ?? "MeetingScheduler",
                    ValidateAudience = true,
                    ValidAudience = jwtConfig["Audience"] ?? "MeetingSchedulerUsers",
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                return Task.FromResult(validatedToken != null);
            }
            catch (SecurityTokenException)
            {
                //Expected / known invalid token scenarios -> Return false
                return Task.FromResult(false);
            }
            catch (ArgumentException)
            {
                //Malformed token or invalid input -> Treat as invalid
                return Task.FromResult(false);
            }
        }
    }
}