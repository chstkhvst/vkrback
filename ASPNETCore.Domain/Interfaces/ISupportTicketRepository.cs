using ASPNETCore.Domain.Entities;

namespace ASPNETCore.Domain.Interfaces
{
    public interface ISupportTicketRepository
    {
        Task<SupportTicket?> GetByIdAsync(int id);
        Task<IEnumerable<SupportTicket>> GetAllAsync(bool onlyActive = true, string? search = null);
        Task<IEnumerable<SupportTicket>> GetTicketsByUserIdAsync(string userId);
        Task<IEnumerable<SupportTicket>> GetTicketsByModeratorIdAsync(string moderatorId); 
        Task<SupportTicket> AddAsync(SupportTicket ticket);
        Task UpdateAsync(SupportTicket ticket);
    }
}