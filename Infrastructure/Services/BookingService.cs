using Application.Interfaces;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MeetingScheduler.Infrastructure.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICalendarService _calendarService;
        private readonly IEmailService _emailService;

        public BookingService(ApplicationDbContext context, ICalendarService calendarService, IEmailService emailService)
        {
            _context = context;
            _calendarService = calendarService;
            _emailService = emailService;
        }

        public BookingService(ApplicationDbContext context, ICalendarService calendarService)
        {
            _context = context;
            _calendarService = calendarService;
        }

        public async Task<BookingResponseDto> CreateBookingAsync(CreateBookingDto dto)
        {
            // Check if user exists
            var user = await _context.Users.FindAsync(dto.UserId);
            if (user == null)
                return new BookingResponseDto { Success = false, Message = "User not found" };

            // When trying to book a new slot (Includes date and time)
            var newStartTime = dto.StartTime; // e.g., 2026-03-15 13:30:00
            var newEndTime = dto.EndTime;     // e.g., 2026-03-15 14:00:00

            var overlappingBooking = await _context.Bookings
                .Where(b => b.UserId == dto.UserId &&
                            // Check if dates overlap first (Same date or spanning multiple days)
                            b.StartTime.Date == newStartTime.Date && // Same date
                            b.StartTime < newEndTime &&
                            b.EndTime > newStartTime)
                .FirstOrDefaultAsync();

            if (overlappingBooking != null)
                return new BookingResponseDto { Success = false, Message = "Time slot already booked" };

            // Create booking
            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                UserId = dto.UserId,
                AvailabilitySlotId = dto.AvailabilitySlotId,
                GuestName = dto.GuestName,
                GuestEmail = dto.GuestEmail,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                MeetingTitle = dto.MeetingTitle,
                MeetingDescription = dto.MeetingDescription,
                BookingLink = GenerateBookingLink(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
                
            // Sync to Google Calendar
            if (_calendarService != null)
            {
                await _calendarService.SyncBookingToCalendarAsync(dto.UserId, booking.Id);
            }

            // Send confirmation email
            if (_emailService != null)
            {
                await _emailService.SendBookingConfirmationAsync(booking);
            }

            var bookingDto = new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                UserName = user.Name,
                GuestName = booking.GuestName,
                GuestEmail = booking.GuestEmail,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                MeetingTitle = booking.MeetingTitle,
                MeetingDescription = booking.MeetingDescription,
                Status = booking.Status,
                BookingLink = booking.BookingLink,
                CreatedAt = booking.CreatedAt
            };

            return new BookingResponseDto
            {
                Success = true,
                Message = "Booking created successfully",
                Booking = bookingDto
            };
        }

        public async Task<BookingResponseDto> GetBookingAsync(Guid bookingId)
        {
            var booking = await _context.Bookings
                .Where(b => b.Id == bookingId)
                .Select(b => new BookingDto {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User != null ? b.User.Name : string.Empty,
                    GuestName = b.GuestName ?? string.Empty,
                    GuestEmail = b.GuestEmail ?? string.Empty,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    MeetingTitle = b.MeetingTitle ?? string.Empty,
                    MeetingDescription = b.MeetingDescription ?? string.Empty,
                    Status = b.Status ?? string.Empty,
                    BookingLink = b.BookingLink ?? string.Empty,
                    CreatedAt = b.CreatedAt, 
                    AvailabilitySlotId = b.AvailabilitySlotId
                }).FirstOrDefaultAsync();

            if (booking == null)
                return new BookingResponseDto { Success = false, Message = "Booking not found" };


            return new BookingResponseDto
            {
                Success = true,
                Message = "Booking found",
                Booking = booking
            };
        }

        public async Task<BookingResponseDto> UpdateBookingAsync(Guid bookingId, UpdateBookingDto dto)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return new BookingResponseDto { Success = false, Message = "Booking not found" };

            if (!string.IsNullOrEmpty(dto.MeetingTitle))
                booking.MeetingTitle = dto.MeetingTitle;

            if (!string.IsNullOrEmpty(dto.MeetingDescription))
                booking.MeetingDescription = dto.MeetingDescription;

            if (dto.StartTime.HasValue)
                booking.StartTime = dto.StartTime.Value;

            if (dto.EndTime.HasValue)
                booking.EndTime = dto.EndTime.Value;

            if (!string.IsNullOrEmpty(dto.Status))
                booking.Status = dto.Status;

            // Load the existing AvailabilitySlot
            var availabilitySlot = await _context.AvailabilitySlots
                .FindAsync(dto.AvailabilitySlotId);

            if (availabilitySlot == null)
            {
                return new BookingResponseDto { Success = false, Message = "Availability slot not found" };
            }

            booking.AvailabilitySlot = availabilitySlot; // This is a tracked entity

            booking.UpdatedAt = DateTime.UtcNow;

            _context.Bookings.Update(booking);
            await _context.SaveChangesAsync();

            // Update Google Calendar event if calendar service is available
            if (_calendarService != null && !string.IsNullOrEmpty(booking.GoogleCalendarEventId))
            {
                var eventDto = new CalendarEventDto
                {
                    Id = booking.GoogleCalendarEventId,
                    Summary = booking.MeetingTitle,
                    Description = booking.MeetingDescription,
                    Start = booking.StartTime,
                    End = booking.EndTime
                };
                await _calendarService.UpdateCalendarEventAsync(booking.UserId, booking.GoogleCalendarEventId, eventDto);
            }

            var bookingDto = new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                UserName = booking.User.Name,
                GuestName = booking.GuestName,
                GuestEmail = booking.GuestEmail,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                MeetingTitle = booking.MeetingTitle,
                MeetingDescription = booking.MeetingDescription,
                Status = booking.Status,
                BookingLink = booking.BookingLink,
                CreatedAt = booking.CreatedAt,
                AvailabilitySlotId = booking.AvailabilitySlotId,
            };

            return new BookingResponseDto
            {
                Success = true,
                Message = "Booking updated successfully",
                Booking = bookingDto
            };
        }

        public async Task<bool> DeleteBookingAsync(Guid bookingId)
        {
            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null)
                return false;

            // Delete from Google Calendar if available
            if (_calendarService != null && !string.IsNullOrEmpty(booking.GoogleCalendarEventId))
            {
                await _calendarService.DeleteCalendarEventAsync(booking.UserId, booking.GoogleCalendarEventId);
            }

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<BookingDto>> GetUserBookingsAsync(Guid userId)
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return bookings.Select(b => new BookingDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User.Name,
                GuestName = b.GuestName,
                GuestEmail = b.GuestEmail,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                MeetingTitle = b.MeetingTitle,
                MeetingDescription = b.MeetingDescription,
                Status = b.Status,
                BookingLink = b.BookingLink,
                CreatedAt = b.CreatedAt
            }).ToList();
        }

        public async Task<BookingDto> GetBookingByLinkAsync(string bookingLink)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingLink == bookingLink);

            if (booking == null)
                return null;

            return new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                UserName = booking.User.Name,
                GuestName = booking.GuestName,
                GuestEmail = booking.GuestEmail,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                MeetingTitle = booking.MeetingTitle,
                MeetingDescription = booking.MeetingDescription,
                Status = booking.Status,
                BookingLink = booking.BookingLink,
                CreatedAt = booking.CreatedAt
            };
        }

        private string GenerateBookingLink()
        {
            return Guid.NewGuid().ToString().Replace("-", "").Substring(0, 12);
        }

        public async Task<List<BookingDto>> GetUserBookingsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.UserId == userId &&
                           b.StartTime >= startDate &&
                           b.EndTime <= endDate)
                .OrderBy(b => b.StartTime)
                .ToListAsync();

            return bookings.Select(b => new BookingDto
            {
                Id = b.Id,
                UserId = b.UserId,
                UserName = b.User.Name,
                GuestName = b.GuestName,
                GuestEmail = b.GuestEmail,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                MeetingTitle = b.MeetingTitle,
                MeetingDescription = b.MeetingDescription,
                Status = b.Status,
                BookingLink = b.BookingLink,
                CreatedAt = b.CreatedAt
            }).ToList();
        }
    }
}