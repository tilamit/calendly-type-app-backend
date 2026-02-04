using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace MeetingScheduler.Infrastructure.Services
{
    public class GoogleCalendarService : ICalendarService
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public GoogleCalendarService(IConfiguration configuration, ApplicationDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        private async Task<CalendarService> GetCalendarServiceAsync(Guid userId)
        {
            var calendarSync = await _context.CalendarSyncs
                .FirstOrDefaultAsync(cs => cs.UserId == userId);

            if (calendarSync == null || string.IsNullOrEmpty(calendarSync.GoogleAccessToken))
                throw new UnauthorizedAccessException("User has not connected Google Calendar");

            var credential = GoogleCredential.FromAccessToken(calendarSync.GoogleAccessToken);
            
            return new CalendarService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "Meeting Scheduler"
            });
        }

        public async Task<SyncResponseDto> SyncBookingToCalendarAsync(Guid userId, Guid bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return new SyncResponseDto { Success = false, Message = "Booking not found" };

            var calendarService = await GetCalendarServiceAsync(userId);

            var calendarEvent = new Event
            {
                Summary = booking.MeetingTitle,
                Description = booking.MeetingDescription,
                Start = new EventDateTime { DateTime = booking.StartTime, TimeZone = "UTC" },
                End = new EventDateTime { DateTime = booking.EndTime, TimeZone = "UTC" },
                Attendees = new List<EventAttendee>
                {
                    new EventAttendee { Email = booking.User.Email, DisplayName = booking.User.Name },
                    new EventAttendee { Email = booking.GuestEmail, DisplayName = booking.GuestName }
                }
            };

            var request = calendarService.Events.Insert(calendarEvent, "primary");
            var createdEvent = await request.ExecuteAsync();

            booking.GoogleCalendarEventId = createdEvent.Id;
            _context.Bookings.Update(booking);
            await _context.SaveChangesAsync();

            return new SyncResponseDto 
            { 
                Success = true, 
                Message = "Booking synced to Google Calendar",
                EventId = createdEvent.Id
            };
        }

        public async Task<List<CalendarEventDto>> GetCalendarEventsAsync(Guid userId, DateTime start, DateTime end)
        {
            var calendarService = await GetCalendarServiceAsync(userId);

            var request = calendarService.Events.List("primary");
            request.TimeMin = start;
            request.TimeMax = end;
            request.ShowDeleted = false;
            request.SingleEvents = true;
            request.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;

            var events = await request.ExecuteAsync();

            var result = new List<CalendarEventDto>();
            foreach (var eventItem in events.Items)
            {
                result.Add(new CalendarEventDto
                {
                    Id = eventItem.Id,
                    Summary = eventItem.Summary,
                    Description = eventItem.Description,
                    Start = eventItem.Start.DateTime ?? DateTime.Parse(eventItem.Start.Date),
                    End = eventItem.End.DateTime ?? DateTime.Parse(eventItem.End.Date),
                    Status = eventItem.Status
                });
            }

            return result;
        }

        public async Task<bool> UpdateCalendarEventAsync(Guid userId, string eventId, CalendarEventDto eventDto)
        {
            var calendarService = await GetCalendarServiceAsync(userId);

            var existingEvent = await calendarService.Events.Get("primary", eventId).ExecuteAsync();
            
            existingEvent.Summary = eventDto.Summary;
            existingEvent.Description = eventDto.Description;
            existingEvent.Start = new EventDateTime { DateTime = eventDto.Start, TimeZone = "UTC" };
            existingEvent.End = new EventDateTime { DateTime = eventDto.End, TimeZone = "UTC" };

            await calendarService.Events.Update(existingEvent, "primary", eventId).ExecuteAsync();
            return true;
        }

        public async Task<bool> DeleteCalendarEventAsync(Guid userId, string eventId)
        {
            var calendarService = await GetCalendarServiceAsync(userId);
            await calendarService.Events.Delete("primary", eventId).ExecuteAsync();
            return true;
        }
    }
}