using System.ComponentModel.DataAnnotations;

namespace EventsWebApplication.Models
{
    public class Event
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        [Required]
        public DateTime? StartAt { get; set; } = null!;
        [Required]
        public DateTime? EndAt { get; set; } = null!;
        [Required]
        public int TotalSeats { get; set; } = 0!;
        public int AvailableSeats { get; set; }

        public List<Booking> Bookings { get; set; } // ссылка на список бронирований

        private Event() { }

        public Event(
            Guid id,
            string title,
            string? description,
            DateTime? startAt,
            DateTime? endAt,
            int totalSeats,
            int availableSeats)
        {
            Id = id;
            Title = title;
            Description = description;
            StartAt = startAt;
            EndAt = endAt;
            TotalSeats = totalSeats;
            AvailableSeats = availableSeats;
        }

        public bool TryReserveSeats(int count = 1)
        {
            if (AvailableSeats - count < 0)
            {
                return false;
            }

            AvailableSeats -= count;

            return true;
        }

        public void ReleaseSeats(int count = 1)
        {
            AvailableSeats += count;
        }
    }
}
