using System.ComponentModel.DataAnnotations;

namespace ASPNETCore.Application.DTO
{
    public class CreateEventCommentDTO
    {
        [Required]
        [MaxLength(1000)]
        public string Text { get; set; }
    }
}