using ASPNETCore.Application.DTO;
using ASPNETCore.Domain.Entities;
using ASPNETCore.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace ASPNETCore.Application.Services
{
    public class SupportTicketService
    {
        private readonly ISupportTicketRepository _ticketRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly ILogger<SupportTicketService> _logger;
        private readonly IConfiguration _configuration;

        public SupportTicketService(
            ISupportTicketRepository ticketRepository,
            INotificationRepository notificationRepository,
            ILogger<SupportTicketService> logger,
            IConfiguration configuration)
        {
            _ticketRepository = ticketRepository;
            _notificationRepository = notificationRepository;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<IEnumerable<SupportTicketDTO>> GetAllTicketsAsync(bool onlyActive = true, string? search = null)
        {
            var tickets = await _ticketRepository.GetAllAsync(onlyActive, search);
            return tickets.Select(t => new SupportTicketDTO(t));
        }
        public async Task<SupportTicketDTO?> GetTicketByIdAsync(int id)
        {
            var ticket = await _ticketRepository.GetByIdAsync(id);
            if (ticket == null) return null;

            return new SupportTicketDTO(ticket);
        }
        public async Task<IEnumerable<SupportTicketDTO>> GetTicketsByUserIdAsync(string userId)
        {
            var tickets = await _ticketRepository.GetTicketsByUserIdAsync(userId);
            return tickets.Select(t => new SupportTicketDTO(t));
        }
        public async Task<IEnumerable<SupportTicketDTO>> GetTicketsByModeratorIdAsync(string userId)
        {
            var tickets = await _ticketRepository.GetTicketsByModeratorIdAsync(userId);
            return tickets.Select(t => new SupportTicketDTO(t));
        }
        public async Task<SupportTicketDTO> CreateTicketAsync(CreateSupportTicketDTO dto, string userId)
        {
            if (string.IsNullOrWhiteSpace(dto.Message))
                throw new Exception("Сообщение не может быть пустым");

            try
            {
                var flagged = await IsTextFlaggedAsync(dto.Message);
                if (flagged)
                    throw new Exception("Сообщение содержит неприемлемый контент. Пожалуйста, измените его.");
            }
            catch (Exception ex) when (ex.Message.Contains("неприемлемый контент"))
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AI moderation failed for ticket, skipping");
            }

            var ticket = new SupportTicket
            {
                SenderId = userId,
                Message = dto.Message.Trim(),
                CreatedAt = DateTime.Now,
                IsResolved = false,
            };

            var created = await _ticketRepository.AddAsync(ticket);

            var fullTicket = await _ticketRepository.GetByIdAsync(created.Id);
            return new SupportTicketDTO(fullTicket!);
        }

        public async Task<bool> ResolveTicketAsync(int ticketId, ResolveTicketDTO dto, string moderatorId)
        {
            var ticket = await _ticketRepository.GetByIdAsync(ticketId);
            if (ticket == null)
                throw new KeyNotFoundException("Обращение не найдено");

            if (ticket.IsResolved)
                throw new Exception("Это обращение уже закрыто");

            ticket.IsResolved = true;
            ticket.ModeratorResponse = dto.ModeratorResponse;
            ticket.ResolvedByUserId = moderatorId;
            ticket.ResolvedAt = DateTime.Now;

            await _ticketRepository.UpdateAsync(ticket);

            // уведомление пользователю
            try
            {
                var notification = new Notification
                {
                    RecipientId = ticket.SenderId,
                    Message = $"Ваше обращение в поддержку рассмотрено. Ответ модератора: {dto.ModeratorResponse}",
                    TypeId = 5, 
                    IsRead = false,
                    CreatedAt = DateTime.Now,
                    TicketId = ticket.Id 
                };

                await _notificationRepository.AddAsync(notification);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не удалось отправить уведомление о закрытии тикета");
            }

            return true;
        }

        private async Task<bool> IsTextFlaggedAsync(string textToCheck)
        {
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrEmpty(apiKey)) return false;

            using var http = new HttpClient();
            http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new { model = "omni-moderation-latest", input = textToCheck };
            var resp = await http.PostAsJsonAsync("https://api.openai.com/v1/moderations", payload);

            if (!resp.IsSuccessStatusCode) throw new Exception("OpenAI moderation failed");

            var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
            return json.GetProperty("results")[0].GetProperty("flagged").GetBoolean();
        }
    }
}