using System.Text.Json;

namespace Dashop.Api.Data;

internal static class JsonArrayFile
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static async Task<T[]> ReadAsync<T>(
        string path, CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
            bufferSize: 4096, useAsync: true);

        return await JsonSerializer.DeserializeAsync<T[]>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidDataException($"{Path.GetFileName(path)} must contain a JSON array.");
    }

    public static async Task<T[]> ReadIfExistsAsync<T>(
        string path, CancellationToken cancellationToken = default)
    {
        try
        {
            return await ReadAsync<T>(path, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return [];
        }
    }

    public static async Task WriteAsync<T>(
        string path, T[] values, CancellationToken cancellationToken = default)
    {
        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = new FileStream(
                tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, values, JsonOptions, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
