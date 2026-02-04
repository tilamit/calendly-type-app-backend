using System;

namespace MeetingScheduler.Domain.Entities
{
    public class CalendarSync
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string GoogleAccessToken { get; set; } = string.Empty;
        public string GoogleRefreshToken { get; set; } = string.Empty;
        public DateTime TokenExpiry { get; set; }
        public string GoogleCalendarId { get; set; } = "primary";
        public bool IsSyncing { get; set; }
        public DateTime LastSyncedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        
        // Navigation property
        public virtual User User { get; set; }
    }
}