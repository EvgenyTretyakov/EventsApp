using Microsoft.EntityFrameworkCore;

using EventsWebApplication.Enums;
using EventsWebApplication.Models;
using EventsWebApplication.Exceptions;
using EventsWebApplication.Services.Interfaces;
using EventsWebApplication.Repositories.Interfaces;


namespace EventsWebApplication.Services
{
    public class BookingService : IBookingService
    {
        private readonly IEventService _eventService;
        private readonly IBookingRepository _bookingRepository;

        public BookingService(IEventService eventService, IBookingRepository bookingRepository)
        {
            _eventService = eventService;
            _bookingRepository = bookingRepository;
        }

        public async Task<Booking> CreateBookingAsync(Guid eventId)
        {
            Booking newBooking = null;

            await BlockingService.semaphore.WaitAsync();
            
            try
            {
                var evnt = _eventService.GetEvent(eventId);

                if (!evnt.TryReserveSeats())
                {
                    throw new NoAvailableSeatsException("No available seats for this event");
                }

                newBooking = new Booking(Guid.NewGuid(), evnt.Id, BookingStatusEnum.Pending, DateTime.UtcNow);

                _eventService.Update(eventId, evnt);

                await _bookingRepository.AddAsync(newBooking);
            }
            finally
            {
                BlockingService.semaphore.Release();
            }
            
            return newBooking;
        }

        public async Task<Booking?> GetBookingByIdAsync(Guid bookingId)
        {
            var booking = await _bookingRepository.GetList().FirstOrDefaultAsync(x => x.Id == bookingId);

            return booking != null ? booking : null;
        }
    }
}
