using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace ErpSerramenti.Desktop.Converters;

/// <summary>
/// Converte un array di byte in un'immagine Bitmap di Avalonia.
/// </summary>
public sealed class BytesToBitmapConverter : IValueConverter
{
    /// <summary>Istanza singleton del convertitore.</summary>
    public static BytesToBitmapConverter Instance { get; } = new();

    /// <summary>Converte byte[] in Bitmap; restituisce null se i dati non sono validi.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is byte[] bytes && bytes.Length > 0)
        {
            try
            {
                return new Bitmap(new MemoryStream(bytes));
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Non supportato.</summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
