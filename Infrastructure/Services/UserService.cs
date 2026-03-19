using System;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace MeetingScheduler.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<UserDto> GetUserAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return null;

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                ProfilePicture = user.ProfilePicture
            };
        }

        public async Task<UserDto> GetUserByEmailAsync(string email)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
                return null;

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                Name = user.Name,
                ProfilePicture = user.ProfilePicture
            };
        }

        public async Task<UserDto> CreateOrUpdateUserAsync(UserDto userDto)
        {
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == userDto.Email);

            if (existingUser == null)
            {
                // Create new user
                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = userDto.Email,
                    Name = userDto.Name,
                    ProfilePicture = userDto.ProfilePicture,
                    GoogleId = userDto.Email,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                userDto.Id = user.Id;
                return userDto;
            }
            else
            {
                // Update existing user
                existingUser.Name = userDto.Name;
                existingUser.ProfilePicture = userDto.ProfilePicture;
                existingUser.UpdatedAt = DateTime.UtcNow;

                _context.Users.Update(existingUser);
                await _context.SaveChangesAsync();

                userDto.Id = existingUser.Id;
                return userDto;
            }
        }
    }
}