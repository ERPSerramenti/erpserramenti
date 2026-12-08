using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using Xunit;

namespace ErpSerramenti.Tests.Domain;

public class PartyTests
{
    [Fact]
    public void Code_NormalizedToUpperCase()
    {
        var party = new Party("abc", "Test", true, false, false);
        Assert.Equal("ABC", party.Code);
    }

    [Fact]
    public void Name_IsKeptAsTyped()
    {
        var party = new Party("ABC", "rossi serramenti", true, false, false);
        Assert.Equal("rossi serramenti", party.Name);
    }

    [Fact]
    public void NoRole_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Party("ABC", "Test", false, false, false));
    }

    [Fact]
    public void SdiCode_SixChars_ThrowsDomainException()
    {
        var party = new Party("ABC", "Test", true, false, false);
        Assert.Throws<DomainException>(() => party.UpdateFiscalData(null, null, "abc123"));
    }

    [Fact]
    public void SdiCode_Alcphanumeric_NormalizedToUpperCase()
    {
        var party = new Party("ABC", "Test", true, false, false);
        party.UpdateFiscalData(null, null, "abc1234");
        Assert.Equal("ABC1234", party.SdiCode);
    }

    [Fact]
    public void SecondRegisteredAddress_ThrowsDomainException()
    {
        var party = new Party("ABC", "Test", true, false, false);
        party.AddAddress(AddressKind.Registered, "Via Roma 1", "00100", "Roma", "RM");
        Assert.Throws<DomainException>(() =>
            party.AddAddress(AddressKind.Registered, "Via Milano 2", "20100", "Milano", "MI"));
    }

    [Fact]
    public void MultipleShippingAddresses_Allowed()
    {
        var party = new Party("ABC", "Test", true, false, false);
        party.AddAddress(AddressKind.Shipping, "Via Roma 1", "00100", "Roma", "RM");
        party.AddAddress(AddressKind.Shipping, "Via Milano 2", "20100", "Milano", "MI");
        Assert.Equal(2, party.Addresses.Count);
    }

    [Fact]
    public void RemoveContact_NonExistentId_ThrowsDomainException()
    {
        var party = new Party("ABC", "Test", true, false, false);
        Assert.Throws<DomainException>(() => party.RemoveContact(999));
    }

    [Fact]
    public void OptionalString_Whitespace_SetToNull()
    {
        var party = new Party("ABC", "Test", true, false, false);
        party.UpdateContactData("   ", null, null);
        Assert.Null(party.Email);
    }
}
