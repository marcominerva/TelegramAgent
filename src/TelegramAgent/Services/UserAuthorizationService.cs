using Microsoft.EntityFrameworkCore;
using TelegramAgent.Data;
using TelegramAgent.Data.Entities;

namespace TelegramAgent.Services;

public class UserAuthorizationService(ApplicationDbContext context) : IUserAuthorizationService
{
    public async Task<User?> GetUserByTelegramIdAsync(long telegramUserId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.TelegramId == telegramUserId, cancellationToken);
        return user;
    }
}
