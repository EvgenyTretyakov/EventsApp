using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Repositories.Interfaces;

namespace EventsWebApplication.Repositories
{
    public class BookingRepository : IBookingRepository
    {
        private readonly AppDbContext _context;

        public BookingRepository(AppDbContext context)
        {
            _context = context;
        }

        public IQueryable<Booking> GetList()
        {
            return _context.Bookings;
        }

        public async Task AddAsync(Booking newBooking)
        {
            await _context.Bookings.AddAsync(newBooking);
            await _context.SaveChangesAsync();
        }

        public void Update(Booking newBooking)
        {
            _context.Bookings.Update(newBooking);
            _context.SaveChanges();
        }
    }
}
