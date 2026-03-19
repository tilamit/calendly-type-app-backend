using Application.DTOs;
using MeetingScheduler.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeetingScheduler.Application.Interfaces
{
    public interface IAvailabilityService
    {
        Task<AvailabilitySlotDto> CreateAvailabilitySlotAsync(Guid userId, CreateAvailabilitySlotDto dto);
        Task<AvailabilitySlotDto> UpdateAvailabilitySlotAsync(Guid slotId, UpdateAvailabilitySlotDto dto);
        Task<bool> DeleteAvailabilitySlotAsync(Guid slotId);
        Task<List<AvailabilitySlotDto>> GetUserAvailabilitySlotsAsync(Guid userId);
        Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(Guid userId, DateTime date);
    }
}