using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;

namespace MeetingScheduler.Application.Interfaces
{
    public interface ICalendarService
    {
        Task<SyncResponseDto> SyncBookingToCalendarAsync(Guid userId, Guid bookingId);
        Task<List<CalendarEventDto>> GetCalendarEventsAsync(Guid userId, DateTime start, DateTime end);
        Task<bool> UpdateCalendarEventAsync(Guid userId, string eventId, CalendarEventDto eventDto);
        Task<bool> DeleteCalendarEventAsync(Guid userId, string eventId);
    }
}