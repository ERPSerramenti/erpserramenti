using System.Runtime.CompilerServices;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Infrastructure.Technical;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Aiuti per i test: crea le aperture di prova e tipologie con N ante affiancate.
/// </summary>
public static class TestOpenings
{
    private static readonly ConditionalWeakTable<OpeningTypeService, ErpDbContext> Contexts = new();

    /// <summary>Nome dell'apertura principale (anta ribalta con maniglia, cerniere a destra).</summary>
    public const string MainName = "DK destra";

    /// <summary>Crea il servizio delle tipologie sul contesto indicato.</summary>
    public static OpeningTypeService Service(ErpDbContext ctx)
    {
        var svc = new OpeningTypeService(new OpeningTypeRepository(ctx), new OpeningRepository(ctx));
        Contexts.AddOrUpdate(svc, ctx);
        return svc;
    }

    /// <summary>Restituisce (creandole se servono) l'apertura principale e quella secondaria.</summary>
    public static async Task<(Opening Main, Opening Secondary)> EnsureAsync(ErpDbContext ctx, CancellationToken ct)
    {
        var main = await ctx.Set<Opening>().FirstOrDefaultAsync(o => o.Code == "DK-DX", ct);
        if (main is null)
        {
            main = new Opening("DK-DX", MainName, OpeningCategory.Window, OpeningMovement.TiltTurn, true, SashSide.Left, SashSide.Right);
            ctx.Add(main);
        }
        var secondary = await ctx.Set<Opening>().FirstOrDefaultAsync(o => o.Code == "BAT-SX", ct);
        if (secondary is null)
        {
            secondary = new Opening("BAT-SX", "Battente secondaria", OpeningCategory.Window, OpeningMovement.Casement, false, null, SashSide.Left);
            ctx.Add(secondary);
        }
        await ctx.SaveChangesAsync(ct);
        return (main, secondary);
    }

    /// <summary>
    /// Crea una tipologia per finestre con <paramref name="sashes"/> ante affiancate in un'unica zona:
    /// le prime sono battenti secondarie, l'ultima è l'anta ribalta con maniglia.
    /// </summary>
    public static async Task<OpeningType> CreateWithSashesAsync(
        this OpeningTypeService svc, string code, string name, int sashes,
        int minW, int maxW, int minH, int maxH, CancellationToken ct)
    {
        if (!Contexts.TryGetValue(svc, out var ctx))
            throw new InvalidOperationException("Crea il servizio con TestOpenings.Service(ctx).");
        var created = await svc.CreateAsync(code, name, OpeningCategory.Window, minW, maxW, minH, maxH, ct);
        if (sashes <= 0)
            return created;
        var (main, secondary) = await EnsureAsync(ctx, ct);
        var ids = Enumerable.Repeat(secondary.Id, sashes - 1).Append(main.Id).ToArray();
        return await svc.SetLayoutAsync(created.Id, FrameZone.Leaf(ids), ct);
    }
}
