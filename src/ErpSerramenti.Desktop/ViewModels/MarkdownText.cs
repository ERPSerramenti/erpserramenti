using System.Text.RegularExpressions;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Fornisce utilità per convertire testo Markdown in testo semplice leggibile.
/// </summary>
public static partial class MarkdownText
{
    [GeneratedRegex(@"(\*\*|__)", RegexOptions.Compiled)]
    private static partial Regex BoldRegex();

    [GeneratedRegex("`", RegexOptions.Compiled)]
    private static partial Regex BacktickRegex();

    [GeneratedRegex(@"^#+ ", RegexOptions.Multiline | RegexOptions.Compiled)]
    private static partial Regex HeadingPrefixRegex();

    [GeneratedRegex(@"^(\s*)([-*]) ", RegexOptions.Multiline | RegexOptions.Compiled)]
    private static partial Regex BulletRegex();

    [GeneratedRegex(@"\n{3,}", RegexOptions.Compiled)]
    private static partial Regex MultipleBlankLinesRegex();

    /// <summary>
    /// Converte il testo Markdown in testo semplice rimuovendo la formattazione.
    /// </summary>
    /// <param name="text">Il testo Markdown da convertire.</param>
    /// <returns>Il testo convertito in formato semplice.</returns>
    public static string ToPlain(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        text = BoldRegex().Replace(text, string.Empty);
        text = BacktickRegex().Replace(text, string.Empty);
        text = HeadingPrefixRegex().Replace(text, string.Empty);
        text = BulletRegex().Replace(text, "$1• ");
        text = MultipleBlankLinesRegex().Replace(text, "\n\n");

        return text.Trim();
    }
}
