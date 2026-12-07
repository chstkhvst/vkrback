using ASPNETCore.Domain.Entities;
using ASPNETCore.Domain.Interfaces;
using ASPNETCore.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ASPNETCore.Infrastructure.Repositories
{
    public class EventCommentRepository : IEventCommentRepository
    {
        private readonly ApplicationDbContext _context;

        public EventCommentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<EventComment?> GetByIdAsync(int id)
        {
            return await _context.EventComments
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
        }

        public async Task<IEnumerable<EventComment>> GetByEventIdAsync(int eventId)
        {
            return await _context.EventComments
                .Include(c => c.User)
                    .ThenInclude(u => u.VolunteerProfile)
                .Include(c => c.User)
                    .ThenInclude(u => u.OrganizerProfile)
                .Where(c => c.EventId == eventId && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt) 
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<EventComment> AddAsync(EventComment comment)
        {
            _context.EventComments.Add(comment);
            await _context.SaveChangesAsync();
            return comment;
        }
        public async Task<IEnumerable<EventComment>> GetByUserIdAsync(string userId)
        {
            return await _context.EventComments
                .Include(c => c.VolunteerEvent) 
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var comment = await _context.EventComments
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (comment != null)
            {
                comment.IsDeleted = true;
                await _context.SaveChangesAsync();
            }
        }

    }
}