using EventsWebApplication.Models;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Repositories.Interfaces;

namespace EventsWebApplication.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly AppDbContext _context;

        public EventRepository(AppDbContext context)
        {
            _context = context;
        }

        public IQueryable<Event> GetList()
        {
            return _context.Events;
        }

        public async Task AddAsync(Event newEvnt)
        {
            await _context.Events.AddAsync(newEvnt);
            await _context.SaveChangesAsync();
        }

        public void Update(Event newEvnt)
        {
            _context.Events.Update(newEvnt);
            _context.SaveChanges();
        }

        public async Task<bool> DeleteAsync(Event existEvent)
        {
            _context.Events.Remove(existEvent);
            var result = await _context.SaveChangesAsync();

            return result != 0;
        }
    }
}
