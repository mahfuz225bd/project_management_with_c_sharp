using System.Text.Json;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;

namespace ProjectManagement.Server.Endpoints;

internal static class ListFilterParser
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    public static IReadOnlyList<ListFilterCondition>? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<List<ListFilterCondition>>(json, Options)
                ?? throw new DomainValidationException("Filter criteria must be a JSON array.");
        }
        catch (JsonException exception)
        {
            throw new DomainValidationException($"Filter criteria are invalid: {exception.Message}");
        }
    }
}
