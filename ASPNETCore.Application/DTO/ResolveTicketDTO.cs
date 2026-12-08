using System.ComponentModel.DataAnnotations;

namespace ASPNETCore.Application.DTO
{
    public class ResolveTicketDTO
    {
        [Required]
        public string ModeratorResponse { get; set; }
    }
}