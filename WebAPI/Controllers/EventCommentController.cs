using ASPNETCore.Application.DTO;
using ASPNETCore.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace WebAPI.Controllers
{
    [ApiController]
    [Route("api/events/{eventId}/comments")]
    public class EventCommentController : ControllerBase
    {
        private readonly EventCommentService _commentService;

        public EventCommentController(EventCommentService commentService)
        {
            _commentService = commentService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<EventCommentDTO>>> GetComments(int eventId)
        {
            try
            {
                var comments = await _commentService.GetCommentsByEventIdAsync(eventId);
                return Ok(comments);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPost]
        [Authorize] 
        public async Task<ActionResult<EventCommentDTO>> AddComment(int eventId, [FromBody] CreateEventCommentDTO dto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            try
            {
                var created = await _commentService.AddCommentAsync(dto, eventId, userId);
                return Ok(created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("/api/comments/user/{userId}")]
        public async Task<ActionResult<IEnumerable<EventCommentDTO>>> GetUserComments(string userId)
        {
            try
            {
                var comments = await _commentService.GetCommentsByUserIdAsync(userId);
                return Ok(comments);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{commentId}")]
        [Authorize]
        public async Task<IActionResult> DeleteComment(int eventId, int commentId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isModerator = User.IsInRole("moderator");

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            try
            {
                await _commentService.DeleteCommentAsync(commentId, userId, isModerator);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}