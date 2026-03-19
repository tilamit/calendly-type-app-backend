using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs
{
    public class AvailableSlotDto
    {
        public DateTime StartTime { get; set; }
        public Guid AvailabilitySlotId { get; set; }
    }
}
