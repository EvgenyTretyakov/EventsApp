using EventsWebApplication.DataAccess;
using EventsWebApplication.Enums;
using EventsWebApplication.Models;
using EventsWebApplication.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace EventService.IntegrationTests
{
    public class BookingRepositoryTests : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres;

        public BookingRepositoryTests()
        {
            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .Build();
        }

        public async Task InitializeAsync()
        {
            await _postgres.StartAsync();
        }

        public async Task DisposeAsync()
        {
            await _postgres.DisposeAsync();
        }

        private AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

            var context = new AppDbContext(options);
            context.Database.Migrate();
            return context;
        }

        private async Task ResetDatabaseAsync()
        {
            await using var context = CreateContext();
            try
            {
                await context.Database.ExecuteSqlRawAsync(
                    "TRUNCATE TABLE booking RESTART IDENTITY CASCADE;\nTRUNCATE TABLE event RESTART IDENTITY CASCADE;");
            }
            catch (PostgresException ex)
            {
            }
        }

        [Fact]
        public async Task Check_MigrationApplied()
        {
            await using var context = CreateContext();

            var resultEvent = await context.Database.SqlQueryRaw<int>(
                "SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'event'")
                .ToListAsync();
            var resultBooking = await context.Database.SqlQueryRaw<int>(
                "SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'booking'")
                .ToListAsync();
            var resultFK = await context.Database.SqlQueryRaw<int>(
                "SELECT 1 FROM information_schema.table_constraints WHERE constraint_type = 'FOREIGN KEY' AND table_schema = 'public' AND table_name = 'booking'")
                .ToListAsync();

            Assert.Single(resultEvent);
            Assert.Single(resultBooking);
            Assert.Single(resultFK);
        }

        [Fact]
        public async Task Get_AllBookings()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var allBookingsCount = 1;
            var bookingId = Guid.NewGuid();
            var eventId = Guid.NewGuid();
            var newEvnt = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(newEvnt);
            await context.SaveChangesAsync();

            // Act
            var repo = new BookingRepository(context);
            var newBooking = new Booking(bookingId, eventId, BookingStatusEnum.Pending, DateTime.UtcNow);
            await repo.AddAsync(newBooking);

            var verifyRepo = new BookingRepository(context);
            var bookings = verifyRepo.GetList().ToList();

            // Assert
            Assert.NotNull(bookings);
            Assert.Equal(allBookingsCount, bookings.Count);
        }

        [Fact]
        public async Task Add_NewBooking()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var bookingId = Guid.NewGuid();
            var eventId = Guid.NewGuid();
            var newEvnt = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(newEvnt);
            await context.SaveChangesAsync();

            // Act
            var repo = new BookingRepository(context);
            var newBooking = new Booking(bookingId, eventId, BookingStatusEnum.Pending, DateTime.UtcNow);
            await repo.AddAsync(newBooking);

            var verifyRepo = new BookingRepository(context);
            var booking = verifyRepo.GetList().FirstOrDefault(x => x.Id == bookingId);

            // Assert
            Assert.NotNull(booking);
        }

        [Fact]
        public async Task Update_ExistBooking()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var bookingId = Guid.NewGuid();
            var eventId = Guid.NewGuid();
            var newEvnt = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(newEvnt);
            await context.SaveChangesAsync();

            // Act
            var repo = new BookingRepository(context);
            var newBooking = new Booking(bookingId, eventId, BookingStatusEnum.Pending, DateTime.UtcNow);
            await repo.AddAsync(newBooking);

            newBooking.Status = BookingStatusEnum.Confirmed;
            repo.Update(newBooking);

            var verifyRepo = new BookingRepository(context);
            var booking = verifyRepo.GetList().FirstOrDefault(x => x.Id == bookingId);

            // Assert
            Assert.Equal(BookingStatusEnum.Confirmed, booking?.Status);
        }
    }
}
