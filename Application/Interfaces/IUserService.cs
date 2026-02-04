using System;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;

namespace MeetingScheduler.Application.Interfaces
{
    public interface IUserService
    {
        Task<UserDto> GetUserAsync(Guid userId);
        Task<UserDto> GetUserByEmailAsync(string email);
        Task<UserDto> CreateOrUpdateUserAsync(UserDto userDto);
    }
}