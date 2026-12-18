using TelegramAgent.Data.Entities;

namespace TelegramAgent.Services;

/// <summary>
/// Determines whether a Telegram user is authorized to interact with the bot.
/// </summary>
public interface IUserAuthorizationService
{
    Task<User?> GetUserByTelegramIdAsync(long telegramUserId, CancellationToken cancellationToken = default);
}
