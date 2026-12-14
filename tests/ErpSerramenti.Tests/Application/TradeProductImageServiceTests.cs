using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Infrastructure.Printing;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test unitari per <see cref="TradeProductImageService"/>.
/// </summary>
public sealed class TradeProductImageServiceTests : IDisposable
{
    private readonly SqliteTestDatabase database;
    private readonly ErpDbContext context;
    private readonly TradeProductImageService imageService;
    private readonly TradeProductService productService;
    private readonly int productId;

    /// <summary>
    /// Inizializza il database SQLite, i servizi e un prodotto di test.
    /// </summary>
    public TradeProductImageServiceTests()
    {
        database = new SqliteTestDatabase();
        context = database.CreateContext();

        var productRepo = new TradeProductRepository(context);
        var priceListRepo = new PriceListRepository(context);
        productService = new TradeProductService(productRepo, priceListRepo);

        imageService = new TradeProductImageService(
            new TradeProductImageRepository(context),
            productRepo,
            new SkiaImageResizer());

        var input = new TradeProductInput("P1", "Porta", CostUnit.PerPiece, 1m, 2m, null);
        var product = productService.CreateAsync(input, CancellationToken.None).GetAwaiter().GetResult();
        productId = product.Id;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        context.Dispose();
        database.Dispose();
    }

    [Fact]
    public async Task Add_ResizesToMaxSideAndCreatesThumbnail()
    {
        var png = MakePng(3200, 1600);

        var img = await imageService.AddAsync(productId, "porta.png", png, CancellationToken.None);

        var (cw, ch) = SizeOf(img.Content);
        Assert.Equal(1600, cw);
        Assert.Equal(800, ch);

        var (tw, th) = SizeOf(img.Thumbnail);
        Assert.Equal(240, Math.Max(tw, th));

        Assert.Equal(0, img.SortOrder);
    }

    [Fact]
    public async Task Add_SmallImage_IsNotEnlarged()
    {
        var png = MakePng(300, 200);

        var img = await imageService.AddAsync(productId, "small.png", png, CancellationToken.None);

        var (w, h) = SizeOf(img.Content);
        Assert.Equal(300, w);
        Assert.Equal(200, h);
    }

    [Fact]
    public async Task Add_NotAnImage_Throws()
    {
        var bytes = new byte[] { 1, 2, 3, 4 };

        await Assert.ThrowsAsync<DomainException>(() =>
            imageService.AddAsync(productId, "bad.png", bytes, CancellationToken.None));
    }

    [Fact]
    public async Task SetMain_MovesImageFirst()
    {
        var a = await imageService.AddAsync(productId, "a.png", MakePng(100, 100), CancellationToken.None);
        var b = await imageService.AddAsync(productId, "b.png", MakePng(100, 100), CancellationToken.None);
        var c = await imageService.AddAsync(productId, "c.png", MakePng(100, 100), CancellationToken.None);

        await imageService.SetMainAsync(c.Id, CancellationToken.None);

        var list = await imageService.ListAsync(productId, CancellationToken.None);
        Assert.Equal(c.Id, list[0].Id);
        Assert.Equal(a.Id, list[1].Id);
        Assert.Equal(b.Id, list[2].Id);
        Assert.Equal(0, list[0].SortOrder);
        Assert.Equal(1, list[1].SortOrder);
        Assert.Equal(2, list[2].SortOrder);
    }

    [Fact]
    public async Task Remove_RenumbersRemaining()
    {
        var a = await imageService.AddAsync(productId, "a.png", MakePng(100, 100), CancellationToken.None);
        await imageService.AddAsync(productId, "b.png", MakePng(100, 100), CancellationToken.None);
        await imageService.AddAsync(productId, "c.png", MakePng(100, 100), CancellationToken.None);

        await imageService.RemoveAsync(a.Id, CancellationToken.None);

        var list = await imageService.ListAsync(productId, CancellationToken.None);
        Assert.Equal(2, list.Count);
        Assert.Equal(0, list[0].SortOrder);
        Assert.Equal(1, list[1].SortOrder);
    }

    [Fact]
    public async Task MainThumbnails_ReturnsFirstImageThumbnail()
    {
        var first = await imageService.AddAsync(productId, "first.png", MakePng(100, 100), CancellationToken.None);
        var second = await imageService.AddAsync(productId, "second.png", MakePng(100, 100), CancellationToken.None);

        await imageService.SetMainAsync(second.Id, CancellationToken.None);

        var thumbs = await imageService.MainThumbnailsAsync([productId], CancellationToken.None);

        Assert.True(thumbs.ContainsKey(productId));
        Assert.Equal(second.Thumbnail, thumbs[productId]);
    }

    /// <summary>
    /// Crea un'immagine PNG di test con le dimensioni specificate.
    /// </summary>
    private static byte[] MakePng(int width, int height)
    {
        using var bitmap = new SkiaSharp.SKBitmap(width, height);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap))
            canvas.Clear(SkiaSharp.SKColors.SteelBlue);
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>
    /// Restituisce le dimensioni di un'immagine JPEG.
    /// </summary>
    private static (int W, int H) SizeOf(byte[] jpeg)
    {
        using var b = SkiaSharp.SKBitmap.Decode(jpeg);
        return (b.Width, b.Height);
    }
}
