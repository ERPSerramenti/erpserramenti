using System.Globalization;
using Avalonia.Data.Converters;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Identity;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Parties;

namespace ErpSerramenti.Desktop.Converters;

/// <summary>
/// Converter che mostra i valori degli enum del dominio in italiano.
/// </summary>
public sealed class EnumDisplayConverter : IValueConverter
{
    /// <summary>
    /// Istanza singleton del converter.
    /// </summary>
    public static readonly EnumDisplayConverter Instance = new();

    private static readonly Dictionary<(Type, string), string> _labels = new();

    static EnumDisplayConverter()
    {
        Add<ArticleCategory>(
            (ArticleCategory.Hardware, "Ferramenta"),
            (ArticleCategory.Gasket, "Guarnizione"),
            (ArticleCategory.Accessory, "Accessorio"),
            (ArticleCategory.Consumable, "Materiale di consumo"),
            (ArticleCategory.Service, "Servizio"));

        Add<FinishSide>(
            (FinishSide.Both, "Entrambi i lati"),
            (FinishSide.Interior, "Interno"),
            (FinishSide.Exterior, "Esterno"));

        Add<FinishType>(
            (FinishType.Painted, "Verniciato"),
            (FinishType.Foil, "Pellicolato"),
            (FinishType.Anodized, "Anodizzato"),
            (FinishType.Natural, "Naturale"));

        Add<HardwarePlacement>(
            (HardwarePlacement.Handle, "Lato maniglia"),
            (HardwarePlacement.Hinges, "Lato cerniere"),
            (HardwarePlacement.Top, "Sopra"),
            (HardwarePlacement.Bottom, "Sotto"),
            (HardwarePlacement.Right, "Destra"),
            (HardwarePlacement.Left, "Sinistra"));

        Add<HardwareSeat>(
            (HardwareSeat.Sash, "Anta"),
            (HardwareSeat.Frame, "Telaio"));

        Add<HardwareConnectionKind>(
            (HardwareConnectionKind.CsvFile, "File CSV"),
            (HardwareConnectionKind.Api, "Servizio web (API)"),
            (HardwareConnectionKind.Dll, "Libreria DLL"));

        Add<WindowShape>(
            (WindowShape.Rectangle, "Rettangolare"),
            (WindowShape.Slanted, "Inclinata (traverso alto inclinato)"),
            (WindowShape.RoundArch, "Arco a tutto sesto"),
            (WindowShape.SegmentalArch, "Arco ribassato"));

        Add<DoorOpeningType>(
            (DoorOpeningType.Hinged, "Battente"),
            (DoorOpeningType.PocketSliding, "Scorrevole a scomparsa"),
            (DoorOpeningType.WallSliding, "Scorrevole esterno muro"),
            (DoorOpeningType.Folding, "A libro"));

        Add<CostUnit>(
            (CostUnit.PerPiece, "Al pezzo"),
            (CostUnit.PerMeter, "Al metro"),
            (CostUnit.PerKilogram, "Al kg"),
            (CostUnit.PerSquareMeter, "Al m²"),
            (CostUnit.PerHour, "All'ora"));

        Add<UserRole>(
            (UserRole.Administrator, "Amministratore"),
            (UserRole.Office, "Ufficio"),
            (UserRole.Technical, "Ufficio tecnico"),
            (UserRole.Production, "Produzione"),
            (UserRole.ReadOnly, "Sola lettura"));

        Add<ProfileMaterial>(
            (ProfileMaterial.Aluminium, "Alluminio"),
            (ProfileMaterial.Pvc, "PVC"),
            (ProfileMaterial.Wood, "Legno"),
            (ProfileMaterial.WoodAluminium, "Legno-alluminio"),
            (ProfileMaterial.Steel, "Acciaio"));

        Add<ProfileRole>(
            (ProfileRole.Frame, "Telaio"),
            (ProfileRole.Sash, "Anta"),
            (ProfileRole.Mullion, "Montante"),
            (ProfileRole.Transom, "Traverso"),
            (ProfileRole.GlazingBead, "Fermavetro"),
            (ProfileRole.BottomRail, "Zoccolo"),
            (ProfileRole.Coupling, "Accoppiamento"),
            (ProfileRole.Threshold, "Soglia"),
            (ProfileRole.Other, "Altro"));

        Add<CornerJoint>(
            (CornerJoint.Miter45, "45° (a cartella)"),
            (CornerJoint.Butt90VerticalThrough, "90°, montanti passanti"),
            (CornerJoint.Butt90HorizontalThrough, "90°, traversi passanti"));

        Add<AddressKind>(
            (AddressKind.Registered, "Sede legale"),
            (AddressKind.Shipping, "Destinazione merce"),
            (AddressKind.Billing, "Fatturazione"));

        Add<SalesDocumentKind>(
            (SalesDocumentKind.Quote, "Preventivo"),
            (SalesDocumentKind.Order, "Ordine"));

        Add<SurchargeKind>(
            (SurchargeKind.Finish, "Colore"),
            (SurchargeKind.Accessory, "Accessorio"),
            (SurchargeKind.OptionValue, "Opzione"),
            (SurchargeKind.Shape, "Forma della finestra"),
            (SurchargeKind.Glass, "Vetro"));

        Add<SurchargeMode>(
            (SurchargeMode.FixedPerPiece, "Importo a pezzo"),
            (SurchargeMode.PercentOfBase, "Percentuale sul prezzo"),
            (SurchargeMode.PerSquareMeter, "Al m²"));

        Add<PriceTableMode>(
            (PriceTableMode.Grid, "Tabella a passi"),
            (PriceTableMode.PerSquareMeter, "Prezzo al m²"));

        Add<SalesDocumentStatus>(
            (SalesDocumentStatus.Draft, "Bozza"),
            (SalesDocumentStatus.Issued, "Emesso"),
            (SalesDocumentStatus.Accepted, "Accettato"),
            (SalesDocumentStatus.Rejected, "Rifiutato"),
            (SalesDocumentStatus.Cancelled, "Annullato"));

        Add<AccessoryCategory>(
            (AccessoryCategory.ShutterBox, "Cassonetto"),
            (AccessoryCategory.Sill, "Davanzale"),
            (AccessoryCategory.InsectScreen, "Zanzariera"),
            (AccessoryCategory.RollerShutter, "Tapparella"),
            (AccessoryCategory.Other, "Altro"),
            (AccessoryCategory.TrimProfile, "Coprifilo"));

        Add<SashSide>(
            (SashSide.Left, "Sinistra"),
            (SashSide.Right, "Destra"),
            (SashSide.Top, "Sopra"),
            (SashSide.Bottom, "Sotto"));

        Add<QuantityMode>(
            (QuantityMode.Fixed, "Quantità fissa"),
            (QuantityMode.PerimeterMeters, "Metri di perimetro"),
            (QuantityMode.WidthMeters, "Metri di larghezza"),
            (QuantityMode.HeightMeters, "Metri di altezza"),
            (QuantityMode.AreaSquareMeters, "Metri quadri"),
            (QuantityMode.PerSash, "Per anta"),
            (QuantityMode.ThreeSidesMeters, "Coprifilo su 3 lati (metri)"),
            (QuantityMode.FourSidesMeters, "Coprifilo su 4 lati (metri)"));

        Add<OpeningMovement>(
            (OpeningMovement.Fixed, "Fisso"),
            (OpeningMovement.Casement, "Battente"),
            (OpeningMovement.TiltTurn, "Anta ribalta"),
            (OpeningMovement.Tilt, "Vasistas"),
            (OpeningMovement.Sliding, "Scorrevole"),
            (OpeningMovement.LiftSliding, "Alzante scorrevole"),
            (OpeningMovement.Pivot, "Bilico"),
            (OpeningMovement.Other, "Altro"));
        Add<OpeningCategory>(
            (OpeningCategory.Window, "Finestra"),
            (OpeningCategory.FrenchDoor, "Portafinestra"));
        Add<ZoneKind>(
            (ZoneKind.Leaf, "Zona"),
            (ZoneKind.Mullions, "Divisa con piantoni"),
            (ZoneKind.Transoms, "Divisa con traversi"));

        Add<CostItemKind>(
            (CostItemKind.Profile, "Profilo"),
            (CostItemKind.Article, "Articolo"),
            (CostItemKind.Glass, "Vetro"));

        Add<PartyRoleFilter>(
            (PartyRoleFilter.All, "Tutti"),
            (PartyRoleFilter.Customers, "Clienti"),
            (PartyRoleFilter.Suppliers, "Fornitori"),
            (PartyRoleFilter.SystemManufacturers, "Produttori di sistemi"));

        Add<AccessoryDimensionSource>(
            (AccessoryDimensionSource.WindowWidth, "Larghezza finestra"),
            (AccessoryDimensionSource.WindowHeight, "Altezza finestra"),
            (AccessoryDimensionSource.Fixed, "Valore fisso"));
    }

    private static void Add<T>(params (T Value, string Label)[] items) where T : struct, Enum
    {
        foreach (var (value, label) in items)
        {
            _labels[(typeof(T), value.ToString()!)] = label;
        }
    }

    /// <summary>
    /// Restituisce l'etichetta italiana per un valore enum.
    /// </summary>
    public static string Label(object? value)
    {
        if (value is null)
        {
            return "";
        }

        if (value is Enum)
        {
            var key = (value.GetType(), value.ToString()!);
            if (_labels.TryGetValue(key, out var label))
            {
                return label;
            }
        }

        return value.ToString() ?? "";
    }

    /// <summary>
    /// Converte un valore enum nella sua etichetta italiana.
    /// </summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Label(value);

    /// <summary>
    /// Non supportato.
    /// </summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
