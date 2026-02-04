using FluentValidation;
using MeetingScheduler.Application.DTOs;
using System;

namespace MeetingScheduler.Application.Validators
{
    public class CreateBookingDtoValidator : AbstractValidator<CreateBookingDto>
    {
        public CreateBookingDtoValidator()
        {
            RuleFor(x => x.GuestName)
                .NotEmpty().WithMessage("Guest name is required")
                .MaximumLength(100).WithMessage("Guest name must not exceed 100 characters");

            RuleFor(x => x.GuestEmail)
                .NotEmpty().WithMessage("Guest email is required")
                .EmailAddress().WithMessage("Invalid email address")
                .MaximumLength(100).WithMessage("Guest email must not exceed 100 characters");

            RuleFor(x => x.MeetingTitle)
                .NotEmpty().WithMessage("Meeting title is required")
                .MaximumLength(200).WithMessage("Meeting title must not exceed 200 characters");

            RuleFor(x => x.StartTime)
                .NotEmpty().WithMessage("Start time is required")
                .GreaterThan(DateTime.UtcNow).WithMessage("Start time must be in the future");

            RuleFor(x => x.EndTime)
                .NotEmpty().WithMessage("End time is required")
                .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time");
        }
    }
}