using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Formatta gli argomenti di una funzione AI in coppie etichetta-valore leggibili per la conferma utente.
/// </summary>
public static class AssistantArgumentFormatter
{
    /// <summary>
    /// Formatta gli argomenti della funzione in coppie (etichetta, valore) leggibili.
    /// </summary>
    /// <param name="function">La funzione AI da cui estrarre le descrizioni dei parametri.</param>
    /// <param name="arguments">Gli argomenti della funzione, oppure null.</param>
    /// <returns>Lista ordinata di coppie etichetta-valore.</returns>
    public static IReadOnlyList<KeyValuePair<string, string>> Format(
        AIFunction function,
        IDictionary<string, object?>? arguments)
    {
        if (arguments is null)
            return [];

        var result = new List<KeyValuePair<string, string>>();
        var schema = function.JsonSchema;

        foreach (var (name, value) in arguments)
        {
            if (value is null)
                continue;

            if (value is string s && string.IsNullOrEmpty(s))
                continue;

            var label = GetLabel(schema, name);
            var formatted = FormatValue(value);

            result.Add(new KeyValuePair<string, string>(label, formatted));
        }

        return result;
    }

    private static string GetLabel(JsonElement schema, string name)
    {
        if (schema.ValueKind == JsonValueKind.Object &&
            schema.TryGetProperty("properties", out var properties) &&
            properties.ValueKind == JsonValueKind.Object &&
            properties.TryGetProperty(name, out var prop) &&
            prop.ValueKind == JsonValueKind.Object &&
            prop.TryGetProperty("description", out var desc) &&
            desc.ValueKind == JsonValueKind.String)
        {
            var raw = desc.GetString()!;
            var cut = raw;
            foreach (var sep in new[] { '.', ';' })
            {
                var idx = cut.IndexOf(sep);
                if (idx >= 0)
                    cut = cut[..idx];
            }
            var parenIdx = cut.IndexOf(" (");
            if (parenIdx >= 0)
                cut = cut[..parenIdx];
            return cut.TrimEnd();
        }

        return name;
    }

    private static string FormatValue(object value)
    {
        if (value is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.String => je.GetString()!,
                JsonValueKind.True => "sì",
                JsonValueKind.False => "no",
                _ => je.GetRawText(),
            };
        }

        if (value is bool b)
            return b ? "sì" : "no";

        if (value is IFormattable f)
            return f.ToString(null, CultureInfo.GetCultureInfo("it-IT"));

        return value.ToString()!;
    }
}
