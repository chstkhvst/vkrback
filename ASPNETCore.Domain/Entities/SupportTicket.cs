using System.ComponentModel.DataAnnotations;

namespace ASPNETCore.Domain.Entities
{
    public class SupportTicket
    {
        [Key] public int Id { get; set; }
        public string SenderId { get; set; }
        public User Sender { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsResolved { get; set; }
        public string? ModeratorResponse { get; set; }
        public string? ResolvedByUserId { get; set; }
        public User? ResolvedByUser { get; set; }
        public DateTime? ResolvedAt { get; set; }
    }
}
