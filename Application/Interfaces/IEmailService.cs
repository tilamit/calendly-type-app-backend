using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Interfaces
{
    public interface IEmailService
    {
        Task SendBookingConfirmationAsync(Booking booking);
    }
}
