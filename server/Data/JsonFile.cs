using System.Text.Json;

namespace Dashop.Api.Data;

internal static class JsonFile
{
    internal static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public static async Task<T> ReadAsync<T>(
        string path, CancellationToken cancellationToken = default) where T : class
    {
        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
            bufferSize: 4096, useAsync: true);

        return await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken)
            ?? throw new InvalidDataException($"{Path.GetFileName(path)} must contain a JSON value.");
    }

    public static async Task<T?> ReadIfExistsAsync<T>(
        string path, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            return await ReadAsync<T>(path, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

}
