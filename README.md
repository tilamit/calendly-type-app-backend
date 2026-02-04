# Meeting Scheduler

Lightweight meeting scheduling solution built with ASP.NET Core (.NET 10). The repository includes the API, application, infrastructure, persistence and domain layers plus unit tests.

## Features
- Create / read / update / delete availability slots
- Create / read / update / delete bookings
- Prevent overlapping bookings
- Google Calendar synchronization for bookings
- Email notifications for booking confirmations
- Authentication support (Google OAuth / JWT)
- EF Core persistence (SQL Server for production, InMemory for tests)

## Solution layout
- `API/` — ASP.NET Core Web API (Entrypoint)
- `Application/` — DTOs, interfaces, validators
- `Infrastructure/` — Services and external integrations (Calendar, email, booking, availability)
- `Persistence/` — EF Core `ApplicationDbContext`
- `Domain/` — Entities and common types
- `Tests/` — Unit tests (xUnit, Moq, EF Core InMemory)

## Prerequisites
- .NET 10 SDK
- SQL Server (Optional; In-memory provider available for tests)
- Visual Studio 2026 (Recommended) or VS Code / Rider
- Optional credentials for integrations:
  - Google API credentials (Calendar + OAuth)
  - SMTP credentials for email delivery

## Configuration
Settings live in `API/appsettings.json`. For development copy to `API/appsettings.Development.json` and override values or set environment variables.

Important environment variables / keys:
- `ConnectionStrings__DefaultConnection` — SQL Server connection string
- `Google__ClientId`, `Google__ClientSecret` — Google OAuth credentials
- `Email__SmtpHost`, `Email__SmtpPort`, `Email__Username`, `Email__Password` — SMTP settings

Tip: Prefer environment variables for secrets when running locally or in CI.

## Run locally (CLI)
From solution root.

## Future Improvements

- Include transactions for booking creation to ensure data consistency
- Implement user roles and permissions
- Add support for recurring availability slots and bookings
- Implement cancellation and rescheduling of bookings
- Implement rate limiting