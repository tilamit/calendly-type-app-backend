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

            // Get user info from Google
            var credential = new UserCredential(flow, "user", tokenResponse);
            var service = new Oauth2Service(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "Meeting Scheduler"
            });

            var userInfo = await service.Userinfo.Get().ExecuteAsync();

            // Create or update user
            var userDto = new UserDto
            {
                Email = userInfo.Email,
                Name = userInfo.Name,
                ProfilePicture = userInfo.Picture
            };

            var user = await _userService.CreateOrUpdateUserAsync(userDto);

            // Save or update calendar sync information (Refresh token, never sent to frontend)
            await SaveOrUpdateCalendarSync(user.Id, tokenResponse);

            // Generate JWT token (Short-lived)
            var jwtToken = GenerateJwtToken(user);

            return new AuthResponse
            {
                Token = jwtToken,
                ExpiresAt = DateTime.UtcNow.AddHours(1), // JWT expiry
                User = user
                // No refresh token sent to frontend
            };
        }

        private async Task SaveOrUpdateCalendarSync(Guid userId, TokenResponse tokenResponse)
        {
            var calendarSync = await _context.CalendarSyncs
                .FirstOrDefaultAsync(cs => cs.UserId == userId);

            if (calendarSync == null)
            {
                calendarSync = new CalendarSync
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    GoogleAccessToken = tokenResponse.AccessToken,
                    GoogleRefreshToken = tokenResponse.RefreshToken, // Stored only in database
                    TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600),
                    GoogleCalendarId = "primary", // Default calendar
                    IsSyncing = false,
                    LastSyncedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                _context.CalendarSyncs.Add(calendarSync);
            }
            else
            {
                calendarSync.GoogleAccessToken = tokenResponse.AccessToken;
                calendarSync.GoogleRefreshToken = tokenResponse.RefreshToken ?? calendarSync.GoogleRefreshToken;
                calendarSync.TokenExpiry = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresInSeconds ?? 3600);
                calendarSync.UpdatedAt = DateTime.UtcNow;
                _context.CalendarSyncs.Update(calendarSync);
            }

            await _context.SaveChangesAsync();
        }

        // Refresh Google access token (Server-side only)
        private async Task<TokenResponse> RefreshGoogleTokenAsync(string refreshToken)
        {
            var googleConfig = _configuration.GetSection("Google");
            var clientId = googleConfig["ClientId"];
            var clientSecret = googleConfig["ClientSecret"];

            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = clientId,
                    ClientSecret = clientSecret
                }
            });

            var tokenResponse = await flow.RefreshTokenAsync("user", refreshToken, CancellationToken.None);

            return tokenResponse;
        }

        // Refresh JWT token using stored refresh token (Server-side only)
        public async Task<AuthResponse> RefreshJwtTokenAsync(string userId)
        {
            var user = await _userService.GetUserAsync(Guid.Parse(userId));
            if (user == null)
                throw new UnauthorizedAccessException("User not found");

            var calendarSync = await _context.CalendarSyncs
                .FirstOrDefaultAsync(cs => cs.UserId == Guid.Parse(userId));

            if (calendarSync == null)
                throw new UnauthorizedAccessException("No calendar sync found");

            // Check if Google token is expired or about to expire
            if (calendarSync.TokenExpiry <= DateTime.UtcNow.AddMinutes(5))
            {
                try
                {
                    // Refresh Google token using stored refresh token
                    var newTokenResponse = await RefreshGoogleTokenAsync(calendarSync.GoogleRefreshToken);

                    // Update database with new tokens
                    calendarSync.GoogleAccessToken = newTokenResponse.AccessToken;
                    calendarSync.TokenExpiry = DateTime.UtcNow.AddSeconds(newTokenResponse.ExpiresInSeconds ?? 3600);
                    calendarSync.UpdatedAt = DateTime.UtcNow;

                    await _context.SaveChangesAsync();
                }
                catch (Exception)
                {
                    // If refresh fails, token is invalid/expired
                    throw new UnauthorizedAccessException("Google token expired and can't be refreshed");
                }
            }

            // Generate new JWT token
            var newJwtToken = GenerateJwtToken(user);

            return new AuthResponse
            {
                Token = newJwtToken,
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                User = user
                // No refresh token sent to frontend
            };
        }

        // Validate token and check Google token status
        public async Task<TokenValidationResult> ValidateTokenWithGoogleStatusAsync(string token)
        {
            var jwtConfig = _configuration.GetSection("Jwt");
            var secret = jwtConfig["Secret"] ?? "your-super-secret-key-with-at-least-32-characters";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = jwtConfig["Issuer"] ?? "MeetingScheduler",
                    ValidateAudience = true,
                    ValidAudience = jwtConfig["Audience"] ?? "MeetingSchedulerUsers",
                    ClockSkew = TimeSpan.Zero,
                    ValidateLifetime = true
                }, out SecurityToken validatedToken);

                // Get user ID from token
                var userIdClaim = principal.FindFirst("sub");
                string userId = "";
                foreach (var claim in principal.Claims)
                {
                    if (claim.Type.Contains("sub", StringComparison.OrdinalIgnoreCase) ||
                        claim.Type.Contains("id", StringComparison.OrdinalIgnoreCase) ||
                        claim.Type.Contains("nameidentifier", StringComparison.OrdinalIgnoreCase))
                    {
                        if (Guid.TryParse(claim.Value, out _))
                        {
                            userId = claim.Value;
                            Console.WriteLine($"Found via partial match '{claim.Type}': {userId}");
                            break;
                        }
                    }
                }

                if (userId == null)
                    return new TokenValidationResult { IsValid = false, RequiresRefresh = false };

                // Check Google token status
                var calendarSync = await _context.CalendarSyncs
                    .FirstOrDefaultAsync(cs => cs.UserId == Guid.Parse(userId));

                if (calendarSync == null)
                    return new TokenValidationResult { IsValid = false, RequiresRefresh = false };

                // Check if Google token needs refresh
                bool requiresRefresh = calendarSync.TokenExpiry <= DateTime.UtcNow.AddMinutes(5);

                return new TokenValidationResult
                {
                    IsValid = true,
                    RequiresRefresh = requiresRefresh,
                    UserId = userId
                };
            }
            catch (SecurityTokenExpiredException)
            {
                // JWT is expired, but we might still be able to refresh if Google token is valid
                // Extract userId from expired token
                var jwtToken = tokenHandler.ReadJwtToken(token);
                var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);

                if (userIdClaim != null)
                {
                    var calendarSync = await _context.CalendarSyncs
                        .FirstOrDefaultAsync(cs => cs.UserId == Guid.Parse(userIdClaim.Value));

                    if (calendarSync != null && calendarSync.TokenExpiry > DateTime.UtcNow)
                    {
                        return new TokenValidationResult
                        {
                            IsValid = false,
                            RequiresRefresh = true,
                            UserId = userIdClaim.Value
                        };
                    }
                }

                return new TokenValidationResult { IsValid = false, RequiresRefresh = false };
            }
            catch
            {
                return new TokenValidationResult { IsValid = false, RequiresRefresh = false };
            }
        }

        private string GenerateJwtToken(UserDto user)
        {
            var jwtConfig = _configuration.GetSection("Jwt");
            var secret = jwtConfig["Secret"] ?? "your-super-secret-key-with-at-least-32-characters";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("sub", user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.Name),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtConfig["Issuer"] ?? "MeetingScheduler",
                audience: jwtConfig["Audience"] ?? "MeetingSchedulerUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1), // Short-lived JWT
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<bool> ValidateTokenAsync(string token)
        {
            var result = await ValidateTokenWithGoogleStatusAsync(token);
            return result.IsValid;
        }
    }

    // New helper class
    public class TokenValidationResult
    {
        public bool IsValid { get; set; }
        public bool RequiresRefresh { get; set; }
        public string UserId { get; set; }
    }
}