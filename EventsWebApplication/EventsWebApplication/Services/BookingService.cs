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

        public static SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public BookingService(IEventService eventService, IBookingRepository bookingRepository)
        {
            _eventService = eventService;
            _bookingRepository = bookingRepository;
        }

        public async Task<Booking> CreateBookingAsync(Guid eventId)
        {
            var evnt = _eventService.GetEvent(eventId);
            Booking newBooking = null;

            //await _semaphore.WaitAsync();
            await BlockingService.semaphore.WaitAsync();
            
            try
            {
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
                //_semaphore.Release();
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
