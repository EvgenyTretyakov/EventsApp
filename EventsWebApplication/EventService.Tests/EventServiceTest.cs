using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;

using EventsWebApplication.Models;
using EventsWebApplication.Services;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Exceptions;
using EventsWebApplication.Repositories;
using EventsWebApplication.Services.Interfaces;
using EventsWebApplication.Repositories.Interfaces;
using WebApp = EventsWebApplication;


namespace EventService.Tests
{
    public class EventServiceTest : IDisposable
    {
        private readonly IServiceScope _scope;
        private readonly ServiceProvider _serviceProvider;

        private IEventService _eventService;

        public static IEnumerable<Event> TestData()
        {
            return
            [
                new Event ( Guid.Parse("077c6978-9d5f-4e34-926a-15b003327115"), "Event1", string.Empty, DateTime.Now, DateTime.Now.AddDays(2), 1, 1 ),
                new Event ( Guid.Empty, "Event2", string.Empty, DateTime.Now.AddDays(1), DateTime.Now.AddDays(3), 1, 1 ),
                new Event ( Guid.Parse("177c6978-9d5f-4e34-926a-15b003327115"), "Event3", string.Empty, DateTime.Now.AddDays(2), DateTime.Now.AddDays(4), 1, 1 ),
                new Event ( Guid.Empty, "Event4", string.Empty, DateTime.Now.AddDays(3), DateTime.Now.AddDays(5), 1, 1 ),
            ];
        }

        public EventServiceTest()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();

            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IEventService, WebApp.Services.EventService>();
            services.AddScoped<IBookingService, BookingService>();

            _serviceProvider = services.BuildServiceProvider();
            _scope = _serviceProvider.CreateScope();

            _eventService = _scope.ServiceProvider.GetRequiredService<IEventService>();
        }

        public void Dispose()
        {
            _scope.Dispose();
            _serviceProvider.Dispose();
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_Event_Success()
        {
            //Arrange
            var newEvent = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(newEvent);

            //Assert
            Assert.Equal("Event1", _eventService.GetAll(null, null, null).Items?.FirstOrDefault()?.Title);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Get_AllEvents_Success()
        {
            //Arrange
            var allEventsCount = 1;

            //Act
            await _eventService.AddAsync(
                new Event
                (
                    Guid.NewGuid(),
                    "Event1",
                    string.Empty,
                    DateTime.Now,
                    DateTime.Now.AddDays(3),
                    1,
                    1
                ));
            var resultCount = _eventService.GetAll(null, null, null).TotalItems;

            //Assert
            Assert.Equal(allEventsCount, resultCount);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Get_EventById_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var eventNew = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(eventNew);
            var eventData = _eventService.GetEvent(eventId);

            //Assert
            Assert.Equal(eventId, eventData?.Id);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Update_Event_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var eventTest = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );
            var newTitle = "Event11";

            //Act
            await _eventService.AddAsync(eventTest);
            
            eventTest.Title = newTitle;
            _eventService.Update(eventId, eventTest);

            var eventData = _eventService.GetEvent(eventId);

            //Assert
            Assert.Equal(newTitle, eventData?.Title);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Delete_Event_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var eventTest = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(eventTest);
            await _eventService.DeleteAsync(eventId);

            //Assert
            Assert.Throws<NotFoundException>(() => _eventService.GetEvent(eventId));
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Filter_ByTitle_Success()
        {
            //Arrange
            var event1 = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );
            var event2 = new Event
            (
                Guid.NewGuid(),
                "Event2",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(event1);
            await _eventService.AddAsync(event2);
            var result = _eventService.GetAll("Event1", null, null).Items;

            //Assert
            Assert.Single(result, item => item.Title == "Event1");
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Filter_ByDates_Success()
        {
            //Arrange
            var event1StartAt = DateTime.Now;
            var event2EndAt = DateTime.Now.AddDays(3);
            var event1 = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                event1StartAt,
                DateTime.Now.AddDays(2),
                1,
                1
            );
            var event2 = new Event
            (
                Guid.NewGuid(),
                "Event2",
                string.Empty,
                DateTime.Now.AddDays(1),
                event2EndAt,
                1,
                1
            );

            //Act
            await _eventService.AddAsync(event1);
            await _eventService.AddAsync(event2);
            var result1 = _eventService.GetAll(null, event1StartAt, null).Items;
            var result2 = _eventService.GetAll(null, null, event2EndAt).Items;

            //Assert
            Assert.True(result1.All(x => x.StartAt >= event1StartAt));
            Assert.True(result2.All(x => x.EndAt <= event2EndAt));
        }

        [Theory]
        [InlineData(1, 2)]
        [InlineData(2, 2)]
        [Trait("Category", "Success")]
        public async Task Get_PagedEvents_Success(int pageNumber, int pageSize)
        {
            //Arrange

            //Act
            foreach (var item in TestData())
            {
                await _eventService.AddAsync(item);
            }
            var result = _eventService.GetAll(null, null, null, pageNumber, pageSize).Items;

            //Assert
            Assert.True(result.Count() == pageSize);
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Get_NotExistEvent_Unsuccess()
        {
            //Arrange
            var id = Guid.NewGuid();

            //Act
            foreach (var item in TestData())
            {
                await _eventService.AddAsync(item);
            }
            var result = _eventService.GetAll(null, null, null).Items?.FirstOrDefault(x => x.Id == id);

            //Assert
            Assert.Null(result);
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Update_Event_Unsuccess()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var eventTest = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );
            var newTitle = "Event11";

            //Act
            await _eventService.AddAsync(eventTest);

            eventTest.Title = newTitle;

            //Assert
            Assert.Throws<NotFoundException>(() => _eventService.Update(Guid.NewGuid(), eventTest));
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Create_Event_Unsuccess()
        {
            //Arrange
            var date = DateTime.Now;
            var newEvent = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                date.AddDays(1),
                date,
                1,
                1
            );

            //Act & Assert
            await Assert.ThrowsAsync<ValidationException>(async () => await _eventService.AddAsync(newEvent));
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Create_SameEvent_Unsuccess()
        {
            //Arrange
            var date = DateTime.Now;
            var newEvent = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                date,
                date.AddDays(3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(newEvent);

            //Assert
            await Assert.ThrowsAsync<ValidationException>(async () => await _eventService.AddAsync(newEvent));
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Update_EventWithInncorrectData_Unsuccess()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var eventAdd = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );
            var eventUpdate = new Event
            (
                Guid.NewGuid(),
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(-3),
                1,
                1
            );

            //Act
            await _eventService.AddAsync(eventAdd);

            //Assert
            await Assert.ThrowsAsync<ValidationException>(async () => _eventService.Update(eventId, eventUpdate));
        }
    }
}
