using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Enums;
using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Exceptions;
using EventsWebApplication.Services.Interfaces;


namespace EventsWebApplication.Services
{
    public class BookingService : IBookingService
    {
        private readonly IEventService _eventService;
        private readonly AppDbContext _context;

        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public BookingService(IEventService eventService, AppDbContext context)
        {
            _eventService = eventService;
            _context = context;
        }

        public async Task<Booking> CreateBookingAsync(Guid eventId)
        {
            var evnt = _eventService.GetEvent(eventId);
            Booking newBooking = null;

            await _semaphore.WaitAsync();
            
            try
            {
                if (!evnt.TryReserveSeats())
                {
                    throw new NoAvailableSeatsException("No available seats for this event");
                }

                newBooking = new Booking(Guid.NewGuid(), evnt.Id, BookingStatusEnum.Pending, DateTime.Now);

                _context.Events.Update(evnt);
                await _context.Bookings.AddAsync(newBooking);
                await _context.SaveChangesAsync();
            }
            finally
            {
                _semaphore.Release();
            }
            
            return newBooking;
        }

        public async Task<Booking?> GetBookingByIdAsync(Guid bookingId)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId);

            return booking != null ? booking : null;
        }
    }
}
