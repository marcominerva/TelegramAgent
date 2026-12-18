namespace TelegramAgent.Data.Entities;

public class User
{
    public Guid Id { get; set; }

    public long TelegramId { get; set; }

    public required string Email { get; set; }
}
