using Xunit;
using Npgsql;
using Testcontainers.PostgreSql;
using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Repositories;
using Services = EventsWebApplication.Services;


namespace EventService.IntegrationTests
{
    public class EventServiceTests : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres;

        public EventServiceTests()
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
                    "TRUNCATE TABLE Event RESTART IDENTITY CASCADE;");
            }
            catch (PostgresException ex)
            {
            }
        }

        [Fact]
        public async Task Filter_Events()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var evnt1 = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(evnt1);

            var fromDate = DateTime.UtcNow.AddDays(1);
            var evnt2 = new Event
            (
                Guid.NewGuid(),
                "Event2",
                string.Empty,
                fromDate,
                DateTime.UtcNow.AddDays(4),
                1,
                1
            );
            await context.Events.AddAsync(evnt2);
            await context.SaveChangesAsync();

            await using var verifyContext = CreateContext();
            var repo = new EventRepository(verifyContext);
            var eventService = new Services.EventService(repo);

            // Act
            var filterByTitle = eventService.GetAll("Event1", null, null).Items;
            var filterByFrom = eventService.GetAll(null, fromDate, null).Items;

            // Assert
            Assert.Single(filterByTitle, item => item.Title == "Event1");
            Assert.Single(filterByFrom, item => item.Title == "Event2");
        }

        [Fact]
        public async Task Pagination_Events()
        {
            // Arrange
            await ResetDatabaseAsync();
            await using var context = CreateContext();

            var evnt1 = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(3),
                1,
                1
            );
            await context.Events.AddAsync(evnt1);

            var fromDate = DateTime.UtcNow.AddDays(1);
            var evnt2 = new Event
            (
                Guid.NewGuid(),
                "Event2",
                string.Empty,
                fromDate,
                DateTime.UtcNow.AddDays(4),
                1,
                1
            );
            await context.Events.AddAsync(evnt2);
            await context.SaveChangesAsync();

            await using var verifyContext = CreateContext();
            var repo = new EventRepository(verifyContext);
            var eventService = new Services.EventService(repo);
            var pageSize = 1;

            // Act
            var page1 = eventService.GetAll(null, null, null, 1, pageSize).Items;
            var page2 = eventService.GetAll(null, null, null, 2, pageSize).Items;

            // Assert
            Assert.NotNull(page1);
            Assert.NotNull(page2);
            Assert.Equal(1, page1?.Count());
            Assert.Equal(1, page2?.Count());
            Assert.NotEqual(page1?.First().Id, page2?.First().Id);
        }
    }
}
