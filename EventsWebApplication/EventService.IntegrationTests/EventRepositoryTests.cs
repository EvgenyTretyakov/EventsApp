
using Xunit;
using Npgsql;
using Testcontainers.PostgreSql;
using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Repositories;

namespace EventService.IntegrationTests
{
    public class EventRepositoryTests : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres; 

        public EventRepositoryTests()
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
                    "TRUNCATE TABLE event RESTART IDENTITY CASCADE;");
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
        public async Task Get_AllEvents()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var allEventsCount = 1;
            var newEvnt = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(newEvnt);
            await context.SaveChangesAsync();

            //Act
            var verifyRepo = new EventRepository(context);
            var evntsList = verifyRepo.GetList().ToList();

            //Assert
            Assert.NotNull(evntsList);
            Assert.Equal(allEventsCount, evntsList.Count);
        }

        [Fact]
        public async Task Add_NewEvent()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var repo = new EventRepository(context);
            var evntId = Guid.NewGuid();
            var newEvnt = new Event
            (
                evntId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await repo.AddAsync(newEvnt);

            // Act
            var verifyRepo = new EventRepository(context);
            var savedEvnt = verifyRepo.GetList().FirstOrDefault(x => x.Id == evntId);

            // Assert
            Assert.NotNull(savedEvnt);
        }

        [Fact]
        public async Task Update_ExistEvent()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var repo = new EventRepository(context);
            var evntId = Guid.NewGuid();
            var newEvnt = new Event
            (
                evntId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await repo.AddAsync(newEvnt);

            newEvnt.Title = "Event11";
            repo.Update(newEvnt);

            // Act
            var verifyRepo = new EventRepository(context);
            var evnt = verifyRepo.GetList().FirstOrDefault(x => x.Id == evntId);

            // Assert
            Assert.NotNull(evnt);
            Assert.Equal("Event11", evnt.Title);
        }

        [Fact]
        public async Task Delete_Event()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var repo = new EventRepository(context);
            var evntId = Guid.NewGuid();
            var newEvnt = new Event
            (
                evntId,
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await repo.AddAsync(newEvnt);

            // Act
            var verifyRepo = new EventRepository(context);
            await verifyRepo.DeleteAsync(newEvnt);
            var evnt = verifyRepo.GetList().FirstOrDefault(x => x.Id == evntId);

            // Assert
            Assert.Null(evnt);
        }
    }
}
