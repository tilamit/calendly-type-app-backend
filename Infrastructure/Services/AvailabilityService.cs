using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Domain.Entities;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;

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
                UserId = userId,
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
                UserId = slot.UserId,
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
                UserId = slot.UserId,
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
                .Where(s => s.UserId == userId)
                .ToListAsync();

            return slots.Select(s => new AvailabilitySlotDto
            {
                Id = s.Id,
                UserId = s.UserId,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                IsRecurring = s.IsRecurring,
                ValidFrom = s.ValidFrom,
                ValidTo = s.ValidTo
            }).ToList();
        }

        public async Task<List<DateTime>> GetAvailableSlotsAsync(Guid userId, DateTime date)
        {
            var slots = new List<DateTime>();
            var dayOfWeek = date.DayOfWeek;
            var now = DateTime.UtcNow;

            //Get availability slots for this day
            var availabilitySlots = await _context.AvailabilitySlots
                .Where(s => s.UserId == userId && 
                           s.DayOfWeek == dayOfWeek &&
                           (!s.ValidFrom.HasValue || s.ValidFrom <= date) &&
                           (!s.ValidTo.HasValue || s.ValidTo >= date))
                .ToListAsync();

            //Get existing bookings for this date
            var bookings = await _context.Bookings
                .Where(b => b.UserId == userId && 
                           b.StartTime.Date == date.Date &&
                           b.Status != "Cancelled")
                .ToListAsync();

            foreach (var availabilitySlot in availabilitySlots)
            {
                var currentSlot = date.Date.Add(availabilitySlot.StartTime);
                var slotEnd = date.Date.Add(availabilitySlot.EndTime);

                //Generate 30-minute slots within the availability window
                while (currentSlot.AddMinutes(30) <= slotEnd)
                {
                    var slotStart = currentSlot;
                    var slotEndTime = currentSlot.AddMinutes(30);

                    //Check if slot is in the future
                    if (slotStart > now)
                    {
                        //Check if slot is not booked
                        var isBooked = bookings.Any(b => 
                            (slotStart >= b.StartTime && slotStart < b.EndTime) ||
                            (slotEndTime > b.StartTime && slotEndTime <= b.EndTime) ||
                            (slotStart <= b.StartTime && slotEndTime >= b.EndTime));

                        if (!isBooked)
                        {
                            slots.Add(slotStart);
                        }
                    }

                    currentSlot = currentSlot.AddMinutes(30);
                }
            }

            return slots.OrderBy(s => s).ToList();
        }
    }
}