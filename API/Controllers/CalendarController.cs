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
    public class CalendarController : ControllerBase
    {
        private readonly ICalendarService _calendarService;

        public CalendarController(ICalendarService calendarService)
        {
            _calendarService = calendarService;
        }

        [HttpPost("sync/{userId}/{bookingId}")]
        public async Task<IActionResult> SyncBooking(Guid userId, Guid bookingId)
        {
            var result = await _calendarService.SyncBookingToCalendarAsync(userId, bookingId);
            return Ok(result);
        }

        [HttpGet("events/{userId}")]
        public async Task<IActionResult> GetEvents(Guid userId, [FromQuery] DateTime start, [FromQuery] DateTime end)
        {
            var events = await _calendarService.GetCalendarEventsAsync(userId, start, end);
            return Ok(events);
        }
    }
}