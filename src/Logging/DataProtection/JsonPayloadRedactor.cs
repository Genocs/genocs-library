using System.Text.Json;
using System.Text.Json.Nodes;
using Genocs.Logging.Configurations;

namespace Genocs.Logging.DataProtection;

/// <summary>
/// Redacts classified property names inside captured JSON payloads.
/// </summary>
internal static class JsonPayloadRedactor
{
    public static string Redact(string payload, DataProtectionOptions options)
    {
        if (!options.Enabled || string.IsNullOrWhiteSpace(payload))
        {
            return payload;
        }

        try
        {
            JsonNode? node = JsonNode.Parse(payload);
            if (node is null)
            {
                return payload;
            }

            RedactNode(node, options);
            return node.ToJsonString();
        }
        catch (JsonException)
        {
            return payload;
        }
    }

    private static void RedactNode(JsonNode node, DataProtectionOptions options)
    {
        if (node is JsonObject jsonObject)
        {
            foreach (KeyValuePair<string, JsonNode?> property in jsonObject.ToList())
            {
                DataProtectionAction action = DataProtectionRedactor.ResolveJsonPropertyAction(property.Key, options);
                if (action != DataProtectionAction.None)
                {
                    object? redacted = DataProtectionRedactor.Apply(ReadJsonValue(property.Value), action, options);
                    jsonObject[property.Key] = JsonValue.Create(Convert.ToString(redacted));
                    continue;
                }

                if (property.Value is not null)
                {
                    RedactNode(property.Value, options);
                }
            }

            return;
        }

        if (node is JsonArray jsonArray)
        {
            foreach (JsonNode? item in jsonArray)
            {
                if (item is not null)
                {
                    RedactNode(item, options);
                }
            }
        }
    }

    private static object? ReadJsonValue(JsonNode? node)
    {
        if (node is JsonValue jsonValue && jsonValue.TryGetValue(out string? text))
        {
            return text;
        }

        return node?.ToJsonString();
    }
}
