using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeetingScheduler.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AvailabilityController : ControllerBase
    {
        private readonly IAvailabilityService _availabilityService;

        public AvailabilityController(IAvailabilityService availabilityService)
        {
            _availabilityService = availabilityService;
        }

        [HttpPost("{userId}")]
        public async Task<IActionResult> CreateAvailabilitySlot(Guid userId, [FromBody] CreateAvailabilitySlotDto dto)
        {
            var slot = await _availabilityService.CreateAvailabilitySlotAsync(userId, dto);
            return Ok(slot);
        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetUserAvailabilitySlots(Guid userId)
        {
            string guidString = "22222222-2222-2222-2222-222222222222";
            userId = Guid.Parse(guidString);
            var slots = await _availabilityService.GetUserAvailabilitySlotsAsync(userId);
            return Ok(slots);
        }

        [HttpGet("{userId}/available-slots")]
        public async Task<IActionResult> GetAvailableSlots(Guid userId, [FromQuery] DateTime date)
        {
            var slots = await _availabilityService.GetAvailableSlotsAsync(userId, date);
            return Ok(slots);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAvailabilitySlot(Guid id, [FromBody] UpdateAvailabilitySlotDto dto)
        {
            var slot = await _availabilityService.UpdateAvailabilitySlotAsync(id, dto);
            if (slot == null)
                return NotFound(new { Message = "Availability slot not found" });

            return Ok(slot);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAvailabilitySlot(Guid id)
        {
            var success = await _availabilityService.DeleteAvailabilitySlotAsync(id);
            if (!success)
                return NotFound(new { Message = "Availability slot not found" });

            return Ok(new { Message = "Availability slot deleted successfully" });
        }
    }
}