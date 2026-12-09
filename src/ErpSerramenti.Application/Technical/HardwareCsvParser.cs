using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Risultato del parsing di un file CSV ferramenta.
/// </summary>
/// <param name="Items">Voci hardware correttamente parseate.</param>
/// <param name="Errors">Elenco degli errori riscontrati durante il parsing.</param>
/// <param name="UnknownOpeningNames">Nomi di tipologia non riconosciuti nel programma.</param>
public sealed record HardwareCsvResult(
    IReadOnlyList<HardwareSheetItem> Items,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> UnknownOpeningNames);

/// <summary>
/// Parser per importare schede ferramenta da file CSV esportati da fornitori.
/// </summary>
public static class HardwareCsvParser
{

    private static readonly Dictionary<string, string> ColumnMap = new(StringComparer.Ordinal)
    {
        ["tipologia"] = "tipologia",
        ["apertura"] = "tipologia",
        ["anta"] = "anta",
        ["codice"] = "codice",
        ["codicearticolo"] = "codice",
        ["articolo"] = "codice",
        ["descrizione"] = "descrizione",
        ["lato"] = "lato",
        ["riferimento"] = "riferimento",
        ["posizione"] = "posizione",
        ["posizionemm"] = "posizione",
        ["lunghezza1"] = "lunghezza1",
        ["lunghezza2"] = "lunghezza2",
        ["sede"] = "sede",
        ["lavorazione"] = "lavorazione",
        ["sequenza"] = "sequenza",
        ["forivite"] = "forivite",
        ["fori"] = "forivite",
        ["altezzamaniglia"] = "altezzamaniglia",
        ["rasabilita1"] = "rasabilita1",
        ["rasabilitalato1"] = "rasabilita1",
        ["rasabilita2"] = "rasabilita2",
        ["rasabilitalato2"] = "rasabilita2",
        ["nottolini"] = "nottolini",
        ["posizioninottolini"] = "nottolini",
        ["costo"] = "costo",
        ["prezzo"] = "costo",
    };

    private static readonly (string Canonical, string DisplayName)[] RequiredColumns =
    [
        ("tipologia", "Tipologia"),
        ("codice", "Codice"),
        ("lato", "Lato"),
        ("riferimento", "Riferimento"),
        ("posizione", "Posizione"),
        ("sede", "Sede"),
    ];

    private static readonly Dictionary<string, HardwarePlacement> PlacementMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["maniglia"] = HardwarePlacement.Handle,
            ["cerniere"] = HardwarePlacement.Hinges,
            ["cerniera"] = HardwarePlacement.Hinges,
            ["sopra"] = HardwarePlacement.Top,
            ["sotto"] = HardwarePlacement.Bottom,
            ["destra"] = HardwarePlacement.Right,
            ["dx"] = HardwarePlacement.Right,
            ["sinistra"] = HardwarePlacement.Left,
            ["sx"] = HardwarePlacement.Left,
        };

    private static readonly Dictionary<string, HardwareSeat> SeatMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["anta"] = HardwareSeat.Sash,
            ["telaio"] = HardwareSeat.Frame,
        };

    /// <summary>
    /// Analizza il contenuto di un file CSV ferramenta e restituisce le voci hardware parseate.
    /// </summary>
    /// <param name="text">Contenuto testuale del file CSV.</param>
    /// <param name="openingTypeIdsByName">Mappa nome tipologia → id (case-insensitive).</param>
    /// <returns>Risultato del parsing con voci, errori e nomi sconosciuti.</returns>
    public static HardwareCsvResult Parse(
        string text,
        IReadOnlyDictionary<string, int> openingTypeIdsByName)
    {
        var errors = new List<string>();
        var unknownNames = new List<string>();
        var unknownNameSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<HardwareSheetItem>();

        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add("Il file è vuoto.");
            return new HardwareCsvResult(items, errors, unknownNames);
        }

        // Rimuovi BOM iniziale
        if (text[0] == '\uFEFF')
            text = text[1..];

        var rawLines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        // Trova la prima riga non vuota (intestazione)
        int headerLineIndex = -1;
        for (int i = 0; i < rawLines.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(rawLines[i]))
            {
                headerLineIndex = i;
                break;
            }
        }

        if (headerLineIndex < 0)
        {
            errors.Add("Il file è vuoto.");
            return new HardwareCsvResult(items, errors, unknownNames);
        }

        // Determina il separatore
        char separator = rawLines[headerLineIndex].Contains('\t') ? '\t' : ';';

        // Parsa l'intestazione
        var headerFields = ParseCsvLine(rawLines[headerLineIndex], separator);
        var normalizedHeaders = new string[headerFields.Length];
        for (int i = 0; i < headerFields.Length; i++)
        {
            normalizedHeaders[i] = NormalizeColumnName(headerFields[i]);
        }

        // Mappa nome canonico → indice colonna
        var columnIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < normalizedHeaders.Length; i++)
        {
            if (ColumnMap.TryGetValue(normalizedHeaders[i], out var canonical) &&
                !columnIndex.ContainsKey(canonical))
            {
                columnIndex[canonical] = i;
            }
        }

        // Verifica colonne obbligatorie
        var missingColumns = new List<string>();
        foreach (var (canonical, displayName) in RequiredColumns)
        {
            if (!columnIndex.ContainsKey(canonical))
            {
                missingColumns.Add(displayName);
            }
        }

        if (missingColumns.Count > 0)
        {
            foreach (var name in missingColumns)
            {
                errors.Add($"Colonna mancante nel file: {name}.");
            }
            return new HardwareCsvResult(items, errors, unknownNames);
        }

        // Helper per leggere un campo dalla riga
        string GetField(string[] fields, string canonical)
        {
            if (columnIndex.TryGetValue(canonical, out int idx) && idx < fields.Length)
                return fields[idx].Trim();
            return string.Empty;
        }

        // Parsa le righe dati
        int dataRowNumber = 0;
        for (int i = headerLineIndex + 1; i < rawLines.Length; i++)
        {
            var line = rawLines[i];
            if (IsBlankLine(line, separator))
                continue;

            dataRowNumber++;
            int fileLineNumber = i + 1; // 1-based nel file

            var fields = ParseCsvLine(line, separator);
            // Padding se la riga ha meno campi dell'intestazione
            if (fields.Length < headerFields.Length)
            {
                var padded = new string[headerFields.Length];
                Array.Copy(fields, padded, fields.Length);
                for (int j = fields.Length; j < padded.Length; j++)
                    padded[j] = string.Empty;
                fields = padded;
            }

            bool rowHasError = false;

            // Tipologia
            var tipologiaRaw = GetField(fields, "tipologia");
            if (string.IsNullOrWhiteSpace(tipologiaRaw))
            {
                errors.Add($"Riga {fileLineNumber}: la tipologia è vuota.");
                rowHasError = true;
                continue;
            }

            if (!openingTypeIdsByName.TryGetValue(tipologiaRaw.Trim(), out int openingTypeId))
            {
                errors.Add($"Riga {fileLineNumber}: la tipologia '{tipologiaRaw.Trim()}' non esiste nel programma.");
                if (unknownNameSet.Add(tipologiaRaw.Trim()))
                {
                    unknownNames.Add(tipologiaRaw.Trim());
                }
                rowHasError = true;
                continue;
            }

            // Anta
            int? sashIndex = null;
            var antaRaw = GetField(fields, "anta");
            if (!string.IsNullOrWhiteSpace(antaRaw) &&
                antaRaw.Trim() != "0" &&
                !string.Equals(antaRaw.Trim(), "tutte", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(antaRaw.Trim(), out int antaVal) && antaVal >= 1)
                {
                    sashIndex = antaVal;
                }
                else
                {
                    errors.Add($"Riga {fileLineNumber}: anta '{antaRaw.Trim()}' non valida.");
                    rowHasError = true;
                }
            }

            // Codice
            var codice = GetField(fields, "codice");

            // Descrizione
            var descrizione = GetField(fields, "descrizione");

            // Lato
            var latoRaw = GetField(fields, "lato");
            if (!TryParsePlacement(latoRaw, out HardwarePlacement lato))
            {
                errors.Add($"Riga {fileLineNumber}: lato '{latoRaw}' non valido (usa Maniglia, Cerniere, Sopra, Sotto, Destra o Sinistra).");
                rowHasError = true;
            }

            // Riferimento
            var riferimentoRaw = GetField(fields, "riferimento");
            if (!TryParsePlacement(riferimentoRaw, out HardwarePlacement riferimento))
            {
                errors.Add($"Riga {fileLineNumber}: riferimento '{riferimentoRaw}' non valido (usa Maniglia, Cerniere, Sopra, Sotto, Destra o Sinistra).");
                rowHasError = true;
            }

            // Posizione (obbligatoria)
            var posizioneRaw = GetField(fields, "posizione");
            if (!TryParseNumber(posizioneRaw, out decimal posizione))
            {
                errors.Add($"Riga {fileLineNumber}: posizione '{posizioneRaw}' non è un numero.");
                rowHasError = true;
            }

            // Lunghezza1
            decimal? lunghezza1 = null;
            var lunghezza1Raw = GetField(fields, "lunghezza1");
            if (!string.IsNullOrWhiteSpace(lunghezza1Raw))
            {
                if (TryParseNumber(lunghezza1Raw, out decimal l1))
                    lunghezza1 = l1;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: lunghezza1 '{lunghezza1Raw}' non è un numero.");
                    rowHasError = true;
                }
            }

            // Lunghezza2
            decimal? lunghezza2 = null;
            var lunghezza2Raw = GetField(fields, "lunghezza2");
            if (!string.IsNullOrWhiteSpace(lunghezza2Raw))
            {
                if (TryParseNumber(lunghezza2Raw, out decimal l2))
                    lunghezza2 = l2;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: lunghezza2 '{lunghezza2Raw}' non è un numero.");
                    rowHasError = true;
                }
            }

            // Sede
            var sedeRaw = GetField(fields, "sede");
            if (!TryParseSeat(sedeRaw, out HardwareSeat sede))
            {
                errors.Add($"Riga {fileLineNumber}: sede '{sedeRaw}' non valida (usa Anta o Telaio).");
                rowHasError = true;
            }

            // Lavorazione
            var lavorazione = GetField(fields, "lavorazione");

            // Sequenza
            int sequenza;
            var sequenzaRaw = GetField(fields, "sequenza");
            if (string.IsNullOrWhiteSpace(sequenzaRaw))
            {
                sequenza = dataRowNumber;
            }
            else if (int.TryParse(sequenzaRaw.Trim(), out int seqVal))
            {
                sequenza = seqVal;
            }
            else
            {
                errors.Add($"Riga {fileLineNumber}: sequenza '{sequenzaRaw}' non è un numero.");
                rowHasError = true;
                sequenza = dataRowNumber;
            }

            // ForiVite
            var foriViteRaw = GetField(fields, "forivite");
            var screwHoles = ParseScrewHoles(foriViteRaw);

            // AltezzaManiglia
            decimal? altezzaManiglia = null;
            var altezzaManigliaRaw = GetField(fields, "altezzamaniglia");
            if (!string.IsNullOrWhiteSpace(altezzaManigliaRaw))
            {
                if (TryParseNumber(altezzaManigliaRaw, out decimal am))
                    altezzaManiglia = am;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: altezzaManiglia '{altezzaManigliaRaw}' non è un numero.");
                    rowHasError = true;
                }
            }

            // Rasabilita1
            decimal? rasabilita1 = null;
            var rasabilita1Raw = GetField(fields, "rasabilita1");
            if (!string.IsNullOrWhiteSpace(rasabilita1Raw))
            {
                if (TryParseNumber(rasabilita1Raw, out decimal r1))
                    rasabilita1 = r1;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: rasabilita1 '{rasabilita1Raw}' non è un numero.");
                    rowHasError = true;
                }
            }

            // Rasabilita2
            decimal? rasabilita2 = null;
            var rasabilita2Raw = GetField(fields, "rasabilita2");
            if (!string.IsNullOrWhiteSpace(rasabilita2Raw))
            {
                if (TryParseNumber(rasabilita2Raw, out decimal r2))
                    rasabilita2 = r2;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: rasabilita2 '{rasabilita2Raw}' non è un numero.");
                    rowHasError = true;
                }
            }

            // Nottolini
            var nottoliniRaw = GetField(fields, "nottolini");
            var nottolini = ParseNottolini(nottoliniRaw);

            // Costo
            decimal costo = 0m;
            var costoRaw = GetField(fields, "costo");
            if (!string.IsNullOrWhiteSpace(costoRaw))
            {
                if (TryParseNumber(costoRaw, out decimal c))
                    costo = c;
                else
                {
                    errors.Add($"Riga {fileLineNumber}: costo '{costoRaw}' non è un numero.");
                    rowHasError = true;
                }
            }

            if (rowHasError)
                continue;

            try
            {
                var item = new HardwareSheetItem(
                    openingTypeId,
                    sashIndex,
                    codice,
                    descrizione,
                    lato,
                    riferimento,
                    posizione,
                    lunghezza1,
                    lunghezza2,
                    sede,
                    string.IsNullOrWhiteSpace(lavorazione) ? null : lavorazione,
                    sequenza,
                    altezzaManiglia,
                    rasabilita1,
                    rasabilita2,
                    nottolini,
                    screwHoles,
                    costo);
                items.Add(item);
            }
            catch (DomainException ex)
            {
                errors.Add($"Riga {fileLineNumber}: {ex.Message}");
            }
        }

        return new HardwareCsvResult(items, errors, unknownNames);
    }

    /// <summary>
    /// Restituisce il testo di un file CSV di esempio con intestazione e due righe dimostrative.
    /// </summary>
    /// <returns>Contenuto del file CSV di esempio.</returns>
    public static string Template()
    {
        var sb = new StringBuilder();
        sb.Append("Tipologia;Anta;Codice;Descrizione;Lato;Riferimento;Posizione;Lunghezza1;Lunghezza2;Sede;Lavorazione;Sequenza;ForiVite;AltezzaManiglia;Rasabilita1;Rasabilita2;Nottolini;Costo");
        sb.Append("\r\n");
        sb.Append("F1DK;1;CREM-001;Cremonese completa;Maniglia;Sotto;0;800;;Anta;FORO-MANIGLIA;1;35@4x25|765@4x25;1000;50;50;120|680;18,50");
        sb.Append("\r\n");
        sb.Append("F1DK;;CERN-002;Cerniera telaio;Cerniere;Sopra;150;;;Telaio;;2;10@4x35|50@4x35;;;;;6,20");
        sb.Append("\r\n");
        return sb.ToString();
    }

    private static bool IsBlankLine(string line, char separator)
    {
        foreach (char c in line)
        {
            if (!char.IsWhiteSpace(c) && c != separator)
                return false;
        }
        return true;
    }

    private static string[] ParseCsvLine(string line, char separator)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        int i = 0;

        while (i < line.Length)
        {
            char c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i += 2;
                    }
                    else
                    {
                        inQuotes = false;
                        i++;
                    }
                }
                else
                {
                    current.Append(c);
                    i++;
                }
            }
            else
            {
                if (c == '"' && current.Length == 0)
                {
                    inQuotes = true;
                    i++;
                }
                else if (c == separator)
                {
                    fields.Add(current.ToString());
                    current.Clear();
                    i++;
                }
                else
                {
                    current.Append(c);
                    i++;
                }
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }

    private static string NormalizeColumnName(string name)
    {
        var trimmed = name.Trim();
        var normalized = trimmed.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);

        foreach (char c in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                if (c is not (' ' or '_' or '-' or '.' or '/'))
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
            }
        }

        return sb.ToString();
    }

    private static bool TryParsePlacement(string value, out HardwarePlacement placement)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            placement = default;
            return false;
        }

        var normalized = NormalizeColumnName(value);
        return PlacementMap.TryGetValue(normalized, out placement);
    }

    private static bool TryParseSeat(string value, out HardwareSeat seat)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            seat = default;
            return false;
        }

        var normalized = NormalizeColumnName(value);
        return SeatMap.TryGetValue(normalized, out seat);
    }

    private static bool TryParseNumber(string s, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(s))
            return false;

        var cleaned = s.Trim();

        // Rimuovi suffissi noti
        cleaned = cleaned.Replace("mm", "", StringComparison.OrdinalIgnoreCase);
        cleaned = cleaned.Replace("€", "", StringComparison.OrdinalIgnoreCase);
        cleaned = cleaned.Replace("\u00A0", ""); // spazio non separabile
        cleaned = cleaned.Replace(" ", "");

        if (string.IsNullOrEmpty(cleaned))
            return false;

        // Gestisci separatore decimale
        int lastDot = cleaned.LastIndexOf('.');
        int lastComma = cleaned.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            // Entrambi presenti: quello che compare per ultimo è il separatore decimale
            if (lastDot > lastComma)
            {
                // '.' è decimale, rimuovi le virgole (migliaia)
                cleaned = cleaned.Replace(",", "");
            }
            else
            {
                // ',' è decimale, rimuovi i punti (migliaia) e sostituisci ',' con '.'
                cleaned = cleaned.Replace(".", "");
                cleaned = cleaned.Replace(',', '.');
            }
        }
        else if (lastComma >= 0)
        {
            // Solo virgola: separatore decimale
            cleaned = cleaned.Replace(',', '.');
        }
        // Solo punto: già ok

        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private static List<HardwareScrewHole> ParseScrewHoles(string raw)
    {
        var holes = new List<HardwareScrewHole>();
        if (string.IsNullOrWhiteSpace(raw))
            return holes;

        var parts = raw.Split('|', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            string xStr;
            string screwType;

            int atIndex = trimmed.IndexOf('@');
            int colonIndex = trimmed.IndexOf(':');

            if (atIndex >= 0)
            {
                xStr = trimmed[..atIndex].Trim();
                screwType = trimmed[(atIndex + 1)..].Trim();
            }
            else if (colonIndex >= 0)
            {
                xStr = trimmed[..colonIndex].Trim();
                screwType = trimmed[(colonIndex + 1)..].Trim();
            }
            else
            {
                xStr = trimmed;
                screwType = string.Empty;
            }

            if (TryParseNumber(xStr, out decimal x) && x >= 0)
            {
                holes.Add(new HardwareScrewHole(x, screwType));
            }
        }

        return holes;
    }

    private static List<decimal> ParseNottolini(string raw)
    {
        var positions = new List<decimal>();
        if (string.IsNullOrWhiteSpace(raw))
            return positions;

        var parts = raw.Split('|', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            if (TryParseNumber(trimmed, out decimal val))
            {
                positions.Add(val);
            }
        }

        return positions;
    }
}
