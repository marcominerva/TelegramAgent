using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using TelegramAgent.Authentication;
using TelegramAgent.Data;
using TelegramAgent.Localization;
using TelegramAgent.Services;
using TelegramAgent.Settings;
using TinyHelpers.AspNetCore.Extensions;
using TinyHelpers.AspNetCore.Middlewares;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

// Add services to the container.
builder.Services.AddSingleton(TimeProvider.System);

var botSettings = builder.Services.ConfigureAndGet<BotSettings>(builder.Configuration, nameof(BotSettings))!;

var connectionString = builder.Configuration.GetConnectionString("SqlConnection")!;
if (connectionString.Contains("windows.net"))
{
    builder.Services.AddAzureSql<ApplicationDbContext>(connectionString);
}
else
{
    builder.Services.AddSqlServer<ApplicationDbContext>(connectionString, options =>
    {
        options.UseCompatibilityLevel(170);
        options.EnableRetryOnFailure();
    });
}

builder.Services.AddAuthentication().AddScheme<TelegramAuthenticationSchemeOptions, TelegramAuthenticationHandler>(TelegramAuthenticationSchemeOptions.DefaultScheme, null);

builder.Services.AddAuthorizationBuilder().AddPolicy(TelegramAuthenticationSchemeOptions.DefaultScheme, policy =>
{
    policy.AddAuthenticationSchemes(TelegramAuthenticationSchemeOptions.DefaultScheme);
    policy.RequireAuthenticatedUser();
});

builder.Services.AddHttpClient("telegram_bot_client")
    .AddTypedClient<ITelegramBotClient>((httpClient, _) =>
    {
        var options = new TelegramBotClientOptions(botSettings.BotToken);
        return new TelegramBotClient(options, httpClient);
    });

builder.Services.AddHostedService<RegisterTelegramWebhookService>();

builder.Services.AddSingleton<UpdateDeduplicationService>();
builder.Services.AddScoped<IUserAuthorizationService, UserAuthorizationService>();

builder.Services.AddRequestLocalization(options =>
{
    var supportedCultures = CultureInfo.GetCultures(CultureTypes.NeutralCultures);
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.DefaultRequestCulture = new("en");

    options.AddInitialRequestCultureProvider(new TelegramRequestCultureProvider());
});

builder.Services.AddDefaultProblemDetails();
builder.Services.AddDefaultExceptionHandler();

builder.Services.AddOpenApi();

var app = builder.Build();
await ConfigureDatabaseAsync(app.Services);

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapSwaggerUI(setupAction: options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", app.Environment.ApplicationName);
});

app.UseRouting();
app.UseRequestRewind();

app.UseAuthentication();
app.UseAuthorization();

app.UseRequestLocalization();

app.MapPost("/api/bot", OnUpdate)
    .RequireAuthorization(policyNames: TelegramAuthenticationSchemeOptions.DefaultScheme)
    .ExcludeFromDescription();

app.Run();

static async Task<Ok> OnUpdate(Update update, ClaimsPrincipal user, ITelegramBotClient botClient, UpdateDeduplicationService deduplicationService, CancellationToken cancellationToken)
{
    if (deduplicationService.IsDuplicate(update.Id))
    {
        return TypedResults.Ok();
    }

    if (update.Message is not Message message)
    {
        return TypedResults.Ok();
    }

    if (message.Type == MessageType.Text)
    {
        await botClient.SendChatAction(message.Chat.Id, ChatAction.Typing, cancellationToken: cancellationToken);

        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);

        await botClient.SendMessage(message.Chat.Id, $"You said: '{message.Text}'",
            /* replyParameters: update.Message.Id, */
            cancellationToken: cancellationToken);
    }
    else if (message.Type == MessageType.Photo)
    {
        await using var ms = new MemoryStream();
        var tgFile = await botClient.GetInfoAndDownloadFile(message.Photo!.Last().FileId, ms, cancellationToken: cancellationToken);

        var fileName = Path.GetFileName(tgFile.FilePath)!;
        await File.WriteAllBytesAsync(Path.Combine(Path.GetTempPath(), fileName), ms.ToArray(), cancellationToken);
    }
    else if (message.Type == MessageType.Location)
    {

    }

    return TypedResults.Ok();
}

static async Task ConfigureDatabaseAsync(IServiceProvider serviceProvider)
{
    await using var scope = serviceProvider.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.MigrateAsync();
}