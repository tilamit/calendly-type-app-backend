using System;
using System.Threading.Tasks;
using Moq;
using Xunit;
using MeetingScheduler.Application.DTOs;
using MeetingScheduler.Application.Interfaces;
using MeetingScheduler.Infrastructure.Services;
using MeetingScheduler.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace MeetingScheduler.Tests.UnitTests
{
    public class BookingServiceTests
    {
        private readonly Mock<ICalendarService> _mockCalendarService;
        private readonly DbContextOptions<ApplicationDbContext> _options;
        private readonly ILogger<BookingService> _logger;

        public BookingServiceTests()
        {
            _mockCalendarService = new Mock<ICalendarService>();
            
            // InMemory database for testing
            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
                .Options;
            
            _logger = new Mock<ILogger<BookingService>>().Object;
        }

        [Fact]
        public async Task CreateBookingAsync_ValidData_ReturnsSuccess()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);
            var service = new BookingService(context, _mockCalendarService.Object);
            
            var userId = Guid.NewGuid();
            var user = new Domain.Entities.User
            {
                Id = userId,
                Email = "test@example.com",
                Name = "Test User"
            };
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var dto = new CreateBookingDto
            {
                UserId = userId,
                GuestName = "Guest User",
                GuestEmail = "guest@example.com",
                MeetingTitle = "Test Meeting",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2)
            };

            // Act
            var result = await service.CreateBookingAsync(dto);

            // Assert
            Assert.True(result.Success);
            Assert.Equal("Booking created successfully", result.Message);
            Assert.NotNull(result.Booking);
            Assert.Equal(dto.GuestName, result.Booking.GuestName);
        }

        [Fact]
        public async Task CreateBookingAsync_OverlappingTime_ReturnsFailure()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);
            var service = new BookingService(context, _mockCalendarService.Object);
            
            var userId = Guid.NewGuid();
            var user = new Domain.Entities.User
            {
                Id = userId,
                Email = "test@example.com",
                Name = "Test User"
            };
            context.Users.Add(user);
            
            // Add existing booking
            var existingBooking = new Domain.Entities.Booking
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                GuestName = "Existing Guest",
                GuestEmail = "existing@example.com",
                MeetingTitle = "Existing Meeting",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2),
                CreatedAt = DateTime.UtcNow
            };
            context.Bookings.Add(existingBooking);
            await context.SaveChangesAsync();

            var dto = new CreateBookingDto
            {
                UserId = userId,
                GuestName = "New Guest",
                GuestEmail = "new@example.com",
                MeetingTitle = "New Meeting",
                StartTime = DateTime.UtcNow.AddHours(1).AddMinutes(30), // Overlaps
                EndTime = DateTime.UtcNow.AddHours(2).AddMinutes(30)
            };

            // Act
            var result = await service.CreateBookingAsync(dto);

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Time slot already booked", result.Message);
        }

        [Fact]
        public async Task GetBookingAsync_ExistingBooking_ReturnsBooking()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);
            var service = new BookingService(context, _mockCalendarService.Object);
            
            var bookingId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            
            var user = new Domain.Entities.User
            {
                Id = userId,
                Email = "test@example.com",
                Name = "Test User"
            };
            context.Users.Add(user);
            
            var booking = new Domain.Entities.Booking
            {
                Id = bookingId,
                UserId = userId,
                GuestName = "Test Guest",
                GuestEmail = "guest@example.com",
                MeetingTitle = "Test Meeting",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2),
                CreatedAt = DateTime.UtcNow
            };
            context.Bookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.GetBookingAsync(bookingId);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.Booking);
            Assert.Equal(bookingId, result.Booking.Id);
        }

        [Fact]
        public async Task DeleteBookingAsync_ExistingBooking_ReturnsTrue()
        {
            // Arrange
            using var context = new ApplicationDbContext(_options);
            var service = new BookingService(context, _mockCalendarService.Object);
            
            var bookingId = Guid.NewGuid();
            var booking = new Domain.Entities.Booking
            {
                Id = bookingId,
                UserId = Guid.NewGuid(),
                GuestName = "Test Guest",
                GuestEmail = "guest@example.com",
                MeetingTitle = "Test Meeting",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2),
                CreatedAt = DateTime.UtcNow
            };
            context.Bookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.DeleteBookingAsync(bookingId);

            // Assert
            Assert.True(result);
            Assert.False(context.Bookings.Any(b => b.Id == bookingId));
        }
    }
}