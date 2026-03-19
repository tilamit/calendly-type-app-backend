using System;
using System.Collections.Generic;
using System.Text;

namespace MeetingScheduler.Application.DTOs
{
    public class RefreshTokenRequest
    {
        public required string UserId { get; set; }
        // No RefreshToken property, it's stored server-side only
    }
}
