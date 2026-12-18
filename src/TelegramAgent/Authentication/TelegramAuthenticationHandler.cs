using System.Runtime.InteropServices;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Telegram.Bot.Types;
using TelegramAgent.Extensions;
using TelegramAgent.Services;
using TelegramAgent.Settings;

namespace TelegramAgent.Authentication;

public class TelegramAuthenticationHandler(IOptions<BotSettings> botSettingsOptions, IOptionsMonitor<TelegramAuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory, UrlEncoder urlEncoder, IUserAuthorizationService userAuthorizationService) : AuthenticationHandler<TelegramAuthenticationSchemeOptions>(options, loggerFactory, urlEncoder)
{
    private const string TelegramSecretTokenHeaderName = "X-Telegram-Bot-Api-Secret-Token";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var request = Context.Request;

        // Check for "X-Telegram-Bot-Api-Secret-Token" (https://core.telegram.org/bots/api#setwebhook).
        var isSecretTokenProvided = request.Headers.TryGetValue(TelegramSecretTokenHeaderName, out var headerSecretToken);
        if (!isSecretTokenProvided)
        {
            return AuthenticateResult.NoResult();
        }

        if (!CryptographicOperations.FixedTimeEquals(MemoryMarshal.AsBytes(headerSecretToken.ToString().AsSpan()), MemoryMarshal.AsBytes(botSettingsOptions.Value.SecretToken.AsSpan())))
        {
            return AuthenticateResult.Fail("Invalid secret token.");
        }

        if (!request.HasJsonContentType())
        {
            return AuthenticateResult.NoResult();
        }

        var body = await request.ReadAsJsonAsync<Update>();

        var telegramUser = body?.Message?.From;
        var userId = telegramUser?.Id;

        if (userId is null)
        {
            return AuthenticateResult.NoResult();
        }

        var dbUser = await userAuthorizationService.GetUserByTelegramIdAsync(userId.Value, Context.RequestAborted);
        if (dbUser is null)
        {
            return AuthenticateResult.Fail("Unauthorized user.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, dbUser.Id.ToString()),
            new(ClaimTypes.PrimarySid, telegramUser!.Id.ToString()),
            new(ClaimsIdentity.DefaultNameClaimType, telegramUser.Username?? dbUser.Email),
            new(ClaimTypes.GivenName, telegramUser.FirstName),
            new(ClaimTypes.Surname, telegramUser.LastName ?? string.Empty),
            new(ClaimTypes.Email, dbUser.Email),
            new(ClaimTypes.Locality, telegramUser.LanguageCode ?? "en")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    // Telegram retries every non-2xx response, so authentication/authorization failures must be acknowledged with 200.
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        return Task.CompletedTask;
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status200OK;
        return Task.CompletedTask;
    }
}
