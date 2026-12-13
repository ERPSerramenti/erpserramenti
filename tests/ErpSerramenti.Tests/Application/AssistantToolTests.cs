using System.Text.Json;
using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Tests.Infrastructure;
using Microsoft.Extensions.AI;
using Xunit;

namespace ErpSerramenti.Tests.Application;

/// <summary>
/// Test per gli strumenti dell'assistente AI relativi ai clienti.
/// </summary>
public class AssistantToolTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    /// <summary>
    /// Libera le risorse del database di test.
    /// </summary>
    public void Dispose() => _db.Dispose();

    private CustomerTools CreateCustomerTools() =>
        new(new PartyService(new PartyRepository(_db.CreateContext())));

    /// <summary>
    /// Verifica che il registro lanci un'eccezione in presenza di nomi duplicati.
    /// </summary>
    [Fact]
    public async Task Registry_ThrowsOnDuplicateNames()
    {
        var provider = new FakeProvider(
            new AssistantTool(AIFunctionFactory.Create(() => 1, "a"), AssistantToolKind.Read, "x"),
            new AssistantTool(AIFunctionFactory.Create(() => 2, "a"), AssistantToolKind.Read, "y"));

        Assert.Throws<InvalidOperationException>(() => new AssistantToolRegistry([provider]));

        await Task.CompletedTask;
    }

    /// <summary>
    /// Verifica il filtraggio per area e la ricerca per nome strumento.
    /// </summary>
    [Fact]
    public async Task Registry_ForAreasAndFind()
    {
        var provider = new FakeProvider(
            new AssistantTool(AIFunctionFactory.Create(() => 1, "a"), AssistantToolKind.Read, "clienti"),
            new AssistantTool(AIFunctionFactory.Create(() => 2, "b"), AssistantToolKind.Write, "vendite"));

        var registry = new AssistantToolRegistry([provider]);

        var clientiTools = registry.ForAreas(["CLIENTI"]).ToList();
        Assert.Single(clientiTools!);
        Assert.Equal("a", clientiTools[0].Name);

        var toolB = registry.Find("b");
        Assert.NotNull(toolB);
        Assert.True(toolB!.RequiresConfirmation);

        Assert.Null(registry.Find("x"));

        await Task.CompletedTask;
    }

    /// <summary>
    /// Verifica che gli strumenti di scrittura richiedano conferma e quelli di lettura no.
    /// </summary>
    [Fact]
    public async Task CustomerTools_WriteToolsRequireConfirmation()
    {
        var tools = CreateCustomerTools();
        var allTools = tools.GetTools().ToList();

        var search = allTools.Single(t => t.Function.Name == "search_customers");
        Assert.Equal(AssistantToolKind.Read, search.Kind);

        var create = allTools.Single(t => t.Function.Name == "create_customer");
        Assert.Equal(AssistantToolKind.Write, create.Kind);

        var update = allTools.Single(t => t.Function.Name == "update_customer");
        Assert.Equal(AssistantToolKind.Write, update.Kind);

        await Task.CompletedTask;
    }

    /// <summary>
    /// Verifica la creazione di un cliente e la successiva ricerca tramite testo.
    /// </summary>
    [Fact]
    public async Task CreateCustomer_ThenSearch_FindsIt()
    {
        var tools = CreateCustomerTools();
        var allTools = tools.GetTools();

        var createFn = allTools.Single(t => t.Function.Name == "create_customer").Function;
        await createFn.InvokeAsync(new AIFunctionArguments
        {
            ["code"] = "RS",
            ["name"] = "Rossi Serramenti",
            ["vatNumber"] = "01234567890"
        }, CancellationToken.None);

        var searchFn = allTools.Single(t => t.Function.Name == "search_customers").Function;
        var result = await searchFn.InvokeAsync(new AIFunctionArguments
        {
            ["text"] = "rossi"
        }, CancellationToken.None);

        var customers = ((JsonElement)result!).Deserialize<List<CustomerSummary>>(AIJsonUtilities.DefaultOptions)!;
        Assert.Single(customers);
        Assert.Equal("RS", customers[0].Code);
        Assert.Equal("01234567890", customers[0].VatNumber);
    }

    /// <summary>
    /// Verifica che l'aggiornamento modifichi solo i campi specificati.
    /// </summary>
    [Fact]
    public async Task UpdateCustomer_ChangesOnlyGivenFields()
    {
        var tools = CreateCustomerTools();
        var allTools = tools.GetTools();

        var createFn = allTools.Single(t => t.Function.Name == "create_customer").Function;
        await createFn.InvokeAsync(new AIFunctionArguments
        {
            ["code"] = "RS",
            ["name"] = "Rossi Serramenti",
            ["vatNumber"] = "01234567890"
        }, CancellationToken.None);

        var searchFn = allTools.Single(t => t.Function.Name == "search_customers").Function;
        var searchResult = await searchFn.InvokeAsync(new AIFunctionArguments
        {
            ["text"] = "rossi"
        }, CancellationToken.None);

        var customers = ((JsonElement)searchResult!).Deserialize<List<CustomerSummary>>(AIJsonUtilities.DefaultOptions);
        var created = Assert.Single(customers!);

        var updateFn = allTools.Single(t => t.Function.Name == "update_customer").Function;
        await updateFn.InvokeAsync(new AIFunctionArguments
        {
            ["id"] = created.Id,
            ["phone"] = "0123 456"
        }, CancellationToken.None);

        var updatedResult = await searchFn.InvokeAsync(new AIFunctionArguments
        {
            ["text"] = "rossi"
        }, CancellationToken.None);

        var updatedCustomers = ((JsonElement)updatedResult!).Deserialize<List<CustomerSummary>>(AIJsonUtilities.DefaultOptions);
        var updated = Assert.Single(updatedCustomers!);
        Assert.Equal("Rossi Serramenti", updated.Name);
        Assert.Equal("0123 456", updated.Phone);
    }

    private sealed class FakeProvider(params AssistantTool[] tools) : IAssistantToolProvider
    {
        /// <summary>
        /// Restituisce gli strumenti registrati nel provider finto.
        /// </summary>
        public IEnumerable<AssistantTool> GetTools() => tools;
    }
}
