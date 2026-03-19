using Application.DTOs;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MeetingScheduler.Infrastructure.Services
{
    public class AvailabilityService : IAvailabilityService
    {
        private readonly ApplicationDbContext _context;

        public AvailabilityService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AvailabilitySlotDto> CreateAvailabilitySlotAsync(Guid userId, CreateAvailabilitySlotDto dto)
        {
            var slot = new AvailabilitySlot
            {
                Id = Guid.NewGuid(),
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                IsRecurring = dto.IsRecurring,
                ValidFrom = dto.ValidFrom,
                ValidTo = dto.ValidTo,
                CreatedAt = DateTime.UtcNow
            };

            _context.AvailabilitySlots.Add(slot);
            await _context.SaveChangesAsync();

            return new AvailabilitySlotDto
            {
                Id = slot.Id,
                DayOfWeek = slot.DayOfWeek,
                StartTime = slot.StartTime,
                EndTime = slot.EndTime,
                IsRecurring = slot.IsRecurring,
                ValidFrom = slot.ValidFrom,
                ValidTo = slot.ValidTo
            };
        }

        public async Task<AvailabilitySlotDto> UpdateAvailabilitySlotAsync(Guid slotId, UpdateAvailabilitySlotDto dto)
        {
            var slot = await _context.AvailabilitySlots.FindAsync(slotId);
            if (slot == null)
                return null;

            if (dto.DayOfWeek.HasValue)
                slot.DayOfWeek = dto.DayOfWeek.Value;

            if (dto.StartTime.HasValue)
                slot.StartTime = dto.StartTime.Value;

            if (dto.EndTime.HasValue)
                slot.EndTime = dto.EndTime.Value;

            if (dto.IsRecurring.HasValue)
                slot.IsRecurring = dto.IsRecurring.Value;

            if (dto.ValidFrom.HasValue)
                slot.ValidFrom = dto.ValidFrom.Value;

            if (dto.ValidTo.HasValue)
                slot.ValidTo = dto.ValidTo.Value;

            _context.AvailabilitySlots.Update(slot);
            await _context.SaveChangesAsync();

            return new AvailabilitySlotDto
            {
                Id = slot.Id,
                DayOfWeek = slot.DayOfWeek,
                StartTime = slot.StartTime,
                EndTime = slot.EndTime,
                IsRecurring = slot.IsRecurring,
                ValidFrom = slot.ValidFrom,
                ValidTo = slot.ValidTo
            };
        }

        public async Task<bool> DeleteAvailabilitySlotAsync(Guid slotId)
        {
            var slot = await _context.AvailabilitySlots.FindAsync(slotId);
            if (slot == null)
                return false;

            _context.AvailabilitySlots.Remove(slot);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<AvailabilitySlotDto>> GetUserAvailabilitySlotsAsync(Guid userId)
        {
            var slots = await _context.AvailabilitySlots
                .ToListAsync();

            return slots.Select(s => new AvailabilitySlotDto
            {
                Id = s.Id,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                IsRecurring = s.IsRecurring,
                ValidFrom = s.ValidFrom,
                ValidTo = s.ValidTo
            }).ToList();
        }

        public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(Guid userId, DateTime date)
        {
            var slots = new List<AvailableSlotDto>();
            var dayOfWeek = date.DayOfWeek;
            var now = DateTime.UtcNow;

            // Get all availability slots using raw SQL
            var availabilitySlots = await _context.AvailabilitySlots
              .FromSqlRaw(@"
                SELECT Id,
                UserId,
                DayOfWeek,
                StartTime,
                EndTime,
                IsRecurring,
                ValidFrom,
                ValidTo,
                CreatedAt FROM AvailabilitySlots ORDER BY DayOfWeek,
                StartTime")
                .ToListAsync();

            foreach (var availabilitySlot in availabilitySlots)
            {
                var currentSlot = date.Date.Add(availabilitySlot.StartTime);
                var slotEnd = date.Date.Add(availabilitySlot.EndTime);

                var slotStart = currentSlot;
                var slotEndTime = slotEnd;

                slots.Add(new AvailableSlotDto
                {
                    StartTime = slotStart,
                    AvailabilitySlotId = availabilitySlot.Id
                });
            }

            return slots.OrderBy(s => s.StartTime).ToList();
        }
    }
}