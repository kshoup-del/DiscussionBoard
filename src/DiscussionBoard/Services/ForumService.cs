using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DiscussionBoard.Services
{
    public class ForumService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ForumService> _logger;

        public ForumService(ApplicationDbContext context)
            : this(context, NullLogger<ForumService>.Instance)
        {
        }


        public ForumService(ApplicationDbContext context, ILogger<ForumService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<Forum>> GetAllAsync()
        {
            return await _context.Forums
                .Where(forum => !forum.IsDeleted)
                .ToListAsync();
        }


        public async Task<Forum?> GetByIdAsync(int id)
        {
            return await _context.Forums
                .Where(forum => forum.Id == id && !forum.IsDeleted)
                .Include(forum => forum.DiscussionThreads
                    .Where(thread => !thread.IsDeleted))
                .ThenInclude(thread => thread.ApplicationUser)
                .FirstOrDefaultAsync();
        }

        public async Task<Forum> AddAsync(Forum forum)
        {
            try
            {
                await _context.Forums.AddAsync(forum);
                await _context.SaveChangesAsync();

                return forum;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while adding forum");
                throw;
            }
        }
    }
}
