using System;
using System.Collections.Generic;

namespace MeetingScheduler.Application.DTOs
{
    public class CalendarEventDto
    {
        public string Id { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class SyncResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string EventId { get; set; } = string.Empty;
    }
}