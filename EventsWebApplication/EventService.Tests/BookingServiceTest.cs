using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using EventsWebApplication.Enums;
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
    public class BookingServiceTest : IDisposable
    {
        private readonly IServiceScope _scope;
        private readonly ServiceProvider _serviceProvider;

        private IEventService _eventService;
        private IBookingService _bookingService;
        private BookingProcessService _bookingProcessService;

        public BookingServiceTest()
        {
            var dbName = Guid.NewGuid().ToString();
            var services = new ServiceCollection();

            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IEventService, WebApp.Services.EventService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddSingleton<BookingProcessService>();

            _serviceProvider = services.BuildServiceProvider();
            _scope = _serviceProvider.CreateScope();

            _eventService = _scope.ServiceProvider.GetRequiredService<IEventService>();
            _bookingService = _scope.ServiceProvider.GetRequiredService<IBookingService>();

            var loggerFactory = LoggerFactory.Create(builder => builder.AddDebug());
            var logger = loggerFactory.CreateLogger<BookingProcessService>();
            var scopeFactory = _scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>();
            _bookingProcessService = new BookingProcessService(scopeFactory, logger);
        }

        public void Dispose()
        {
            _scope.Dispose();
            _serviceProvider.Dispose();
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_Booking_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var newEvent = new Event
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
            await _eventService.AddAsync(newEvent);
            var newBooking = await _bookingService.CreateBookingAsync(eventId);
            var booking = await _bookingService.GetBookingByIdAsync(newBooking.Id);

            //Assert
            Assert.Equal(BookingStatusEnum.Pending, booking?.Status);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_SeveralBookings_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 2;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var newBooking1 = await _bookingService.CreateBookingAsync(eventId);
            var newBooking2 = await _bookingService.CreateBookingAsync(eventId);

            //Assert
            Assert.True(newBooking1.Id != newBooking2.Id);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_OverBooking_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 2;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var newBooking1 = await _bookingService.CreateBookingAsync(eventId);
            var newBooking2 = await _bookingService.CreateBookingAsync(eventId);

            //Assert
            await Assert.ThrowsAsync<NoAvailableSeatsException>(async () => await _bookingService.CreateBookingAsync(eventId));
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Get_BookingById_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 2;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var newBooking = await _bookingService.CreateBookingAsync(eventId);
            var booking = await _bookingService.GetBookingByIdAsync(newBooking.Id);

            //Assert
            Assert.NotNull(booking);
            Assert.Equal(BookingStatusEnum.Pending, booking?.Status);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Change_BookingStatus_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 1;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var booking = await _bookingService.CreateBookingAsync(eventId);
            var id = booking.Id;
            var status1 = booking.Status;

            await _bookingProcessService.StartAsync(new CancellationToken());
            await Task.Delay(10000);
            await _bookingProcessService.StopAsync(new CancellationToken());

            booking = await _bookingService.GetBookingByIdAsync(id);
            var status2 = booking?.Status;

            //Assert
            Assert.Equal(BookingStatusEnum.Pending, status1);
            Assert.Equal(BookingStatusEnum.Confirmed, status2);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_Booking_MinusAvailableSeats_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 3;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var booking = await _bookingService.CreateBookingAsync(eventId);
            var evnt = _eventService.GetEvent(eventId);

            //Assert
            Assert.Equal(evnt.TotalSeats - 1, evnt.AvailableSeats);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Change_StatusToConfirm_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 1;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var booking = await _bookingService.CreateBookingAsync(eventId);
            booking.Confirm();

            //Assert
            Assert.Equal(BookingStatusEnum.Confirmed, booking.Status);
            Assert.NotNull(booking.ProcessedAt);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Change_StatusToRejected_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 1;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var booking = new Booking(_eventService);
            var bookingCreated = await _bookingService.CreateBookingAsync(eventId);

            booking.Id = bookingCreated.Id;
            booking.EventId = bookingCreated.EventId;
            booking.CreatedAt = bookingCreated.CreatedAt;
            booking.ProcessedAt = bookingCreated.ProcessedAt;
            booking.Status = bookingCreated.Status;

            booking.Reject();

            //Assert
            Assert.Equal(BookingStatusEnum.Rejected, booking.Status);
            Assert.NotNull(booking.ProcessedAt);
            Assert.Equal(seatsCount, newEvent.AvailableSeats);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_BookingAfterReject_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 1;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );

            //Act
            await _eventService.AddAsync(newEvent);
            var booking = new Booking(_eventService);
            var bookingCreated = await _bookingService.CreateBookingAsync(eventId);

            booking.Id = bookingCreated.Id;
            booking.EventId = bookingCreated.EventId;
            booking.CreatedAt = bookingCreated.CreatedAt;
            booking.ProcessedAt = bookingCreated.ProcessedAt;
            booking.Status = bookingCreated.Status;

            booking.Reject();

            var bookingAfterReject = await _bookingService.CreateBookingAsync(eventId);

            //Assert
            Assert.NotNull(bookingAfterReject);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Defend_FromOverbooking_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 5;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );
            var bookingCount = 0;
            var exceptionCount = 0;
            const int concurrentRequests = 20;

            //Act
            await _eventService.AddAsync(newEvent);
            /*
            await Parallel.ForAsync(0, 20, async(i, token) =>
            {
                await Task.Delay(1000);
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

                    await bookingService.CreateBookingAsync(eventId);
                    Interlocked.Increment(ref bookingCount);
                }
                catch (NoAvailableSeatsException ex)
                {
                    Interlocked.Increment(ref exceptionCount);
                }
            });
            */
            var tasks = Enumerable.Range(0, concurrentRequests)
            .Select(_ => Task.Run(async () =>
            {
                using var scope = _serviceProvider.CreateScope();
                var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                try
                {
                    await bookingService.CreateBookingAsync(eventId);
                    return true;
                }
                catch (NoAvailableSeatsException)
                {
                    return false;
                }
            }));

            var results = await Task.WhenAll(tasks);
            var successCount = results.Count(result => result == true);

            //Assert
            /*
            Assert.Equal(5, bookingCount);
            Assert.Equal(15, exceptionCount);
            Assert.Equal(0, newEvent.AvailableSeats);
            */
            Assert.Equal(seatsCount, successCount);
        }

        [Fact]
        [Trait("Category", "Success")]
        public async Task Create_BookingWithUniqueId_Success()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var seatsCount = 10;
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                seatsCount,
                seatsCount
            );
            var list = new ConcurrentBag<Guid>();

            //Act
            await _eventService.AddAsync(newEvent);
            await Parallel.ForAsync(0, 10, async (i, token) =>
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

                    var booking = await bookingService.CreateBookingAsync(eventId);
                    list.Add(booking.Id);
                }
                catch (Exception ex)
                {
                    throw new Exception(ex.Message);
                }
            });
            bool isUnique = list.All(new HashSet<Guid>().Add);

            //Assert
            Assert.True(isUnique);
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Create_BookingForUnexistEvent_Unsuccess()
        {
            //Arrange
            var eventId = Guid.NewGuid();

            //Act & Assert
            await Assert.ThrowsAsync<NotFoundException>(async () => await _bookingService.CreateBookingAsync(eventId));
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Create_BookingForDeletedEvent_Unsuccess()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                1,
                1
            );

            //Act & Assert
            await _eventService.AddAsync(newEvent);
            await _eventService.DeleteAsync(eventId);
            await Assert.ThrowsAsync<NotFoundException>(async () => await _bookingService.CreateBookingAsync(eventId));
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Get_Booking_Unsuccess()
        {
            //Arrange
            var bookingId = Guid.NewGuid();

            //Act
            var booking = await _bookingService.GetBookingByIdAsync(bookingId);

            //Assert
            Assert.Null(booking);
        }

        [Fact]
        [Trait("Category", "Unsuccess")]
        public async Task Booking_NoAvailableSeats_Unsuccess()
        {
            //Arrange
            var eventId = Guid.NewGuid();
            var newEvent = new Event
            (
                eventId,
                "Event1",
                string.Empty,
                DateTime.Now,
                DateTime.Now.AddDays(3),
                2,
                0
            );

            //Act
            newEvent.AvailableSeats = 0;
            await _eventService.AddAsync(newEvent);

            //Assert
            await Assert.ThrowsAsync<NoAvailableSeatsException>(async () => await _bookingService.CreateBookingAsync(eventId));
        }
    }
}
