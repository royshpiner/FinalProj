namespace Dashop.Api.Data;

internal sealed class DatabaseState
{
    public int Id { get; init; }
    public bool LegacyImported { get; set; }
}
