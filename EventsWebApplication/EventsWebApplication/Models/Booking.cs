using EventsWebApplication.Enums;
using EventsWebApplication.Services.Interfaces;

namespace EventsWebApplication.Models
{
    public class Booking
    {
        private readonly IEventService _eventService;

        private Booking() { }

        public Booking(Guid id, Guid eventId, BookingStatusEnum status, DateTime createdAt)
        {
            Id = id;
            EventId = eventId;
            Status = status;
            CreatedAt = createdAt;
        }

        public Booking(IEventService eventService)
        {
            _eventService = eventService;
        }

        public Guid Id { get; set; }
        public Guid EventId { get; set; }
        public BookingStatusEnum Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }

        public Event Event { get; set; } // ссылка на событие

        public void Confirm()
        {
            Status = BookingStatusEnum.Confirmed;
            ProcessedAt = DateTime.UtcNow;
        }

        public void Reject()
        {
            Status = BookingStatusEnum.Rejected;
            ProcessedAt = DateTime.UtcNow;

            var evnt = _eventService?.GetEvent(EventId);
            evnt?.ReleaseSeats();

            if (evnt != null)
            {
                _eventService?.Update(EventId, evnt);
            }
        }
    }
}
