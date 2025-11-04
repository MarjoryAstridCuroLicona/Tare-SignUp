using Microsoft.EntityFrameworkCore;
using UESAN.Ecommerce.CORE.Core.Entities;
using UESAN.Ecommerce.CORE.Core.Interfaces;
using UESAN.Ecommerce.CORE.Infrastructure.Data;
using System.Threading;

namespace UESAN.Ecommerce.CORE.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly StoreDbContext _context;

        public UserRepository(StoreDbContext context)
        {
            _context = context;
        }

        public async Task<User?> SignIn(string email, string password)
        {
            var user = await _context.User
                .Where(u => u.Email == email && u.IsActive == true)
                .FirstOrDefaultAsync();

            if (user == null || string.IsNullOrWhiteSpace(user.Password))
                return null;

            return BCrypt.Net.BCrypt.Verify(password, user.Password) ? user : null;
        }

        public async Task<int> SignUp(User user)
        {
            // Ensure IsActive and normalize Type to single uppercase char to match DB column constraints
            user.IsActive = true;

            if (!string.IsNullOrWhiteSpace(user.Type))
            {
                var trimmed = user.Type.Trim();
                user.Type = trimmed.Length > 0 ? trimmed.Substring(0, 1).ToUpperInvariant() : "U";
            }
            else
            {
                user.Type = "U"; // default to 'U' (User)
            }

            await _context.User.AddAsync(user);

            // Ensure a generous command timeout for SaveChanges and use a cancellation token to detect timeout
            _context.Database.SetCommandTimeout(180); // seconds

            using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            try
            {
                await _context.SaveChangesAsync(cts.Token);
                return user.Id;
            }
            catch (OperationCanceledException oce)
            {
                // Provide clearer exception for timeouts
                throw new TimeoutException("Database save operation timed out.", oce);
            }
        }

        public async Task<User?> GetByEmail(string email)
        {
            return await _context.User
                .Where(u => u.Email == email)
                .FirstOrDefaultAsync();
        }
    }
}
