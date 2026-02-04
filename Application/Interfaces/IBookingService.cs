using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;

namespace MeetingScheduler.Application.Interfaces
{
    public interface IBookingService
    {
        Task<BookingResponseDto> CreateBookingAsync(CreateBookingDto dto);
        Task<BookingResponseDto> GetBookingAsync(Guid bookingId);
        Task<BookingResponseDto> UpdateBookingAsync(Guid bookingId, UpdateBookingDto dto);
        Task<bool> DeleteBookingAsync(Guid bookingId);
        Task<List<BookingDto>> GetUserBookingsAsync(Guid userId);
        Task<BookingDto> GetBookingByLinkAsync(string bookingLink);
        Task<List<BookingDto>> GetUserBookingsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate);
    }
}