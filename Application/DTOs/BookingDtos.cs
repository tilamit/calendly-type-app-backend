using System;

namespace MeetingScheduler.Application.DTOs
{
    public class CreateBookingDto
    {
        public Guid UserId { get; set; }
        public Guid AvailabilitySlotId { get; set; } 
        public string GuestName { get; set; } = string.Empty;
        public string GuestEmail { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string MeetingTitle { get; set; } = string.Empty;
        public string MeetingDescription { get; set; } = string.Empty;
    }

    public class UpdateBookingDto
    {
        public Guid AvailabilitySlotId { get; set; }
        public string MeetingTitle { get; set; } = string.Empty;
        public string MeetingDescription { get; set; } = string.Empty;
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class BookingDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string GuestEmail { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string MeetingTitle { get; set; } = string.Empty;
        public string MeetingDescription { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string BookingLink { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public Guid AvailabilitySlotId { get; set; }
    }

    public class BookingResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public BookingDto Booking { get; set; }
    }
}