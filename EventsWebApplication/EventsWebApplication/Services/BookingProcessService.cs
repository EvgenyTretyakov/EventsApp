using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;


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
                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                        var pendingBookings = await context.Bookings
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
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    evnt = context.Events.FirstOrDefault(x => x.Id == booking.EventId);

                    booking.Confirm();

                    context.Bookings.Update(booking);
                    await context.SaveChangesAsync();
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
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    booking.Reject();

                    context.Bookings.Update(booking);
                    await context.SaveChangesAsync();

                    if (evnt != null)
                    {
                        evnt.ReleaseSeats();

                        context.Events.Update(evnt);
                        await context.SaveChangesAsync();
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
