using ASPNETCore.Domain.Entities;
using ASPNETCore.Domain.Interfaces;
using ASPNETCore.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ASPNETCore.Infrastructure.Repositories
{
    public class SupportTicketRepository : ISupportTicketRepository
    {
        private readonly ApplicationDbContext _context;

        public SupportTicketRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SupportTicket?> GetByIdAsync(int id)
        {
            return await _context.SupportTickets
                .Include(t => t.Sender)
                .Include(t => t.ResolvedByUser)
                .FirstOrDefaultAsync(t => t.Id == id );
        }

        public async Task<IEnumerable<SupportTicket>> GetAllAsync(bool onlyActive = true, string? search = null)
        {
            var query = _context.SupportTickets
                .Include(t => t.Sender)
                .Include(t => t.ResolvedByUser)
                .AsNoTracking();

            if (onlyActive)
            {
                query = query.Where(t => !t.IsResolved);
            }

            // Поиск по нику отправителя
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(t => t.Sender.UserName.ToLower().Contains(term));
            }

            return await query
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<SupportTicket>> GetTicketsByUserIdAsync(string userId)
        {
            return await _context.SupportTickets
                .Where(t => t.SenderId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .AsNoTracking()
                .ToListAsync();
        }
        public async Task<IEnumerable<SupportTicket>> GetTicketsByModeratorIdAsync(string moderatorId)
        {
            return await _context.SupportTickets
                .Include(t => t.Sender)
                .Where(t => t.ResolvedByUserId == moderatorId)
                .OrderByDescending(t => t.ResolvedAt)
                .AsNoTracking()
                .ToListAsync();
        }
        public async Task<SupportTicket> AddAsync(SupportTicket ticket)
        {
            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();
            return ticket;
        }

        public async Task UpdateAsync(SupportTicket ticket)
        {
            _context.SupportTickets.Update(ticket);
            await _context.SaveChangesAsync();
        }

    }
}