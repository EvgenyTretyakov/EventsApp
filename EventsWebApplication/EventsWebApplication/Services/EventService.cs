using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using EventsWebApplication.Models;
using EventsWebApplication.Exceptions;
using EventsWebApplication.DataAccess;
using EventsWebApplication.Services.Interfaces;

namespace EventsWebApplication.Services
{
    public class EventService : IEventService
    {
        private readonly AppDbContext _context;

        public EventService(AppDbContext context)
        {
            _context = context;
        }

        //Метод добавления нового события
        public async Task AddAsync(Event newEvnt)
        {
            var sameEvent = _context.Events.FirstOrDefault(x =>
                x.Title == newEvnt.Title &&
                x.StartAt == newEvnt.StartAt &&
                x.EndAt == newEvnt.EndAt &&
                x.TotalSeats == newEvnt.TotalSeats);

            if (sameEvent == null)
            {
                var result = DateTime.Compare(newEvnt.StartAt.Value, newEvnt.EndAt.Value);
                if (result > 0)
                {
                    throw new ValidationException("Даты окончания и начала события не корректны.");
                }

                if (newEvnt.TotalSeats <= 0)
                {
                    throw new ValidationException("Значение общего количества мест на событии должно быть больше 0.");
                }

                newEvnt.Id = newEvnt.Id != Guid.Empty ? newEvnt.Id : Guid.NewGuid();

                await _context.Events.AddAsync(newEvnt);
                await _context.SaveChangesAsync();
            }
            else
            {
                throw new ValidationException("Такое событие уже есть в списке!");
            }
        }

        //Метод удаления события
        public async Task<bool> DeleteAsync(Guid id)
        {
            var existEvent = await _context.Events.FirstOrDefaultAsync(x => x.Id == id);

            if (existEvent == null)
            {
                throw new NotFoundException("Событие не найдено.");
            }

            _context.Events.Remove(existEvent);
            await _context.SaveChangesAsync();

            return await Task.FromResult<bool>(true);
        }

        //Метод получения всех событий
        public PagedResult<Event> GetAll(string? title, DateTime? from, DateTime? to, int? page = 1, int? pageSize = 10)
        {
            var eventsFiltered = _context.Events.AsEnumerable();

            if (!string.IsNullOrEmpty(title))
            {
                eventsFiltered = eventsFiltered.Where(x => x.Title.ToUpper().Contains(title.ToUpper()));
            }

            if (from.HasValue)
            {
                eventsFiltered = eventsFiltered.Where(x => x.StartAt.HasValue).Where(x => x.StartAt.Value.Date >= from.Value.Date);
            }

            if (to.HasValue)
            {
                eventsFiltered = eventsFiltered.Where(x => x.EndAt.HasValue).Where(x => x.EndAt.Value.Date <= to.Value.Date);
            }

            var currentPageItems = eventsFiltered
                .Skip((page.Value - 1) * pageSize.Value)
                .Take(pageSize.Value)
                .ToList();

            return new PagedResult<Event>
            {
                TotalItems = eventsFiltered.Count(),
                Items = currentPageItems,
                CurrentPage = page.Value,
                CurrentPageTotalItems = currentPageItems.Count
            };
        }

        //Метод получения события по идентификатору
        public Event GetEvent(Guid id)
        {
            var eventData = _context.Events.FirstOrDefault(x => x.Id == id);

            if (eventData == null)
            {
                throw new NotFoundException("Событие не найдено.");
            }

            return eventData;
        }

        //Метод изменения информации события
        public void Update(Guid id, Event newEvnt)
        {
            var oldEvnt = _context.Events.FirstOrDefault(x => x.Id == id);
            if (oldEvnt == null)
            {
                throw new NotFoundException("Событие не найдено.");
            }

            if (oldEvnt.Title != newEvnt.Title ||
                oldEvnt.Description != newEvnt.Description ||
                oldEvnt.StartAt != newEvnt.StartAt ||
                oldEvnt.EndAt != newEvnt.EndAt ||
                oldEvnt.AvailableSeats != newEvnt.AvailableSeats)
            {
                var result = DateTime.Compare(newEvnt.StartAt.Value, newEvnt.EndAt.Value);
                if (result > 0)
                {
                    throw new ValidationException("Дата окончания события должна быть больше даты начала.");
                }

                oldEvnt.Title = newEvnt.Title;
                oldEvnt.Description = newEvnt.Description;
                oldEvnt.StartAt = newEvnt.StartAt;
                oldEvnt.EndAt = newEvnt.EndAt;
                oldEvnt.AvailableSeats = newEvnt.AvailableSeats;

                _context.Events.Update(oldEvnt);
                _context.SaveChanges();
            }
        }
    }
}
