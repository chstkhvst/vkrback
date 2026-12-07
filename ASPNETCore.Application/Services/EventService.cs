using ASPNETCore.Application.DTO;
using ASPNETCore.Application.Model;
using ASPNETCore.Domain.Entities;
using ASPNETCore.Domain.Interfaces;
using ASPNETCore.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;

namespace ASPNETCore.Application.Services
{
    public class EventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IAttendanceRepositiory _attRepository;
        private readonly ILogger<EventService> _logger;
        private readonly IConfiguration _configuration;

        public EventService(IEventRepository eventRepository, IAttendanceRepositiory attRepository, ILogger<EventService> logger, IConfiguration configuration)
        {
            _eventRepository = eventRepository;
            _attRepository = attRepository;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<IEnumerable<VolunteerEventDTO>> GetAllAsync()
        {
            var events = await _eventRepository.GetAllAsync();
            return events.Select(e => new VolunteerEventDTO(e));
        }

        public async Task<VolunteerEventDTO?> GetByIdAsync(int id)
        {
            var ev = await _eventRepository.GetByIdAsync(id);

            if (ev == null)
            {
                _logger.LogWarning($"Event with id {id} not found.");
                return null;
            }

            return new VolunteerEventDTO(ev);
        }

        public async Task<IEnumerable<VolunteerEventDTO>> GetFilteredAsync(
            int? catId,
            int? cityId,
            string? keyWords,
            DateTime? dateTime)
        {
            var events = await _eventRepository.GetFilteredAsync(catId, cityId, keyWords, dateTime);
            return events.Select(e => new VolunteerEventDTO(e));
        }
        // все ивенты созданные организаторами для просмотра модерами
        public async Task<PaginatedResponse<VolunteerEventDTO>> GetPagedOrgAsync(
            int pageNumber,
            int pageSize,
            int? catId,
            int? cityId,
            string? keyWords,
            DateTime? dateTime, 
            int? statusId)
        {
            var result = await _eventRepository.GetPagedOrgAsync(pageNumber, pageSize, catId, cityId, keyWords, dateTime, statusId);

            return new PaginatedResponse<VolunteerEventDTO>
            {
                Items = result.Items.Select(e => new VolunteerEventDTO(e)).ToList(),
                TotalCount = result.TotalCount,
                PageSize = result.PageSize,
                CurrentPage = result.CurrentPage,
                TotalPages = result.TotalPages
            };
        }
        // для получения модером всех ивентов созданных волонтерами
        public async Task<PaginatedResponse<VolunteerEventDTO>> GetPagedCommunityEventsAsync(
            int pageNumber,
            int pageSize,
            int? catId,
            int? cityId,
            string? keyWords,
            DateTime? dateTime,
            int? statusId)
        {
            var result = await _eventRepository.GetPagedCommunityEventsAsync(pageNumber, pageSize, catId, cityId, keyWords, dateTime, statusId);

            return new PaginatedResponse<VolunteerEventDTO>
            {
                Items = result.Items.Select(e => new VolunteerEventDTO(e)).ToList(),
                TotalCount = result.TotalCount,
                PageSize = result.PageSize,
                CurrentPage = result.CurrentPage,
                TotalPages = result.TotalPages
            };
        }
        private async Task UpdateCompletedEventsAsync()
        {
            var now = DateTime.UtcNow.ToLocalTime();

            var eventsToUpdate = await _eventRepository.GetAllAsync();

            foreach (var e in eventsToUpdate)
            {
                if (e.EventDateTime.HasValue &&
                    e.EventDateTime.Value < now &&
                    e.EventStatusId != 5 && e.EventStatusId != 3 && e.EventStatusId != 4)
                {
                    e.EventStatusId = 5;
                    await _eventRepository.UpdateAsync(e);
                }
            }
        }
        // все ивенты созданные огранизаторами для просмотра в роли волонтера и организатора
        public async Task<PaginatedResponse<VolunteerEventDTO>> GetPagedOrgForUserAsync(
            string userId,
            int pageNumber,
            int pageSize,
            int? catId,
            int? cityId,
            string? keyWords,
            DateTime? dateTime)
        {
            await UpdateCompletedEventsAsync();

            var result = await _eventRepository.GetPagedOrgForUserAsync(
                userId,
                pageNumber,
                pageSize,
                catId,
                cityId,
                keyWords,
                dateTime
            );

            return new PaginatedResponse<VolunteerEventDTO>
            {
                Items = result.Items.Select(e => new VolunteerEventDTO(e)).ToList(),
                TotalCount = result.TotalCount,
                PageSize = result.PageSize,
                CurrentPage = result.CurrentPage,
                TotalPages = result.TotalPages
            };
        }
        // созданные волонтерами ивенты для отображения юзерам 
        public async Task<PaginatedResponse<VolunteerEventDTO>> GetPagedCommunityEventsForUserAsync(
            string userId,
            int pageNumber,
            int pageSize,
            int? catId,
            int? cityId,
            string? keyWords,
            DateTime? dateTime)
        {
            await UpdateCompletedEventsAsync();

            var result = await _eventRepository.GetPagedCommunityEventsForUserAsync(
                userId,
                pageNumber,
                pageSize,
                catId,
                cityId,
                keyWords,
                dateTime
            );

            return new PaginatedResponse<VolunteerEventDTO>
            {
                Items = result.Items.Select(e => new VolunteerEventDTO(e)).ToList(),
                TotalCount = result.TotalCount,
                PageSize = result.PageSize,
                CurrentPage = result.CurrentPage,
                TotalPages = result.TotalPages
            };
        }
        public async Task<IEnumerable<VolunteerEventDTO>> GetEventsByUserIdAsync(string userId)
        {
            var entities = await _eventRepository.GetEventsByUserIdAsync(userId);

            return entities
                .Select(a => new VolunteerEventDTO(a!));
        }
        private async Task<bool> IsContentFlaggedAsync(byte[]? imageBytes, string? fileName, string textToCheck)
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

            var inputList = new List<object>();

            if (!string.IsNullOrWhiteSpace(textToCheck))
                inputList.Add(new { type = "text", text = textToCheck });

            if (imageBytes != null && fileName != null)
            {
                var ext = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
                if (ext == "jpg") ext = "jpeg";
                var imageUrl = $"data:image/{ext};base64,{Convert.ToBase64String(imageBytes)}";
                inputList.Add(new { type = "image_url", image_url = new { url = imageUrl } });
            }

            if (inputList.Count == 0) return false;

            var payload = new
            {
                model = "omni-moderation-latest",
                input = inputList
            };

            var resp = await http.PostAsJsonAsync("https://api.openai.com/v1/moderations", payload);

            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                throw new Exception($"OpenAI moderation failed: {resp.StatusCode} {body}");
            }

            var json = await resp.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
            return json.GetProperty("results")[0].GetProperty("flagged").GetBoolean();
        }
        public async Task<VolunteerEventDTO> AddAsync(CreateVolunteerEventDTO dto, string userId, IWebHostEnvironment env)
        {
            // Название
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new Exception("Название обязательно для заполнения");

            var trimmedName = dto.Name.Trim();

            if (trimmedName.Length < 3)
                throw new Exception("Название должно содержать минимум 3 символа");

            if (trimmedName.Length > 100)
                throw new Exception("Название не должно превышать 100 символов");

            // Описание
            if (!string.IsNullOrEmpty(dto.Description) && dto.Description.Length > 1000)
                throw new Exception("Описание не должно превышать 1000 символов");

            // Категория
            if (dto.EventCategoryId <= 0 || dto.EventCategoryId >7)
                throw new Exception("Некорректная категория");

            // Город
            if (dto.CityId <= 0)
                throw new Exception("Выберите город");

            // Адрес
            if (string.IsNullOrWhiteSpace(dto.Address))
                throw new Exception("Адрес обязателен");

            // Координаты
            if (string.IsNullOrWhiteSpace(dto.Lat) ||
                string.IsNullOrWhiteSpace(dto.Lng))
            {
                throw new Exception("Необходимо указать координаты");
            }

            if (!double.TryParse(dto.Lat, NumberStyles.Any, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(dto.Lng, NumberStyles.Any, CultureInfo.InvariantCulture, out var lng))
            {
                throw new Exception("Некорректные координаты");
            }

            // Проверка РФ (примерные границы)
            if (lat < 41 || lat > 82 || lng < 19 || lng > 191)
                throw new Exception("Location must be within Russia");

            // Дата мероприятия
            if (dto.EventDateTime == null)
                throw new Exception("Дата и время обязательны");

            var eventDate = dto.EventDateTime.Value;

            if (eventDate.Date < DateTime.Now.Date)
                throw new Exception("Дата мероприятия не может быть раньше сегодняшнего дня");

            // Лимит участников
            if (dto.ParticipantsLimit < 1 || dto.ParticipantsLimit > 200)
                throw new Exception("Лимит участников должен быть от 1 до 200");

            // Баллы
            if (dto.EventPoints != 0)
            {
                if (dto.EventPoints < 10 || dto.EventPoints > 100)
                    throw new Exception("Количество баллов должно быть от 10 до 100");
            }

            //// Изображение
            //if (dto.Image != null && dto.Image.Length > 0)
            //{
            //    // Размер <= 5 МБ
            //    if (dto.Image.Length > 5 * 1024 * 1024)
            //        throw new Exception("Размер изображения не должен превышать 5MB");

            //    var allowedExtensions = new[]
            //    {
            //        ".jpg",
            //        ".jpeg",
            //        ".png",
            //        ".webp",
            //        ".bmp"
            //    };

            //    var extension = Path.GetExtension(dto.Image.FileName).ToLowerInvariant();

            //    if (!allowedExtensions.Contains(extension))
            //        throw new Exception("Недопустимый формат изображения");

            //    if (dto.Image.ContentType == null ||
            //        !dto.Image.ContentType.StartsWith("image/"))
            //    {
            //        throw new Exception("Файл не является изображением");
            //    }
            //}
            byte[]? imageBytes = null;

            if (dto.Image != null && dto.Image.Length > 0)
            {
                // Размер <= 5 МБ
                if (dto.Image.Length > 5 * 1024 * 1024)
                    throw new Exception("Размер изображения не должен превышать 5MB");

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp" };
                var extension = Path.GetExtension(dto.Image.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                    throw new Exception("Недопустимый формат изображения");

                if (dto.Image.ContentType == null || !dto.Image.ContentType.StartsWith("image/"))
                    throw new Exception("Файл не является изображением");

                // читаем один раз в память
                using (var ms = new MemoryStream())
                {
                    await dto.Image.CopyToAsync(ms);
                    imageBytes = ms.ToArray();
                }

            }
            // AI-проверка (fail-open: при ошибке пропускаем)
            try
            {
                var textToCheck = $"{trimmedName} {dto.Description}";
                var flagged = await IsContentFlaggedAsync(
                    imageBytes,
                    dto.Image?.FileName,
                    textToCheck);

                if (flagged)
                    throw new Exception("Текст или изображение содержит неприемлемый контент. Пожалуйста, измените и попробуйте снова.");
            }
            catch (Exception ex) when (ex.Message.Contains("неприемлемый контент"))
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AI moderation failed, skipping check");
            }

            var entity = new VolunteerEvent
            {
                Name = trimmedName,
                Description = dto.Description,
                Lat = lat,
                Lng = lng,
                Address = dto.Address.Trim(),
                EventDateTime = dto.EventDateTime?.ToLocalTime(),
                EventPoints = dto.EventPoints,
                ParticipantsLimit = dto.ParticipantsLimit,
                EventCategoryId = dto.EventCategoryId,
                EventStatusId = 1, // на модерации
                CityId = dto.CityId,
                UserId = userId,
                ModeratedByUserId = null,
                IsDeleted = false
            };

            // изображение
            if (imageBytes != null && dto.Image != null)
            {
                var uploadsFolder = env.WebRootPath;
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(dto.Image.FileName)}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await stream.WriteAsync(imageBytes, 0, imageBytes.Length);
                }

                entity.ImagePath = $"/{uniqueFileName}";
            }

            var created = await _eventRepository.AddAsync(entity);

            return new VolunteerEventDTO(created);
        }

        public async Task<VolunteerEventDTO> UpdateByModeratorAsync(VolunteerEventDTO dto)
        {
            var entity = new VolunteerEvent
            {
                Id = dto.Id,
                Name = dto.Name,
                Description = dto.Description,
                Lat = dto.Lat,
                Lng = dto.Lng,
                Address = dto.Address,
                EventDateTime = dto.EventDateTime?.ToLocalTime(),
                EventPoints = dto.EventPoints,
                ParticipantsLimit = dto.ParticipantsLimit,
                ImagePath = dto.ImagePath,
                EventCategoryId = dto.EventCategoryId,
                EventStatusId = dto.EventStatusId,
                CityId = dto.CityId,
                UserId = dto.UserId,
                ModeratedByUserId = dto.ModeratedByUserId,
                IsDeleted = dto.IsDeleted
            };

            try
            {
                var updated = await _eventRepository.UpdateAsync(entity);
                return new VolunteerEventDTO(updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating event {dto.Id} by moderator");
                throw;
            }
        }
        private double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double EarthRadius = 6371;

            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return EarthRadius * c;
        }
        public async Task<VolunteerEventDTO> UpdateByOrganizerAsync(UpdateEventDTO dto, string userId)
        {
            var existing = await _eventRepository.GetByIdAsync(dto.Id);

            if (existing == null)
                throw new KeyNotFoundException($"Event {dto.Id} not found");    

            if (existing.UserId != userId)
                throw new UnauthorizedAccessException();

            if (dto.EventStatusId.HasValue && dto.EventStatusId.Value != existing.EventStatusId)
                existing.EventStatusId = dto.EventStatusId.Value;

            if (dto.Description != null)
                existing.Description = dto.Description;

            if (dto.EventDateTime.HasValue)
                existing.EventDateTime = dto.EventDateTime.Value.ToLocalTime();

            //if (dto.Lat.HasValue)
            //    existing.Lat = dto.Lat;

            //if (dto.Lng.HasValue)
            //    existing.Lng = dto.Lng;
            if (dto.Lat.HasValue && dto.Lng.HasValue && existing.Lat.HasValue && existing.Lng.HasValue)
            {
                const double maxDistanceKm = 15;
                var distance = CalculateDistance(
                    existing.Lat.Value, existing.Lng.Value, dto.Lat.Value, dto.Lng.Value);

                if (distance > maxDistanceKm)
                {
                    throw new Exception(
                        $"Cannot move event" 
                    );
                }
                existing.Lat = dto.Lat.Value;
                existing.Lng = dto.Lng.Value;
            }

            if (dto.Address != null)
                existing.Address = dto.Address;

            if (dto.ParticipantsLimit.HasValue)
            {
                var currParticipants = await _attRepository.CountParticipantsAsync(dto.Id);
                if (currParticipants > dto.ParticipantsLimit.Value)
                    throw new Exception("Number of participants exceeds the limit");
                existing.ParticipantsLimit = dto.ParticipantsLimit.Value;
            }

            try
            {
                var updated = await _eventRepository.UpdateAsync(existing);
                return new VolunteerEventDTO(updated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating event {dto.Id} by organizer");
                throw;
            }
        }
        public async Task<List<GeocodeResult>> Geocode(string query)
        {
            var url = $"https://nominatim.openstreetmap.org/search?format=json&q={query}";

            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("vkr-localhost-volunteer");

            var result = await httpClient.GetFromJsonAsync<List<GeocodeResult>>(url);
            return result;
        }
        public async Task<GeocodeResult> ReverseGeocode(double lat, double lon)
        {
            var url = $"https://nominatim.openstreetmap.org/reverse?format=json&addressdetails=1&lat={lat.ToString(CultureInfo.InvariantCulture)}&lon={lon.ToString(CultureInfo.InvariantCulture)}";
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("vkr-localhost-volunteer");

            var result = await httpClient.GetFromJsonAsync<GeocodeResult>(url);
            if (result?.address?.country_code != "ru")
            {
                throw new Exception("Location must be within Russia");
            }
            return result;
        }
        public async Task DeleteAsync(int id)
        {
            try
            {
                await _eventRepository.DeleteAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting event {id}");
                throw;
            }
        }

        public async Task SoftDeleteAsync(int id)
        {
            try
            {
                await _eventRepository.SoftDeleteAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error soft deleting event {id}");
                throw;
            }
        }
    }
}