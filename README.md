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

## Database Setup

To set up the database, run the following SQL script in SQL Server Management Studio (SSMS) or any SQL Server client. This script creates all necessary tables, views, indexes, constraints and sample data for the Meeting Scheduler application.

```sql
USE [MeetingSchedulerDb2]
GO
/****** Object:  Table [dbo].[Users]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Users](
	[Id] [uniqueidentifier] NOT NULL,
	[Email] [nvarchar](100) NOT NULL,
	[Name] [nvarchar](100) NOT NULL,
	[GoogleId] [nvarchar](100) NOT NULL,
	[ProfilePicture] [nvarchar](500) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  Table [dbo].[Bookings]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Bookings](
	[Id] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[AvailabilitySlotId] [uniqueidentifier] NULL,
	[MeetingTitle] [nvarchar](200) NOT NULL,
	[GuestName] [nvarchar](100) NOT NULL,
	[GuestEmail] [nvarchar](100) NOT NULL,
	[StartTime] [datetime2](7) NOT NULL,
	[EndTime] [datetime2](7) NOT NULL,
	[Status] [nvarchar](50) NOT NULL,
	[MeetingDescription] [nvarchar](max) NULL,
	[GoogleCalendarEventId] [nvarchar](200) NULL,
	[BookingLink] [nvarchar](50) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
/****** Object:  View [dbo].[vw_UpcomingBookings]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- View: Upcoming bookings for each user
CREATE VIEW [dbo].[vw_UpcomingBookings] AS
SELECT 
    b.Id AS BookingId,
    b.MeetingTitle,
    b.GuestName,
    b.GuestEmail,
    b.StartTime,
    b.EndTime,
    b.Status,
    b.BookingLink,
    u.Id AS UserId,
    u.Name AS HostName,
    u.Email AS HostEmail,
    DATEDIFF(MINUTE, GETDATE(), b.StartTime) AS MinutesUntilMeeting,
    CASE 
        WHEN b.StartTime < GETDATE() THEN 'Past'
        WHEN DATEDIFF(HOUR, GETDATE(), b.StartTime) <= 24 THEN 'Today/Tomorrow'
        ELSE 'Future'
    END AS TimeCategory
FROM Bookings b
INNER JOIN Users u ON b.UserId = u.Id
WHERE b.StartTime > GETDATE()
    AND b.Status IN ('Confirmed', 'Pending');
GO
/****** Object:  Table [dbo].[AvailabilitySlots]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[AvailabilitySlots](
	[Id] [uniqueidentifier] NOT NULL,
	[DayOfWeek] [int] NOT NULL,
	[StartTime] [time](7) NOT NULL,
	[EndTime] [time](7) NOT NULL,
	[IsRecurring] [bit] NOT NULL,
	[ValidFrom] [datetime2](7) NULL,
	[ValidTo] [datetime2](7) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UserId] [uniqueidentifier] NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO
/****** Object:  View [dbo].[vw_UserAvailability]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- View: User availability summary
CREATE VIEW [dbo].[vw_UserAvailability] AS
SELECT 
    u.Id AS UserId,
    u.Name AS UserName,
    u.Email,
    COUNT(DISTINCT a.DayOfWeek) AS AvailableDaysPerWeek,
    MIN(a.StartTime) AS EarliestStartTime,
    MAX(a.EndTime) AS LatestEndTime,
    STRING_AGG(CASE a.DayOfWeek 
        WHEN 0 THEN 'Sun' WHEN 1 THEN 'Mon' WHEN 2 THEN 'Tue' WHEN 3 THEN 'Wed'
        WHEN 4 THEN 'Thu' WHEN 5 THEN 'Fri' WHEN 6 THEN 'Sat' END, ', ') 
        WITHIN GROUP (ORDER BY a.DayOfWeek) AS AvailableDays,
    SUM(DATEDIFF(MINUTE, a.StartTime, a.EndTime)) AS TotalAvailableMinutesPerWeek
FROM Users u
LEFT JOIN AvailabilitySlots a ON u.Id = a.UserId
    AND a.IsRecurring = 1
    AND (a.ValidFrom IS NULL OR a.ValidFrom <= GETDATE())
    AND (a.ValidTo IS NULL OR a.ValidTo >= GETDATE())
GROUP BY u.Id, u.Name, u.Email;
GO
/****** Object:  Table [dbo].[CalendarSyncs]    Script Date: 20/03/2026 15:43:02 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[CalendarSyncs](
	[Id] [uniqueidentifier] NOT NULL,
	[UserId] [uniqueidentifier] NOT NULL,
	[GoogleAccessToken] [nvarchar](max) NOT NULL,
	[GoogleRefreshToken] [nvarchar](max) NOT NULL,
	[TokenExpiry] [datetime2](7) NOT NULL,
	[GoogleCalendarId] [nvarchar](100) NOT NULL,
	[IsSyncing] [bit] NOT NULL,
	[LastSyncedAt] [datetime2](7) NOT NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'6711f78b-3fae-4439-b2c3-07ecd39c5071', 0, CAST(N'13:00:00' AS Time), CAST(N'13:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-26T11:50:12.4281529' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'8a7ef608-a293-42ce-905b-5355723b4874', 0, CAST(N'14:00:00' AS Time), CAST(N'14:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-26T11:45:53.5754322' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'e2ec30e7-73ae-4a56-a390-76878ed3585e', 0, CAST(N'15:00:00' AS Time), CAST(N'15:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-05T19:38:47.0333333' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'2e092350-d4f7-45cf-9191-8b43d5d2177f', 0, CAST(N'16:00:00' AS Time), CAST(N'16:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-26T10:00:54.8836276' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'09b6b31e-06de-48d7-a3ff-b7e2302901fc', 0, CAST(N'17:00:00' AS Time), CAST(N'17:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-05T19:38:47.0333333' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'b6d85541-e25b-4c83-8cac-be9de4f12352', 0, CAST(N'18:00:00' AS Time), CAST(N'18:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-05T19:38:47.0333333' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'f27d8958-8431-48f4-a8e6-c1157e189f99', 0, CAST(N'19:00:00' AS Time), CAST(N'19:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-05T19:38:47.0333333' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'f6fbbaa4-5a24-4ee2-9017-c45844a8886a', 0, CAST(N'20:00:00' AS Time), CAST(N'20:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-25T21:55:52.1241516' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'b8b4ee80-a6ae-42a4-acf3-c5fc1c57296a', 0, CAST(N'21:00:00' AS Time), CAST(N'21:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-25T21:54:45.9995319' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'0966af6a-a073-4c31-9cea-c99a463dadd9', 0, CAST(N'22:00:00' AS Time), CAST(N'22:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-25T21:23:40.5343447' AS DateTime2), NULL)
INSERT [dbo].[AvailabilitySlots] ([Id], [DayOfWeek], [StartTime], [EndTime], [IsRecurring], [ValidFrom], [ValidTo], [CreatedAt], [UserId]) VALUES (N'4c4c7f82-4da7-4b97-8e7a-caf1ec755997', 0, CAST(N'23:00:00' AS Time), CAST(N'23:30:00' AS Time), 1, CAST(N'2026-01-01T11:50:12.4281529' AS DateTime2), CAST(N'2026-12-31T11:50:12.4281529' AS DateTime2), CAST(N'2026-02-25T21:24:17.1010757' AS DateTime2), NULL)
GO
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'06b5ef73-d38f-44b2-a1c8-702e58914c32', N'22222222-2222-2222-2222-222222222222', N'6711f78b-3fae-4439-b2c3-07ecd39c5071', N'New Meeting - 28/02/2026', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-02-28T13:00:00.0000000' AS DateTime2), CAST(N'2026-02-28T13:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting - Another one.', N't2cdbubqco3uqr9j1m47fua4tk', N'b92e76cdb914', CAST(N'2026-02-28T10:57:55.6164645' AS DateTime2), NULL)
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'c6af18b0-49cf-4f41-a04c-8a4e993aa0ce', N'22222222-2222-2222-2222-222222222222', N'8a7ef608-a293-42ce-905b-5355723b4874', N'New Meeting 2 - 28/02/2026', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-02-28T14:00:00.0000000' AS DateTime2), CAST(N'2026-02-28T14:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting.', N'uqslpm6dtma178rj7nm4hm36f0', N'61930223bf87', CAST(N'2026-02-28T10:45:53.9777386' AS DateTime2), CAST(N'2026-02-28T10:58:25.9053140' AS DateTime2))
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'82e3091e-375a-400d-ab7b-a1354ad22299', N'22222222-2222-2222-2222-222222222222', N'b6d85541-e25b-4c83-8cac-be9de4f12352', N'New Meeting 2 - 26/02/2026', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-02-26T18:00:00.0000000' AS DateTime2), CAST(N'2026-02-26T18:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting - Another one.', N'5cbdm0tbe7d4uaesoot7q2hdss', N'0a28008fdbd9', CAST(N'2026-02-28T11:30:36.6366896' AS DateTime2), NULL)
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'b84d821c-eab4-4104-a58f-be7e680091aa', N'22222222-2222-2222-2222-222222222222', N'b6d85541-e25b-4c83-8cac-be9de4f12352', N'Dev Meeting', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-03-20T18:00:00.0000000' AS DateTime2), CAST(N'2026-03-20T18:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting.', N'4vlaovk6cqjjeqo5sin7h6j6uk', N'1fe1512384c8', CAST(N'2026-03-19T21:40:12.2492372' AS DateTime2), NULL)
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'5ef48675-f60a-4971-9129-dbd460e2c4b5', N'22222222-2222-2222-2222-222222222222', N'8a7ef608-a293-42ce-905b-5355723b4874', N'New Meeting 1 - 26/02/2026', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-02-26T14:00:00.0000000' AS DateTime2), CAST(N'2026-02-26T14:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting.', N'as1acfor42fedquth2imnv9mro', N'66b7f1653b28', CAST(N'2026-02-26T13:05:09.2236820' AS DateTime2), CAST(N'2026-02-28T11:04:29.3502060' AS DateTime2))
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'fd4b1366-1f9e-4dd2-ad99-f042412b32d5', N'22222222-2222-2222-2222-222222222222', N'e2ec30e7-73ae-4a56-a390-76878ed3585e', N'New Meeting 3 - 28/02/2026', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-02-28T15:00:00.0000000' AS DateTime2), CAST(N'2026-02-28T15:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting - Another one.', N'78r65gtaaka2bhras03k40p6vk', N'b59856b0e710', CAST(N'2026-02-28T11:31:52.3442545' AS DateTime2), NULL)
INSERT [dbo].[Bookings] ([Id], [UserId], [AvailabilitySlotId], [MeetingTitle], [GuestName], [GuestEmail], [StartTime], [EndTime], [Status], [MeetingDescription], [GoogleCalendarEventId], [BookingLink], [CreatedAt], [UpdatedAt]) VALUES (N'8ddf1483-3595-412a-98d4-feed091a227a', N'22222222-2222-2222-2222-222222222222', N'2e092350-d4f7-45cf-9191-8b43d5d2177f', N'Sprint Planning', N'Mr. John', N'amitbarua2000@yahoo.com', CAST(N'2026-03-01T16:00:00.0000000' AS DateTime2), CAST(N'2026-03-01T16:30:00.0000000' AS DateTime2), N'Confirmed', N'Test meeting.', N'f57agrkb68kf0otnm63og42rfo', N'16fb75c572c8', CAST(N'2026-02-28T19:00:39.8491331' AS DateTime2), NULL)
GO
INSERT [dbo].[CalendarSyncs] ([Id], [UserId], [GoogleAccessToken], [GoogleRefreshToken], [TokenExpiry], [GoogleCalendarId], [IsSyncing], [LastSyncedAt], [CreatedAt], [UpdatedAt]) VALUES (N'18ba5cbf-a84b-46ad-8e6a-4e7082313262', N'22222222-2222-2222-2222-222222222222', N'ya29.a0ATkoCc78eoUh95zpwQybO5TNjHDczhWrs1jN14lJugZXh_4grUn5UC52lDN-37uqrCapwDTAdUBSFfL8KsdL17NMVjFew1hnkpXZdL_ZFbzFx4L3pZYVgVaySqEn86XKdm-ecTEgSai8pshY8xAopgzcrR72wGfEacfDhNi_Mf6MFZarcwHNs0dbYM_mpBIDLBRdLlYaCgYKAW8SARESFQHGX2Mixt0NcjDBo2H1NIzpuf8SSA0206', N'1//0gOMAU8gm-AwNCgYIARAAGBASNwF-L9IrJR1FTUj7zsr6J6Rboy1AjszSDkHD7dFIlQOprpYoBGAOu69kOrS_m6Qt06OKg_yLGCI', CAST(N'2026-03-19T22:39:48.2389678' AS DateTime2), N'primary', 0, CAST(N'2026-03-19T21:39:49.2391068' AS DateTime2), CAST(N'2026-03-19T21:39:49.2391558' AS DateTime2), NULL)
GO
INSERT [dbo].[Users] ([Id], [Email], [Name], [GoogleId], [ProfilePicture], [CreatedAt], [UpdatedAt]) VALUES (N'22222222-2222-2222-2222-222222222222', N'amitkantibarua@gmail.com', N'Amit Kanti Barua', N'amitkantibarua@gmail.com', N'https://lh3.googleusercontent.com/a/ACg8ocKydmMPQgVQxEc_mS2RcZgSqYmKhJkNAcGx0lYba4pvZi26AVbTBg=s96-c', CAST(N'2026-02-02T14:34:23.6683031' AS DateTime2), CAST(N'2026-03-19T21:39:49.2326689' AS DateTime2))
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_Bookings_BookingLink]    Script Date: 20/03/2026 15:43:02 ******/
ALTER TABLE [dbo].[Bookings] ADD  CONSTRAINT [UQ_Bookings_BookingLink] UNIQUE NONCLUSTERED 
(
	[BookingLink] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Bookings_GoogleCalendarEventId]    Script Date: 20/03/2026 15:43:02 ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_GoogleCalendarEventId] ON [dbo].[Bookings]
(
	[GoogleCalendarEventId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Bookings_StartTime]    Script Date: 20/03/2026 15:43:02 ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_StartTime] ON [dbo].[Bookings]
(
	[StartTime] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Bookings_Status]    Script Date: 20/03/2026 15:43:02 ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_Status] ON [dbo].[Bookings]
(
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [IX_Bookings_UserId]    Script Date: 20/03/2026 15:43:02 ******/
CREATE NONCLUSTERED INDEX [IX_Bookings_UserId] ON [dbo].[Bookings]
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
/****** Object:  Index [UQ_CalendarSyncs_UserId]    Script Date: 20/03/2026 15:43:02 ******/
ALTER TABLE [dbo].[CalendarSyncs] ADD  CONSTRAINT [UQ_CalendarSyncs_UserId] UNIQUE NONCLUSTERED 
(
	[UserId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_Users_Email]    Script Date: 20/03/2026 15:43:02 ******/
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED 
(
	[Email] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UQ_Users_GoogleId]    Script Date: 20/03/2026 15:43:02 ******/
ALTER TABLE [dbo].[Users] ADD  CONSTRAINT [UQ_Users_GoogleId] UNIQUE NONCLUSTERED 
(
	[GoogleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO
ALTER TABLE [dbo].[Bookings] ADD  DEFAULT (newid()) FOR [Id]
GO
ALTER TABLE [dbo].[Bookings] ADD  DEFAULT ('Confirmed') FOR [Status]
GO
ALTER TABLE [dbo].[Bookings] ADD  DEFAULT (getdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[CalendarSyncs] ADD  DEFAULT (newid()) FOR [Id]
GO
ALTER TABLE [dbo].[CalendarSyncs] ADD  DEFAULT ('primary') FOR [GoogleCalendarId]
GO
ALTER TABLE [dbo].[CalendarSyncs] ADD  DEFAULT ((0)) FOR [IsSyncing]
GO
ALTER TABLE [dbo].[CalendarSyncs] ADD  DEFAULT (getdate()) FOR [LastSyncedAt]
GO
ALTER TABLE [dbo].[CalendarSyncs] ADD  DEFAULT (getdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Users] ADD  DEFAULT (newid()) FOR [Id]
GO
ALTER TABLE [dbo].[Users] ADD  DEFAULT (getdate()) FOR [CreatedAt]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [FK_Bookings_AvailabilitySlots] FOREIGN KEY([AvailabilitySlotId])
REFERENCES [dbo].[AvailabilitySlots] ([Id])
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [FK_Bookings_AvailabilitySlots]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [FK_Bookings_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [FK_Bookings_Users]
GO
ALTER TABLE [dbo].[CalendarSyncs]  WITH CHECK ADD  CONSTRAINT [FK_CalendarSyncs_Users] FOREIGN KEY([UserId])
REFERENCES [dbo].[Users] ([Id])
ON DELETE CASCADE
GO
ALTER TABLE [dbo].[CalendarSyncs] CHECK CONSTRAINT [FK_CalendarSyncs_Users]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [CK_Bookings_Status] CHECK  (([Status]='Rescheduled' OR [Status]='Completed' OR [Status]='Cancelled' OR [Status]='Confirmed' OR [Status]='Pending'))
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [CK_Bookings_Status]
GO
ALTER TABLE [dbo].[Bookings]  WITH CHECK ADD  CONSTRAINT [CK_Bookings_Time] CHECK  (([EndTime]>[StartTime]))
GO
ALTER TABLE [dbo].[Bookings] CHECK CONSTRAINT [CK_Bookings_Time]
GO
ALTER TABLE [dbo].[Users]  WITH CHECK ADD  CONSTRAINT [CK_Users_Email] CHECK  (([Email] like '%@%.%'))
GO
ALTER TABLE [dbo].[Users] CHECK CONSTRAINT [CK_Users_Email]
GO
USE [master]
GO
ALTER DATABASE [MeetingSchedulerDb] SET  READ_WRITE 
GO
```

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