using Application.Interfaces;
using Domain.Common;
using MeetingScheduler.Application.DTOs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MailKit.Net.Smtp;
using MimeKit;
using MeetingScheduler.Domain.Entities;

namespace Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> emailSettings, ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        public async Task SendBookingConfirmationAsync(Booking booking)
        {
            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("Meeting Scheduler", _emailSettings.SmtpUsername));
            email.To.Add(new MailboxAddress(booking.GuestName, booking.GuestEmail));
            email.Subject = $"Booking Confirmation: {booking.MeetingTitle}";

            var builder = new BodyBuilder();
            builder.HtmlBody = GenerateBookingConfirmationHtml(booking, booking.GuestEmail);
            builder.TextBody = GenerateBookingConfirmationText(booking, booking.GuestEmail);

            email.Body = builder.ToMessageBody();

            try
            {
                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.SmtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_emailSettings.SmtpUsername, _emailSettings.SmtpPassword);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                _logger.LogInformation("Booking confirmation email sent to {GuestEmail}", booking.GuestEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send booking confirmation email to {GuestEmail}", booking.GuestEmail);
                throw;
            }
        }

        private string GenerateBookingConfirmationHtml(Booking booking, string hostEmail)
        {
            return $@"
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset='utf-8'>
            <meta name='viewport' content='width=device-width, initial-scale=1.0'>
            <title>Booking Confirmation</title>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background: #4285F4; color: white; padding: 20px; text-align: center; border-radius: 8px 8px 0 0; }}
                .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 8px 8px; }}
                .details {{ background: white; padding: 20px; border-radius: 4px; margin: 20px 0; }}
                .button {{ display: inline-block; background: #4285F4; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; margin-top: 20px; }}
                .footer {{ margin-top: 30px; padding-top: 20px; border-top: 1px solid #eee; font-size: 12px; color: #666; }}
            </style>
        </head>
        <body>
            <div class='header'>
                <h1>Booking Confirmed! ✅</h1>
            </div>
            
            <div class='content'>
                <p>Hello {booking.GuestName},</p>
                <p>Your meeting has been successfully scheduled. Here are the details:</p>
                
                <div class='details'>
                    <h2>{booking.MeetingTitle}</h2>
                    <p><strong>Host:</strong> {booking.GuestName} ({hostEmail})</p>
                    <p><strong>Date & Time:</strong> {booking.StartTime:dddd, MMMM d, yyyy} at {booking.StartTime:hh:mm tt} - {booking.EndTime:hh:mm tt}</p>
                    <p><strong>Duration:</strong> {(booking.EndTime - booking.StartTime).TotalMinutes} minutes</p>
                    <p><strong>Description:</strong> {booking.MeetingDescription}</p>
                </div>
                
                <div class='details'>
                    <h3>Shareable Link</h3>
                    <p>Share this link with others to view booking details:</p>
                    <p><a href='http://localhost:4200/booking/details/{booking.BookingLink}'>{booking.BookingLink}</a></p>
                    <a href='http://localhost:4200/booking/details/{booking.BookingLink}' class='button'>View Booking Details</a>
                </div>
                
                <p>This meeting will be added to your Google Calendar automatically.</p>
                
                <div class='footer'>
                    <p>Need to make changes? Contact {booking.GuestName} at {hostEmail}</p>
                    <p>© {DateTime.Now.Year} Meeting Scheduler. All rights reserved.</p>
                </div>
            </div>
        </body>
        </html>";
        }

        private string GenerateBookingConfirmationText(Booking booking, string hostEmail)
        {
            return $@"
        BOOKING CONFIRMATION
        ====================
        
        Hello {booking.GuestName},
        
        Your meeting has been successfully scheduled.
        
        Meeting Details:
        ----------------
        Title: {booking.MeetingTitle}
        Host: {"Jack Anderson"} ({"jack@abc.com"})
        Date: {booking.StartTime:dddd, MMMM d, yyyy}
        Time: {booking.StartTime:hh:mm tt} - {booking.EndTime:hh:mm tt}
        Duration: {(booking.EndTime - booking.StartTime).TotalMinutes} minutes
        Description: {booking.MeetingDescription}
        
        Shareable Link:
        --------------
        {booking.BookingLink}
        
        This meeting will be added to your Google Calendar automatically.
        
        Need to make changes? Contact {booking.GuestName} at {"jack @abc.com"}
        
        © { DateTime.Now.Year} Meeting Scheduler";
        }
    }
}
