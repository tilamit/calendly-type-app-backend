using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace MeetingScheduler.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Get user by ID
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>User details</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(Guid id)
        {
            try
            {
                var user = await _userService.GetUserAsync(id);
                if (user == null)
                    return NotFound(new { message = $"User with ID {id} not found" });

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error retrieving user: {ex.Message}" });
            }
        }

        /// <summary>
        /// Get user by email
        /// </summary>
        /// <param name="email">User email</param>
        /// <returns>User details</returns>
        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetUserByEmail(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    return BadRequest(new { message = "Email is required" });

                var user = await _userService.GetUserByEmailAsync(email);
                if (user == null)
                    return NotFound(new { message = $"User with email {email} not found" });

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error retrieving user: {ex.Message}" });
            }
        }

        /// <summary>
        /// Create or update user
        /// </summary>
        /// <param name="userDto">User data</param>
        /// <returns>Created/updated user</returns>
        [HttpPost]
        public async Task<IActionResult> CreateOrUpdateUser([FromBody] UserDto userDto)
        {
            try
            {
                if (userDto == null)
                    return BadRequest(new { message = "User data is required" });

                if (string.IsNullOrWhiteSpace(userDto.Email))
                    return BadRequest(new { message = "Email is required" });

                if (string.IsNullOrWhiteSpace(userDto.Name))
                    return BadRequest(new { message = "Name is required" });

                var createdOrUpdatedUser = await _userService.CreateOrUpdateUserAsync(userDto);

                return CreatedAtAction(nameof(GetUserById), new { id = createdOrUpdatedUser.Id }, createdOrUpdatedUser);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error creating/updating user: {ex.Message}" });
            }
        }

        /// <summary>
        /// Check if user exists by email
        /// </summary>
        /// <param name="email">Email to check</param>
        /// <returns>Boolean indicating if user exists</returns>
        [HttpGet("exists/{email}")]
        public async Task<IActionResult> CheckUserExists(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    return BadRequest(new { message = "Email is required" });

                var user = await _userService.GetUserByEmailAsync(email);
                var exists = user != null;

                return Ok(new
                {
                    email,
                    exists,
                    userId = exists ? user.Id : (Guid?)null
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error checking user existence: {ex.Message}" });
            }
        }

        /// <summary>
        /// Health check endpoint for users
        /// </summary>
        /// <returns>Service status</returns>
        [HttpGet("health")]
        public IActionResult HealthCheck()
        {
            return Ok(new
            {
                status = "healthy",
                service = "Users API",
                timestamp = DateTime.UtcNow
            });
        }
    }
}