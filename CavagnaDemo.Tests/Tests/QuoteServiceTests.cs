using CavagnaDemo.Models;
using CavagnaDemo.Services;
using CavagnaDemo.Tests.Helpers;

namespace CavagnaDemo.Tests.Tests;

public class QuoteServiceTests
{
    private async Task<(int customerId, int productId)> SeedPrerequisites(CavagnaDemo.Data.CavagnaDbContext db)
    {
        var cat = await TestSeeder.SeedCategory(db);
        var customer = await TestSeeder.SeedCustomer(db);
        var product = await TestSeeder.SeedProduct(db, cat.Id);
        return (customer.Id, product.Id);
    }

    [Fact]
    public async Task CreaPreventivo_SingleRow_StatoIsBozza()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new QuoteService(db);

        var righe = new List<QuoteItem>
        {
            new() { ProductId = productId, Quantita = 5, PrezzoUnitario = 100m, ScontoPercentuale = 0m }
        };

        var quote = await svc.CreaPreventivo(customerId, righe);

        Assert.Equal("Bozza", quote.Stato);
        Assert.True(quote.Id > 0);
        Assert.NotEmpty(quote.NumeroPreventivo);
    }

    [Fact]
    public async Task CreaPreventivo_KnownVatBug_Uses20PercentNot22()
    {
        // BUG DOCUMENTATO: CreaPreventivo usa 1.20m invece di 1.22m (PricingHelper.AddVat)
        // Questo test documenta il comportamento attuale, non lo corregge.
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new QuoteService(db);

        var righe = new List<QuoteItem>
        {
            new() { ProductId = productId, Quantita = 1, PrezzoUnitario = 1000m, ScontoPercentuale = 0m }
        };

        var quote = await svc.CreaPreventivo(customerId, righe);

        // Con IVA corretta al 22% sarebbe 1220; il bug produce 1200
        Assert.Equal(1200m, quote.Totale);
        Assert.NotEqual(1220m, quote.Totale);
    }

    [Fact]
    public async Task CreaPreventivo_WithLineDiscount_SubtotaleScaled()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new QuoteService(db);

        var righe = new List<QuoteItem>
        {
            new() { ProductId = productId, Quantita = 10, PrezzoUnitario = 100m, ScontoPercentuale = 10m }
        };

        var quote = await svc.CreaPreventivo(customerId, righe);

        // subtotale = 1000 - 10% = 900; totale con bug IVA 20% = 1080
        Assert.Equal(900m, quote.Righe[0].Subtotale);
        Assert.Equal(1080m, quote.Totale);
    }

    [Fact]
    public async Task AggiornaStato_ExistingQuote_ReturnsTrueAndUpdates()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new QuoteService(db);
        var righe = new List<QuoteItem> { new() { ProductId = productId, Quantita = 1, PrezzoUnitario = 50m } };
        var quote = await svc.CreaPreventivo(customerId, righe);

        var result = await svc.AggiornaStato(quote.Id, "Inviato");
        var updated = await svc.OttieniPreventivo(quote.Id);

        Assert.True(result);
        Assert.Equal("Inviato", updated!.Stato);
    }

    [Fact]
    public async Task AggiornaStato_NonExistingId_ReturnsFalse()
    {
        await using var db = DbContextFactory.Create();
        var svc = new QuoteService(db);

        var result = await svc.AggiornaStato(9999, "Inviato");

        Assert.False(result);
    }

    [Fact]
    public async Task CalculateTotal_MultipleRows_SumsSubtotaliWith22PctVat()
    {
        await using var db = DbContextFactory.Create();
        var svc = new QuoteService(db);

        // CalculateTotal lavora su un Quote in memoria, non richiede DB
        var quote = new Quote
        {
            Righe = new List<QuoteItem>
            {
                new() { Quantita = 2, PrezzoUnitario = 100m, ScontoPercentuale = 0m },
                new() { Quantita = 1, PrezzoUnitario = 200m, ScontoPercentuale = 10m }
            }
        };

        // riga 1: 200; riga 2: 200 - 20 = 180; totale righe = 380; + IVA 22% = 463.60
        var result = svc.CalculateTotal(quote);

        Assert.Equal(463.60m, result);
    }
}
