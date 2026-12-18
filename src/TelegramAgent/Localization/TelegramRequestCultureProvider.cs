using System.Security.Claims;
using Microsoft.AspNetCore.Localization;

namespace TelegramAgent.Localization;

/// <summary>
/// Determines the culture information for a request based on the locale of the Telegram user.
/// </summary>
public class TelegramRequestCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var locale = httpContext.User.FindFirstValue(ClaimTypes.Locality);

        if (string.IsNullOrWhiteSpace(locale))
        {
            return NullProviderCultureResult;
        }

        var providerResultCulture = new ProviderCultureResult(locale);
        return Task.FromResult<ProviderCultureResult?>(providerResultCulture);
    }
}
