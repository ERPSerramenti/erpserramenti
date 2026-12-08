using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public class ProfileTests
{
    private static Profile CreateProfile(
        string code = "T70",
        ProfileRole role = ProfileRole.Frame,
        ProfileDimensions? dimensions = null,
        decimal weightKgPerMeter = 1.35m,
        int barLengthMm = 6000,
        decimal weldAllowanceMm = 3m)
    {
        var profile = new Profile(1, code, "Test profile", role);
        profile.SetDimensions(dimensions ?? new ProfileDimensions(70, 70, 8, 20, 22, 0.5m));
        profile.SetWeight(weightKgPerMeter);
        profile.SetBar(barLengthMm, weldAllowanceMm);
        return profile;
    }

    [Fact]
    public void Constructor_NormalizesCode()
    {
        var profile = new Profile(1, "  t-70  ", "Test", ProfileRole.Frame);

        Assert.Equal("T-70", profile.Code);
    }

    [Fact]
    public void SetBar_BarLengthTooShort_ThrowsDomainException()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);

        Assert.Throws<DomainException>(() => profile.SetBar(500, 3m));
    }

    [Fact]
    public void SetBar_WeldAllowanceTooLarge_ThrowsDomainException()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);

        Assert.Throws<DomainException>(() => profile.SetBar(6000, 25m));
    }

    [Fact]
    public void SetDimensions_ZeroFaceWidth_ThrowsDomainException()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);
        var dimensions = new ProfileDimensions(0, 70, 8, 20, 22, 0.5m);

        Assert.Throws<DomainException>(() => profile.SetDimensions(dimensions));
    }

    [Fact]
    public void SetDimensions_AfterConfirmDimensions_ResetsDimensionsConfirmed()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);
        profile.SetDimensions(new ProfileDimensions(70, 70, 8, 20, 22, 0.5m));
        profile.ConfirmDimensions();

        Assert.True(profile.DimensionsConfirmed);

        profile.SetDimensions(new ProfileDimensions(80, 80, 10, 25, 28, 0.6m));

        Assert.False(profile.DimensionsConfirmed);
    }

    [Fact]
    public void WeightForLength_2500mm_With1_2KgPerMeter_Returns3()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);
        profile.SetWeight(1.2m);

        var result = profile.WeightForLength(2500);

        Assert.Equal(3.0000m, result);
    }

    [Fact]
    public void AttachSection_EmptyContent_ThrowsDomainException()
    {
        var profile = new Profile(1, "T70", "Test", ProfileRole.Frame);

        Assert.Throws<DomainException>(() => profile.AttachSection("test.pdf", [], null));
    }
}
