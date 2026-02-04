using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;

namespace MeetingScheduler.Application.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse> GetGoogleAuthUrlAsync(string redirectUri);
        Task<AuthResponse> HandleGoogleCallbackAsync(GoogleAuthRequest request);
        Task<bool> ValidateTokenAsync(string token);
    }
}