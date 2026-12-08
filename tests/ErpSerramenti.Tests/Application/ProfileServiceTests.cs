using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Infrastructure.Profiles;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class ProfileServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db;

    public ProfileServiceTests()
    {
        _db = new SqliteTestDatabase();
    }

    public void Dispose() => _db.Dispose();

    private async Task<(int manufacturerId, int clientId)> SeedPartiesAsync(CancellationToken ct)
    {
        using var ctx = _db.CreateContext();
        var partyRepo = new PartyRepository(ctx);
        var partyService = new PartyService(partyRepo);

        var manufacturer = await partyService.CreateAsync(new PartyInput(
            Code: "MFG1",
            Name: "Manufacturer Co",
            IsCustomer: false,
            IsSupplier: false,
            IsSystemManufacturer: true,
            VatNumber: "12345678901",
            TaxCode: null,
            SdiCode: null,
            Email: null,
            Pec: null,
            Phone: null,
            PaymentTermId: null,
            Notes: null), ct);

        var client = await partyService.CreateAsync(new PartyInput(
            Code: "CLI1",
            Name: "Client Co",
            IsCustomer: true,
            IsSupplier: false,
            IsSystemManufacturer: false,
            VatNumber: "09876543210",
            TaxCode: null,
            SdiCode: null,
            Email: null,
            Pec: null,
            Phone: null,
            PaymentTermId: null,
            Notes: null), ct);

        return (manufacturer.Id, client.Id);
    }

    [Fact]
    public async Task ProfileSystemService_CreateWithNonManufacturer_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        var (_, clientId) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));

        await Assert.ThrowsAsync<DomainException>(
            () => systemService.CreateAsync(clientId, "Bad System", ProfileMaterial.Pvc, null, ct));
    }

    [Fact]
    public async Task ProfileSystemService_CreateWithManufacturer_Succeeds()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));

        var system = await systemService.CreateAsync(manufacturerId, "Good System", ProfileMaterial.Pvc, null, ct);

        Assert.True(system.Id > 0);
        Assert.Equal("Good System", system.Name);
    }

    [Fact]
    public async Task ProfileSystemService_DuplicateNameForSameManufacturer_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));

        await systemService.CreateAsync(manufacturerId, "Dup System", ProfileMaterial.Pvc, null, ct);

        await Assert.ThrowsAsync<DomainException>(
            () => systemService.CreateAsync(manufacturerId, "Dup System", ProfileMaterial.Pvc, null, ct));
    }

    [Fact]
    public async Task ProfileService_CreateAndReload_PreservesDimensionsAndWeight()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        int systemId;
        int profileId;

        using (var ctx = _db.CreateContext())
        {
            var systemService = new ProfileSystemService(
                new ProfileSystemRepository(ctx),
                new PartyRepository(ctx));
            var system = await systemService.CreateAsync(manufacturerId, "Sys1", ProfileMaterial.Pvc, null, ct);
            systemId = system.Id;

            var profileService = new ProfileService(
                new ProfileRepository(ctx),
                new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

            var input = new ProfileInput(
                Code: "T70",
                Description: "Test T70",
                Role: ProfileRole.Frame,
                Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
                WeightKgPerMeter: 1.35m,
                BarLengthMm: 6000,
                WeldAllowanceMm: 3m);

            var profile = await profileService.CreateAsync(systemId, input, ct);
            profileId = profile.Id;
        }

        using (var ctx = _db.CreateContext())
        {
            var profileService = new ProfileService(
                new ProfileRepository(ctx),
                new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

            var reloaded = await profileService.GetAsync(profileId, ct);

            Assert.NotNull(reloaded);
            Assert.Equal("T70", reloaded!.Code);
            Assert.Equal(1.35m, reloaded.WeightKgPerMeter);
            Assert.NotNull(reloaded.Dimensions);
            Assert.Equal(70m, reloaded.Dimensions!.FaceWidth);
            Assert.Equal(70m, reloaded.Dimensions.Depth);
            Assert.Equal(8m, reloaded.Dimensions.Overlap);
            Assert.Equal(20m, reloaded.Dimensions.Rebate);
            Assert.Equal(22m, reloaded.Dimensions.GlazingDepth);
            Assert.Equal(0.5m, reloaded.Dimensions.Clearance);
        }
    }

    [Fact]
    public async Task ProfileService_DuplicateCodeInSameSystem_ThrowsDomainException()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));
        var system = await systemService.CreateAsync(manufacturerId, "Sys1", ProfileMaterial.Pvc, null, ct);

        var profileService = new ProfileService(
            new ProfileRepository(ctx),
            new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

        var input = new ProfileInput(
            Code: "T70",
            Description: "First",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        await profileService.CreateAsync(system.Id, input, ct);

        await Assert.ThrowsAsync<DomainException>(
            () => profileService.CreateAsync(system.Id, input, ct));
    }

    [Fact]
    public async Task ProfileService_UpdateWithSameDimensions_DoesNotResetDimensionsConfirmed()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));
        var system = await systemService.CreateAsync(manufacturerId, "Sys1", ProfileMaterial.Pvc, null, ct);

        var profileService = new ProfileService(
            new ProfileRepository(ctx),
            new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

        var input = new ProfileInput(
            Code: "T70",
            Description: "First",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        var profile = await profileService.CreateAsync(system.Id, input, ct);
        await profileService.ConfirmDimensionsAsync(profile.Id, ct);

        var sameInput = new ProfileInput(
            Code: "T70",
            Description: "Updated desc",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        var updated = await profileService.UpdateAsync(profile.Id, sameInput, ct);

        Assert.True(updated.DimensionsConfirmed);
    }

    [Fact]
    public async Task ProfileService_UpdateWithDifferentDimensions_ResetsDimensionsConfirmed()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));
        var system = await systemService.CreateAsync(manufacturerId, "Sys1", ProfileMaterial.Pvc, null, ct);

        var profileService = new ProfileService(
            new ProfileRepository(ctx),
            new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

        var input = new ProfileInput(
            Code: "T70",
            Description: "First",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        var profile = await profileService.CreateAsync(system.Id, input, ct);
        await profileService.ConfirmDimensionsAsync(profile.Id, ct);

        var differentInput = new ProfileInput(
            Code: "T70",
            Description: "Updated desc",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(80, 80, 10, 25, 28, 0.6m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        var updated = await profileService.UpdateAsync(profile.Id, differentInput, ct);

        Assert.False(updated.DimensionsConfirmed);
    }

    [Fact]
    public async Task ProfileService_AttachSection_SavesFileAndName()
    {
        var ct = CancellationToken.None;
        var (manufacturerId, _) = await SeedPartiesAsync(ct);

        using var ctx = _db.CreateContext();
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            new PartyRepository(ctx));
        var system = await systemService.CreateAsync(manufacturerId, "Sys1", ProfileMaterial.Pvc, null, ct);

        var profileService = new ProfileService(
            new ProfileRepository(ctx),
            new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

        var input = new ProfileInput(
            Code: "T70",
            Description: "First",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(70, 70, 8, 20, 22, 0.5m),
            WeightKgPerMeter: 1.35m,
            BarLengthMm: 6000,
            WeldAllowanceMm: 3m);

        var profile = await profileService.CreateAsync(system.Id, input, ct);

        // Build a valid DXF with a closed LwPolyline 70×80
        var doc = new CadDocument();
        doc.Entities.Add(new LwPolyline(new IVector[] { new XY(0, 0), new XY(70, 0), new XY(70, 80), new XY(0, 80) }) { IsClosed = true });

        using var ms = new MemoryStream();
        DxfWriter.Write(ms, doc, false, null, null);
        byte[] content = ms.ToArray();

        var result = await profileService.AttachSectionAsync(profile.Id, "section.dxf", content, ct);

        Assert.Equal(70m, result.Width);

        using var ctx2 = _db.CreateContext();
        var profileService2 = new ProfileService(
            new ProfileRepository(ctx2),
            new ProfileSystemRepository(ctx2),
            new AcadSectionImporter());

        var reloaded = await profileService2.GetAsync(profile.Id, ct);

        Assert.NotNull(reloaded);
        Assert.Equal("section.dxf", reloaded!.SectionFileName);
        Assert.NotNull(reloaded.SectionFile);
        Assert.Equal(content, reloaded.SectionFile);
        Assert.False(string.IsNullOrEmpty(reloaded.SectionOutline));
    }
}
