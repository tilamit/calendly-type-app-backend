using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace MeetingScheduler.Domain.Entities
{
    [Table("Bookings", Schema = "dbo")]  // Table in dbo schema
    public class Booking
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid AvailabilitySlotId { get; set; }
        public string MeetingTitle { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string GuestEmail { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Status { get; set; } = "Confirmed";
        public string MeetingDescription { get; set; } = string.Empty;
        public string GoogleCalendarEventId { get; set; } = string.Empty;
        public string BookingLink { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        
        // Navigation properties
        public virtual User User { get; set; }
        public virtual AvailabilitySlot AvailabilitySlot { get; set; }
    }
}