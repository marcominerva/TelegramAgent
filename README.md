# TelegramAgent

TelegramAgent is an ASP.NET Core application built on .NET 11. It receives Telegram messages through a webhook and processes them only for users registered in SQL Server or Azure SQL.

## How it works

At startup, the application applies pending Entity Framework Core migrations. `RegisterTelegramWebhookService` then registers the public webhook URL and secret with Telegram, requesting only `message` updates. It removes the webhook on graceful shutdown.

`POST /api/bot` requires authentication through a custom ASP.NET Core scheme:

1. `TelegramAuthenticationHandler` checks the `X-Telegram-Bot-Api-Secret-Token` header against the configured secret using a constant-time comparison.
2. `UserAuthorizationService` looks up the sender's numeric ID (`message.from.id`) in `Users.TelegramId`. A Telegram username or chat ID is not a substitute for the sender's ID.
3. For a matching user, the handler builds a `ClaimsPrincipal` from the database record and Telegram profile. `TelegramRequestCultureProvider` uses the sender's language code to select the request culture. The default is English.

Authentication and authorization failures return HTTP 200 without processing the message, so Telegram does not retry delivery. **HTTP 200 alone does not mean the sender was authorized.**

## Message handling

`UpdateDeduplicationService` tracks the last accepted update ID in memory per application instance. It skips equal or lower IDs unless five days have passed since the last accepted update.

| Message type | Behavior |
| --- | --- |
| Text | Shows the typing indicator, waits one second, then replies in English with `You said: '<text>'`. |
| Photo | Saves the largest available version to the system temporary directory. |
| Location | Recognized, but no action is implemented yet. |
| Other | Acknowledged without further processing. |

## Configuration

Set both `ConnectionStrings:SqlConnection` and `BotSettings` in `src/TelegramAgent/appsettings.local.json` or through another ASP.NET Core configuration provider:

```json
{
  "ConnectionStrings": {
    "SqlConnection": "<sql-server-or-azure-sql-connection-string>"
  },
  "BotSettings": {
    "BotToken": "<telegram-bot-token>",
    "WebhookUri": "https://<public-host>/api/bot",
    "SecretToken": "<webhook-secret-token>"
  }
}
```

`appsettings.local.json` is optional and loaded with reload-on-change enabled. Do not commit database credentials, bot tokens, or webhook secrets.

- **Database:** The application selects Azure SQL when the connection string contains `windows.net`. Otherwise, it configures SQL Server with compatibility level 170 and connection retries. The database account needs permission to apply migrations.
- **Webhook:** Telegram must be able to reach `WebhookUri` over HTTPS. For local development, use a public HTTPS tunnel that forwards `/api/bot` to the running application.

## Run locally

Install the .NET 11 SDK, configure the database and webhook, then run the following command from the repository root:

```bash
dotnet run --project src/TelegramAgent/TelegramAgent.csproj --launch-profile https
```

### Open the setup guide

Open `https://localhost:7283/` with the `https` profile. Visual Studio opens the landing page automatically. Telegram cannot reach `localhost` directly: set `WebhookUri` to the public HTTPS tunnel URL ending in `/api/bot`.

The page links to the GitHub repository and shows a sample configuration and first-user instructions under **Configuration and local setup**. The page is public and static: keep real settings outside `wwwroot` and test messaging in Telegram.

The page and its styles are in [index.html](src/TelegramAgent/wwwroot/index.html) and [site.css](src/TelegramAgent/wwwroot/css/site.css). Both are served directly from `wwwroot` without a frontend build step.

### Authorize the first user

The initial migration creates an empty `Users` table. The bot does not register senders automatically.

1. After the first startup, add a row to `Users` with the sender's numeric `TelegramId` and an `Email` of up to 120 characters. Both values must be unique. The database generates `Id` automatically.
2. Send `Hello!` to the bot from that Telegram account. You should see `You said: 'Hello!'`. No restart is needed because the application checks the database on each request.
