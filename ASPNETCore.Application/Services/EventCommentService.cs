using ASPNETCore.Application.DTO;
using ASPNETCore.Domain.Entities;
using ASPNETCore.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace ASPNETCore.Application.Services
{
    public class EventCommentService
    {
        private readonly IEventCommentRepository _commentRepository;
        private readonly IEventRepository _eventRepository;
        private readonly ILogger<EventCommentService> _logger;
        private readonly IConfiguration _configuration;

        public EventCommentService(
            IEventCommentRepository commentRepository,
            IEventRepository eventRepository,
            ILogger<EventCommentService> logger,
            IConfiguration configuration)
        {
            _commentRepository = commentRepository;
            _eventRepository = eventRepository;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<IEnumerable<EventCommentDTO>> GetCommentsByEventIdAsync(int eventId)
        {
            var eventExists = await _eventRepository.GetByIdAsync(eventId);
            if (eventExists == null)
                throw new KeyNotFoundException("Мероприятие не найдено");

            var comments = await _commentRepository.GetByEventIdAsync(eventId);
            return comments.Select(c => new EventCommentDTO(c));
        }

        public async Task<EventCommentDTO> AddCommentAsync(CreateEventCommentDTO dto, int eventId, string userId)
        {
            var ev = await _eventRepository.GetByIdAsync(eventId);
            if (ev == null)
                throw new KeyNotFoundException("Мероприятие не найдено");

            if (string.IsNullOrWhiteSpace(dto.Text))
                throw new Exception("Текст комментария не может быть пустым");

            if (dto.Text.Length > 1000)
                throw new Exception("Комментарий слишком длинный (макс. 1000 символов)");

            try
            {
                var flagged = await IsTextFlaggedAsync(dto.Text);
                if (flagged)
                    throw new Exception("Комментарий содержит неприемлемый контент. Пожалуйста, измените его.");
            }
            catch (Exception ex) when (ex.Message.Contains("неприемлемый контент"))
            {
                throw; 
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AI moderation failed for comment, skipping check");
                // Если ии упал разрешаем
            }

            var comment = new EventComment
            {
                Text = dto.Text.Trim(),
                CreatedAt = DateTime.Now, 
                EventId = eventId,
                UserId = userId,
                IsDeleted = false
            };

            var created = await _commentRepository.AddAsync(comment);
            var fullComment = await _commentRepository.GetByIdAsync(created.Id);

            return new EventCommentDTO(fullComment!);
        }
        public async Task<IEnumerable<EventCommentDTO>> GetCommentsByUserIdAsync(string userId)
        {
            var comments = await _commentRepository.GetByUserIdAsync(userId);
            return comments.Select(c => new EventCommentDTO(c));
        }

        public async Task DeleteCommentAsync(int commentId, string userId, bool isModerator)
        {
            var comment = await _commentRepository.GetByIdAsync(commentId);
            if (comment == null)
                throw new KeyNotFoundException("Комментарий не найден");

            // Удалить может либо автор либо модер
            if (comment.UserId != userId && !isModerator)
                throw new UnauthorizedAccessException("Вы не можете удалить этот комментарий");

            await _commentRepository.SoftDeleteAsync(commentId);
        }
        private async Task<bool> IsTextFlaggedAsync(string textToCheck)
        {
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrEmpty(apiKey))
            {
                _logger.LogWarning("OpenAI API key not configured, skipping moderation");
                return false;
            }

            using var http = new HttpClient();
            http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model = "omni-moderation-latest",
                input = textToCheck
            };

            var resp = await http.PostAsJsonAsync("https://api.openai.com/v1/moderations", payload);

            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                throw new Exception($"OpenAI moderation failed: {resp.StatusCode} {body}");
            }

            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
            return json.GetProperty("results")[0].GetProperty("flagged").GetBoolean();
        }
    }
}