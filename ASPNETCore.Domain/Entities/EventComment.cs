using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ASPNETCore.Domain.Entities
{
    public class EventComment
    {
        [Key]
        public int Id { get; set; }
        public string Text { get; set; }
        public DateTime CreatedAt { get; set; }
        public int EventId { get; set; }
        public string UserId { get; set; }
        public virtual VolunteerEvent VolunteerEvent { get; set; }
        public virtual User User { get; set; }

        public bool IsDeleted { get; set; }
    }
}