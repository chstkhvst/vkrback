using System.ComponentModel.DataAnnotations;

namespace ASPNETCore.Application.DTO
{
    public class CreateSupportTicketDTO
    {
        [Required]
        [MaxLength]
        public string Message { get; set; }
    }
}