using System.Text.Json;

namespace Dashop.Api.Data;

public sealed class JsonUserStore(IWebHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly string _filePath =
        Path.Combine(environment.ContentRootPath, "App_Data", "users.json");

    public async Task<AppUser?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var requestedEmail = email.Trim();

        await using var stream = File.OpenRead(_filePath);
        var users = await JsonSerializer.DeserializeAsync<AppUser[]>(
            stream, JsonOptions, cancellationToken)
            ?? throw new InvalidDataException("users.json must contain a JSON array.");

        return users.SingleOrDefault(user =>
            string.Equals(user.Email, requestedEmail, StringComparison.OrdinalIgnoreCase));
    }
}