using System.Globalization;
using System.Text;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Contenuto di una tabella prezzi a passi: larghezze in colonna, altezze in riga.
/// </summary>
/// <param name="Widths">Larghezze in millimetri (colonne della tabella).</param>
/// <param name="Heights">Altezze in millimetri (righe della tabella).</param>
/// <param name="Prices">Matrice prezzi indicizzata come [rigaAltezza, colonnaLarghezza].</param>
public sealed record PriceGridData(IReadOnlyList<int> Widths, IReadOnlyList<int> Heights, decimal?[,] Prices);

/// <summary>
/// Utility per copiare e incollare una tabella prezzi da e verso Excel (testo separato da tabulazioni).
/// </summary>
public static class PriceGridText
{
    /// <summary>Etichetta dell'angolo in alto a sinistra della tabella (intersezione H \ L).</summary>
    public const string Corner = "H \\ L";

    /// <summary>
    /// Formatta la tabella prezzi come testo separato da tabulazioni, pronto per l'incollaggio in Excel.
    /// </summary>
    /// <param name="data">Dati della tabella prezzi.</param>
    /// <param name="culture">Culture per la formattazione dei prezzi.</param>
    /// <returns>Stringa con righe separate da \r\n, senza a capo finale.</returns>
    public static string Format(PriceGridData data, CultureInfo culture)
    {
        var sb = new StringBuilder();
        sb.Append(Corner);
        for (int c = 0; c < data.Widths.Count; c++)
        {
            sb.Append('\t');
            sb.Append(data.Widths[c]);
        }

        for (int r = 0; r < data.Heights.Count; r++)
        {
            sb.Append("\r\n");
            sb.Append(data.Heights[r]);
            for (int c = 0; c < data.Widths.Count; c++)
            {
                sb.Append('\t');
                var price = data.Prices[r, c];
                if (price.HasValue)
                {
                    sb.Append(price.Value.ToString("0.00", culture));
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Determina se il testo sembra una tabella prezzi completa (almeno 2 righe, 2 colonne, angolo non numerico).
    /// </summary>
    /// <param name="text">Testo da analizzare.</param>
    /// <returns>true se il testo ha l'aspetto di una tabella prezzi.</returns>
    public static bool LooksLikeFullTable(string text)
    {
        var rows = SplitCells(text);
        if (rows.Count < 2)
        {
            return false;
        }

        if (rows[0].Count < 2)
        {
            return false;
        }

        return !TryParseMillimeters(rows[0][0], out _);
    }

    /// <summary>
    /// Analizza un testo tabellare completo e restituisce i dati della griglia prezzi.
    /// </summary>
    /// <param name="text">Testo separato da tabulazioni.</param>
    /// <param name="culture">Culture per il parsing dei prezzi.</param>
    /// <returns>Struttura <see cref="PriceGridData"/> con larghezze, altezze e prezzi.</returns>
    /// <exception cref="FormatException">Se il testo non è una tabella valida.</exception>
    public static PriceGridData ParseFullTable(string text, CultureInfo culture)
    {
        var rows = SplitCells(text);
        if (rows.Count == 0)
        {
            throw new FormatException("La tabella incollata non ha larghezze o altezze.");
        }

        // Parse widths from first row, starting at column 1 (index 1).
        var widths = new List<int>();
        var headerRow = rows[0];
        for (int c = 1; c < headerRow.Count; c++)
        {
            var cell = headerRow[c];
            if (string.IsNullOrWhiteSpace(cell))
            {
                continue;
            }

            if (!TryParseMillimeters(cell, out int mm))
            {
                throw new FormatException($"Larghezza non valida nella colonna {c + 1}: '{cell}'.");
            }

            if (widths.Contains(mm))
            {
                throw new FormatException($"Larghezza {mm} ripetuta.");
            }

            widths.Add(mm);
        }

        // Parse heights and prices from subsequent rows.
        var heights = new List<int>();
        var prices = new List<decimal?[]>();

        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];

            // Skip completely empty rows.
            if (row.Count == 0 || row.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            var heightCell = row[0];
            if (!TryParseMillimeters(heightCell, out int heightMm))
            {
                throw new FormatException($"Altezza non valida nella riga {r + 1}: '{heightCell}'.");
            }

            if (heights.Contains(heightMm))
            {
                throw new FormatException($"Altezza {heightMm} ripetuta.");
            }

            heights.Add(heightMm);

            var rowPrices = new decimal?[widths.Count];
            for (int c = 0; c < widths.Count; c++)
            {
                int cellIndex = c + 1;
                string cellText = cellIndex < row.Count ? row[cellIndex] : string.Empty;

                if (string.IsNullOrWhiteSpace(cellText))
                {
                    rowPrices[c] = null;
                    continue;
                }

                if (!TryParsePrice(cellText, culture, out decimal? price))
                {
                    throw new FormatException(
                        $"Prezzo non valido nella riga {r + 1}, colonna {cellIndex + 1}: '{cellText}'.");
                }

                rowPrices[c] = price;
            }

            prices.Add(rowPrices);
        }

        if (widths.Count == 0 || heights.Count == 0)
        {
            throw new FormatException("La tabella incollata non ha larghezze o altezze.");
        }

        var priceArray = new decimal?[heights.Count, widths.Count];
        for (int r = 0; r < prices.Count; r++)
        {
            for (int c = 0; c < widths.Count; c++)
            {
                priceArray[r, c] = prices[r][c];
            }
        }

        return new PriceGridData(widths, heights, priceArray);
    }

    /// <summary>
    /// Divide il testo in righe e celle: righe su \r\n, \n o \r; celle sul tab.
    /// </summary>
    /// <param name="text">Testo da dividere.</param>
    /// <returns>Lista di righe, ognuna con le celle già Trim()mate.</returns>
    public static IReadOnlyList<IReadOnlyList<string>> SplitCells(string text)
    {
        var lines = text.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);

        // Toglie le righe vuote finali (Excel aggiunge sempre un a capo in fondo).
        int keepCount = lines.Length;
        while (keepCount > 0 && string.IsNullOrWhiteSpace(lines[keepCount - 1]))
        {
            keepCount--;
        }

        var result = new List<string[]>();
        for (int i = 0; i < keepCount; i++)
        {
            var cells = lines[i].Split('\t')
                .Select(c => c.Trim())
                .ToArray();
            result.Add(cells);
        }

        return result;
    }

    /// <summary>
    /// Tenta di analizzare un prezzo da testo. Null, vuoto o solo spazi restituiscono true con price=null.
    /// </summary>
    /// <param name="text">Testo del prezzo.</param>
    /// <param name="culture">Culture preferenziale per il parsing.</param>
    /// <param name="price">Prezzo risultante, o null se la cella era vuota.</param>
    /// <returns>true se il parsing è riuscito (anche per valori vuoti).</returns>
    public static bool TryParsePrice(string? text, CultureInfo culture, out decimal? price)
    {
        price = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        // Remove currency symbol and all whitespace characters (including non-breaking space).
        var cleaned = text
            .Replace("€", string.Empty)
            .Replace("\u00A0", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        if (string.IsNullOrEmpty(cleaned))
        {
            return true;
        }

        // "1234.50" copiato da un Excel in inglese: con la cultura italiana il punto sarebbe preso come migliaia.
        var decimalSeparator = culture.NumberFormat.NumberDecimalSeparator;
        var lastDot = cleaned.LastIndexOf('.');
        if (decimalSeparator == "," && !cleaned.Contains(',') && lastDot >= 0 && cleaned.Length - lastDot - 1 != 3)
        {
            culture = CultureInfo.InvariantCulture;
        }

        if (decimal.TryParse(cleaned, NumberStyles.Number, culture, out decimal value))
        {
            if (value < 0m)
            {
                return false;
            }

            price = value;
            return true;
        }

        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            if (value < 0m)
            {
                return false;
            }

            price = value;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Legge una misura in millimetri come la scrive Excel: "1000", "1.000", "1 000", "1000 mm", "1000,00", "1.000,00", "1000.00".
    /// </summary>
    public static bool TryParseMillimeters(string? text, out int mm)
    {
        mm = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var s = text;
        foreach (var c in new[] { " ", "\u00A0", "\u202F" })
            s = s.Replace(c, string.Empty);

        if (s.EndsWith("mm", StringComparison.OrdinalIgnoreCase))
            s = s[..^2];

        s = s.Trim();
        if (s.Length == 0)
            return false;

        int lastDot = s.LastIndexOf('.');
        int lastComma = s.LastIndexOf(',');

        if (lastDot >= 0 && lastComma >= 0)
        {
            if (lastComma > lastDot)
                s = s.Replace(".", "").Replace(',', '.');
            else
                s = s.Replace(",", "");
        }
        else if (lastComma >= 0)
        {
            int afterComma = s.Length - lastComma - 1;
            if (afterComma == 3 && lastComma > 0)
                s = s.Replace(",", "");
            else
                s = s.Replace(',', '.');
        }
        else if (lastDot >= 0)
        {
            int afterDot = s.Length - lastDot - 1;
            if (afterDot == 3 && lastDot > 0)
                s = s.Replace(".", "");
        }

        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var val))
            return false;

        if (val != decimal.Truncate(val))
            return false;

        if (val <= 0m || val > 100000m)
            return false;

        mm = (int)val;
        return true;
    }
}
