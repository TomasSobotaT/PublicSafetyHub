using System.Text.Json;

namespace PublicSafetyHub.Blazor.Helpers;

public static class ApiErrorHelper
{
    public static string GetMessage(string responseBody, string fallbackMessage)
    {
        return ReadMessage(responseBody) ?? fallbackMessage;
    }

    public static string GetCode(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody) || !responseBody.TrimStart().StartsWith('{'))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            return ReadString(document.RootElement, "code");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ReadMessage(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        var body = responseBody.Trim();

        if (body.StartsWith("error:", StringComparison.Ordinal))
        {
            const string descriptionPrefix = "error_description:";
            var description = body.Split('\n').FirstOrDefault(line => line.StartsWith(descriptionPrefix, StringComparison.Ordinal));
            return description is null ? null : NormalizeMessage(description[descriptionPrefix.Length..]);
        }

        if (!body.StartsWith('{'))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            return ReadValidationErrors(root) ??
                ReadString(root, "error_description") ??
                ReadString(root, "detail") ??
                ReadString(root, "message") ??
                ReadString(root, "title");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ReadValidationErrors(JsonElement root)
    {
        if (!root.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var messages = new List<string>();
        foreach (var field in errors.EnumerateObject())
        {
            if (field.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var error in field.Value.EnumerateArray())
            {
                if (error.ValueKind == JsonValueKind.String && NormalizeMessage(error.GetString()) is { } message)
                {
                    messages.Add(message);
                }
            }
        }

        return messages.Count == 0 ? null : string.Join("\n", messages.Distinct(StringComparer.Ordinal));
    }

    private static string ReadString(JsonElement root, string name)
    {
        return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? NormalizeMessage(value.GetString())
            : null;
    }

    private static string NormalizeMessage(string message)
    {
        return string.IsNullOrWhiteSpace(message) ? null : message.Trim();
    }
}
