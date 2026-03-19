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
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto dto)
        {
            Guid? parsedGuid = dto.AvailabilitySlotId;
            var response = await _bookingService.CreateBookingAsync(dto);
            if (!response.Success)
                return BadRequest(new { response.Message });

            return Ok(response);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetBooking(Guid id)
        {
            var response = await _bookingService.GetBookingAsync(id);
            if (!response.Success)
                return NotFound(new { response.Message });

            return Ok(response);
        }

        [HttpGet("user/{userId}")]
        [Authorize]
        public async Task<IActionResult> GetUserBookings(Guid userId)
        {
            var bookings = await _bookingService.GetUserBookingsAsync(userId);
            return Ok(bookings);
        }

        [HttpGet("link/{bookingLink}")]
        public async Task<IActionResult> GetBookingByLink(string bookingLink)
        {
            var booking = await _bookingService.GetBookingByLinkAsync(bookingLink);
            if (booking == null)
                return NotFound(new { Message = "Booking not found" });

            return Ok(booking);
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateBooking(Guid id, [FromBody] UpdateBookingDto dto)
        {
            var response = await _bookingService.UpdateBookingAsync(id, dto);
            if (!response.Success)
                return BadRequest(new { response.Message });

            return Ok(response);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteBooking(Guid id)
        {
            var success = await _bookingService.DeleteBookingAsync(id);
            if (!success)
                return NotFound(new { Message = "Booking not found or could not be deleted" });

            return Ok(new { Message = "Booking deleted successfully" });
        }

        [HttpGet("user/{userId}/range")]
        [Authorize]
        public async Task<IActionResult> GetUserBookingsByDateRange(Guid userId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate)
        {
            // Set default time to start/end of day if only date is provided
            if (startDate.TimeOfDay == TimeSpan.Zero)
            {
                startDate = startDate.Date;
            }

            if (endDate.TimeOfDay == TimeSpan.Zero)
            {
                endDate = endDate.Date.AddDays(1).AddTicks(-1);
            }

            var bookings = await _bookingService.GetUserBookingsByDateRangeAsync(userId, startDate, endDate);
            return Ok(bookings);
        }
    }
}