using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Models;
using EventsWebApplication.Repositories.Interfaces;


namespace EventsWebApplication.Services
{
    public class BookingProcessService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BookingProcessService> _logger;

        private readonly SemaphoreSlim _processingSemaphore = new(1, 1);

        public BookingProcessService(
            IServiceScopeFactory scopeFactory,
            ILogger<BookingProcessService> logger
            )
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var bookingRep = scope.ServiceProvider.GetRequiredService<IBookingRepository>();

                        var pendingBookings = await bookingRep.GetList()
                            .Where(x => x.Status == Enums.BookingStatusEnum.Pending).ToListAsync();
                        var tasks = pendingBookings.Select(booking => ProcessBookingAsync(booking, stoppingToken));

                        await Task.WhenAll(tasks);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception e)
                {
                    _logger.LogInformation(e.Message);
                    continue;
                }

                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }

        private async Task ProcessBookingAsync(Booking booking, CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);

            await _processingSemaphore.WaitAsync(stoppingToken);

            Event? evnt = null;

            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var eventRepo = scope.ServiceProvider.GetRequiredService<IEventRepository>();

                    evnt = eventRepo.GetList().FirstOrDefault(x => x.Id == booking.EventId);

                    var bookingRepo = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
                    
                    var bookingData = bookingRepo.GetList().FirstOrDefault(x => x.Id == booking.Id);

                    if (bookingData != null)
                    {
                        bookingData.Confirm();
                        bookingRepo.Update(bookingData);
                    }
                }

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var bookingRepo = scope.ServiceProvider.GetRequiredService<IBookingRepository>();

                    booking.Reject();

                    bookingRepo.Update(booking);

                    if (evnt != null)
                    {
                        evnt.ReleaseSeats();

                        var eventRepo = scope.ServiceProvider.GetRequiredService<IEventRepository>();
                        eventRepo.Update(evnt);
                    }
                }

                _logger.LogInformation("Warning");
            }
            finally
            {
                _processingSemaphore.Release();
            }
        }
    }
}
