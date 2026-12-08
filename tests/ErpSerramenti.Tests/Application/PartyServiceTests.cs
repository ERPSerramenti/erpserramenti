using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Infrastructure;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public class PartyServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private PartyService CreateService()
    {
        var ctx = _db.CreateContext();
        var repo = new PartyRepository(ctx);
        return new PartyService(repo);
    }

    private PaymentTermService CreatePaymentTermService()
    {
        var ctx = _db.CreateContext();
        var repo = new PaymentTermRepository(ctx);
        return new PaymentTermService(repo);
    }

    private static PartyInput Input(string code, string name,
        bool customer = true, bool supplier = false, bool manufacturer = false)
        => new(code, name, customer, supplier, manufacturer,
               null, null, null, null, null, null, null, null);

    [Fact]
    public async Task CreateAndGet_PersistsData()
    {
        var svc = CreateService();
        var created = await svc.CreateAsync(Input("RS", "Rossi Serramenti"), CancellationToken.None);

        var svc2 = CreateService();
        var loaded = await svc2.GetAsync(created.Id, CancellationToken.None);

        Assert.Equal("RS", loaded.Code);
        Assert.Equal("Rossi Serramenti", loaded.Name);
        Assert.True(loaded.IsCustomer);
    }

    [Fact]
    public async Task Create_DuplicateCode_ThrowsDomainException()
    {
        var svc = CreateService();
        await svc.CreateAsync(Input("RS", "Rossi Serramenti"), CancellationToken.None);
        await Assert.ThrowsAsync<DomainException>(
            () => svc.CreateAsync(Input("RS", "Duplicato"), CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_FiltersByRole()
    {
        var svc = CreateService();
        await svc.CreateAsync(Input("RS", "Rossi Serramenti", customer: true), CancellationToken.None);
        await svc.CreateAsync(Input("VB", "Vetri Bianchi", customer: false, supplier: true), CancellationToken.None);
        await svc.CreateAsync(Input("AS", "Alu Sistemi", customer: false, manufacturer: true), CancellationToken.None);

        var customers = await svc.SearchAsync(null, PartyRoleFilter.Customers, false, CancellationToken.None);
        Assert.Single(customers);

        var vetri = await svc.SearchAsync("vetri", PartyRoleFilter.All, false, CancellationToken.None);
        Assert.Single(vetri);

        var all = await svc.SearchAsync(null, PartyRoleFilter.All, false, CancellationToken.None);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task SaveAddressesAndContacts_AddsAndRemovesContact()
    {
        var svc = CreateService();
        var party = await svc.CreateAsync(Input("RS", "Rossi Serramenti"), CancellationToken.None);

        await svc.SaveAddressesAndContactsAsync(party.Id, p =>
        {
            p.AddAddress(AddressKind.Registered, "Via Roma 1", "00100", "Roma", "RM");
            p.AddContact("Mario", null, "mario@rossi.it", null);
        }, CancellationToken.None);

        var svc2 = CreateService();
        var reloaded = await svc2.GetAsync(party.Id, CancellationToken.None);
        Assert.Single(reloaded.Addresses);
        Assert.Single(reloaded.Contacts);

        var contactId = reloaded.Contacts[0].Id;
        await svc2.SaveAddressesAndContactsAsync(party.Id, p => p.RemoveContact(contactId), CancellationToken.None);

        var svc3 = CreateService();
        var final = await svc3.GetAsync(party.Id, CancellationToken.None);
        Assert.Empty(final.Contacts);
    }

    [Fact]
    public async Task SetActiveAsync_False_ExcludedFromSearch()
    {
        var svc = CreateService();
        var party = await svc.CreateAsync(Input("RS", "Rossi Serramenti"), CancellationToken.None);

        await svc.SetActiveAsync(party.Id, false, CancellationToken.None);

        var active = await svc.SearchAsync(null, PartyRoleFilter.All, false, CancellationToken.None);
        Assert.Empty(active);

        var all = await svc.SearchAsync(null, PartyRoleFilter.All, true, CancellationToken.None);
        Assert.Single(all);
    }

    [Fact]
    public async Task PaymentTermService_CreateAndAssign()
    {
        var ptSvc = CreatePaymentTermService();
        var term = await ptSvc.CreateAsync("RB30", "Ricevuta bancaria 30 gg", CancellationToken.None);

        var svc = CreateService();
        var party = await svc.CreateAsync(Input("RS", "Rossi Serramenti"), CancellationToken.None);

        await svc.SaveAddressesAndContactsAsync(party.Id, p => p.SetPaymentTerm(term.Id), CancellationToken.None);

        var svc2 = CreateService();
        var reloaded = await svc2.GetAsync(party.Id, CancellationToken.None);
        Assert.Equal(term.Id, reloaded.PaymentTermId);
    }
}
