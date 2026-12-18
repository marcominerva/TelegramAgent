using Microsoft.AspNetCore.Authentication;

namespace TelegramAgent.Authentication;

public class TelegramAuthenticationSchemeOptions : AuthenticationSchemeOptions
{
    public static string DefaultScheme => "Telegram";
}
