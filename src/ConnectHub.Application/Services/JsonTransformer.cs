using System.Text.Json;
using System.Text.Json.Nodes;

namespace ConnectHub.Application.Services;

/// <summary>
/// Applies a simple field-map transform. The transform spec is a JSON object whose
/// values are either literal values or "$.path.to.source" JSONPath-ish strings.
/// Extend this with a real engine (JSONata/JMESPath) when the need arises.
/// </summary>
public static class JsonTransformer
{
    public static string Apply(string? sourceJson, string? transformJson)
    {
        if (string.IsNullOrWhiteSpace(transformJson))
            return sourceJson ?? string.Empty;

        var source = string.IsNullOrWhiteSpace(sourceJson)
            ? new JsonObject()
            : JsonNode.Parse(sourceJson) ?? new JsonObject();

        var spec = JsonNode.Parse(transformJson) as JsonObject
                   ?? throw new InvalidOperationException("Transform must be a JSON object.");

        var result = new JsonObject();
        foreach (var (key, node) in spec)
            result[key] = Resolve(source, node);
        return result.ToJsonString();
    }

    private static JsonNode? Resolve(JsonNode source, JsonNode? node)
    {
        if (node is JsonValue v && v.TryGetValue(out string? s) && s is not null && s.StartsWith("$."))
            return ReadPath(source, s[2..]);
        return node?.DeepClone();
    }

    private static JsonNode? ReadPath(JsonNode root, string path)
    {
        JsonNode? cur = root;
        foreach (var segment in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (cur is JsonObject obj && obj.TryGetPropertyValue(segment, out var child))
                cur = child;
            else return null;
        }
        return cur?.DeepClone();
    }
}
