using ASPNETCore.Domain.Entities;

namespace ASPNETCore.Domain.Interfaces
{
    public interface IEventCommentRepository
    {
        Task<EventComment?> GetByIdAsync(int id);
        Task<IEnumerable<EventComment>> GetByEventIdAsync(int eventId);
        Task<EventComment> AddAsync(EventComment comment);
        Task SoftDeleteAsync(int id);
        Task<IEnumerable<EventComment>> GetByUserIdAsync(string userId);
    }
}