using ASPNETCore.Domain.Entities;

namespace ASPNETCore.Application.DTO
{
    public class SupportTicketDTO
    {
        public SupportTicketDTO() { }

        public SupportTicketDTO(SupportTicket entity)
        {
            if (entity == null) return;

            Id = entity.Id;
            Message = entity.Message;
            CreatedAt = entity.CreatedAt;
            IsResolved = entity.IsResolved;
            ModeratorResponse = entity.ModeratorResponse;
            ResolvedAt = entity.ResolvedAt;
            SenderId = entity.SenderId;

            if (entity.Sender != null)
                Sender = new UserDTO(entity.Sender); 

            if (entity.ResolvedByUser != null)
                ResolvedByUser = new UserDTO(entity.ResolvedByUser);
        }

        public int Id { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsResolved { get; set; }
        public string? ModeratorResponse { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string SenderId { get; set; }
        public UserDTO? Sender { get; set; }
        public UserDTO? ResolvedByUser { get; set; }
    }
}