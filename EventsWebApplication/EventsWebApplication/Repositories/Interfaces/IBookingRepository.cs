using EventsWebApplication.Models;

namespace EventsWebApplication.Repositories.Interfaces
{
    public interface IBookingRepository
    {
        IQueryable<Booking> GetList();
        Task AddAsync(Booking newBooking);
        void Update(Booking newBooking);
    }
}
