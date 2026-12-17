using EventsWebApplication.Models;

namespace EventsWebApplication.Repositories.Interfaces
{
    public interface IEventRepository
    {
        IQueryable<Event> GetList();
        Task AddAsync(Event newEvnt);
        void Update(Event newEvnt);
        Task<bool> DeleteAsync(Event existEvent);
    }
}
