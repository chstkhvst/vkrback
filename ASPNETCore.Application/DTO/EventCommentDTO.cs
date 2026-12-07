using ASPNETCore.Domain.Entities;

namespace ASPNETCore.Application.DTO
{
    public class EventCommentDTO
    {
        public EventCommentDTO() { }

        public EventCommentDTO(EventComment entity)
        {
            if (entity == null) return;

            Id = entity.Id;
            Text = entity.Text;
            CreatedAt = entity.CreatedAt;
            EventId = entity.EventId;
            UserId = entity.UserId;

            if (entity.User != null)
            {
                User = new UserDTO(entity.User); 
            }
            if (entity.VolunteerEvent != null)
            {
                EventName = entity.VolunteerEvent.Name;
            }
        }

        public int Id { get; set; }
        public string Text { get; set; }
        public DateTime CreatedAt { get; set; }
        public int EventId { get; set; }
        public string UserId { get; set; }
        public string? EventName { get; set; }

        public UserDTO? User { get; set; } 
    }
}