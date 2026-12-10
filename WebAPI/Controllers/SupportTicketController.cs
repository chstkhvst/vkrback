using ASPNETCore.Application.DTO;
using ASPNETCore.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace WebAPI.Controllers
{
    [ApiController]
    [Route("api/support")]
    public class SupportTicketController : ControllerBase
    {
        private readonly SupportTicketService _ticketService;

        public SupportTicketController(SupportTicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [HttpPost("tickets")]
        [Authorize]
        public async Task<ActionResult<SupportTicketDTO>> CreateTicket([FromBody] CreateSupportTicketDTO dto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            try
            {
                var created = await _ticketService.CreateTicketAsync(dto, userId);
                return Ok(created);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("tickets")]
        [Authorize(Roles = "moderator")]
        public async Task<ActionResult<IEnumerable<SupportTicketDTO>>> GetAllTickets(
            [FromQuery] bool onlyActive = true,
            [FromQuery] string? search = null)
        {
            var tickets = await _ticketService.GetAllTicketsAsync(onlyActive, search);
            return Ok(tickets);
        }

        [HttpGet("tickets/{id}")]
        [Authorize(Roles = "moderator")]
        public async Task<ActionResult<SupportTicketDTO>> GetTicketById(int id)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(id);

            if (ticket == null)
                return NotFound(new { message = "Обращение не найдено" });

            return Ok(ticket);
        }

        [HttpGet("tickets/user/{userId}")]
        [Authorize(Roles = "moderator")]
        public async Task<ActionResult<IEnumerable<SupportTicketDTO>>> GetTicketsByUserId(string userId)
        {
            var tickets = await _ticketService.GetTicketsByUserIdAsync(userId);
            return Ok(tickets);
        }

        [HttpGet("tickets/moderator/{userId}")]
        [Authorize(Roles = "moderator")]
        public async Task<ActionResult<IEnumerable<SupportTicketDTO>>> GetTicketsByModeratorId(string userId)
        {
            var tickets = await _ticketService.GetTicketsByModeratorIdAsync(userId);
            return Ok(tickets);
        }

        [HttpPut("tickets/{id}/resolve")]
        [Authorize(Roles = "moderator")]
        public async Task<IActionResult> ResolveTicket(int id, [FromBody] ResolveTicketDTO dto)
        {
            var moderatorId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(moderatorId)) return Unauthorized();

            try
            {
                await _ticketService.ResolveTicketAsync(id, dto, moderatorId);
                return Ok(new { message = "Обращение успешно закрыто" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}