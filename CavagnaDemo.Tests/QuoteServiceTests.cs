using CavagnaDemo.Data;
using CavagnaDemo.Models;
using CavagnaDemo.Services;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Tests;

public class QuoteServiceTests
{
    private CavagnaDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CavagnaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CavagnaDbContext(options);
    }

    // ────────────────────────────────────────────────────────────
    // TEST REGRESSIONE BUG — devono FALLIRE finché i bug non sono corretti
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Bug08b_AggiornaStato_StatoArbitrario_DeveRifiutare()
    {
        // MEDIUM — QuoteService.cs:65-72
        // AggiornaStato accetta qualsiasi stringa senza validare la state machine:
        // Bozza → Inviato → Accettato / Rifiutato.
        using var db = CreateDb();

        var customer = new Customer
        {
            RagioneSociale = "GasTech SpA",
            PartitaIVA = "11111111111",
            Email = "bug08b@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var svc = new QuoteService(db);
        var quote = await svc.CreaPreventivo(customer.Id, new List<QuoteItem>());

        var result = await svc.AggiornaStato(quote.Id, "STATO_COMPLETAMENTE_INVENTATO");

        Assert.False(result,
            "Bug08b: AggiornaStato accetta stati arbitrari — manca validazione contro [Bozza, Inviato, Accettato, Rifiutato].");
    }

    [Fact]
    public async Task Bug06_CalculateTotal_IgnoraScontoTotale_RisultatoDiversoDaTotalePreventivo()
    {
        // HIGH — QuoteService.cs:75-84
        // CalculateTotal non applica ScontoTotale, a differenza di CreaPreventivo.
        // 10 × 100€, sconto riga 10% → 900€
        // CreaPreventivo applica sconto globale 5% → 855€ × 1.22 = 1043.10€
        // CalculateTotal ignora sconto globale    → 900€ × 1.22 = 1098.00€
        using var db = CreateDb();

        var cat = new Category { Name = "Cat", Description = "" };
        db.Categories.Add(cat);
        var product = new Product
        {
            Codice = "BUG-06",
            Nome = "Prodotto Bug06",
            Prezzo = 100f,
            Stock = 50,
            CategoryId = cat.Id,
            Attivo = true
        };
        db.Products.Add(product);
        var customer = new Customer
        {
            RagioneSociale = "Azienda Bug06",
            PartitaIVA = "22222222222",
            Email = "bug06@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var svc = new QuoteService(db);
        var righe = new List<QuoteItem>
        {
            new QuoteItem
            {
                ProductId = product.Id, Quantita = 10,
                PrezzoUnitario = 100m, ScontoPercentuale = 10m
            }
        };

        var quote = await svc.CreaPreventivo(customer.Id, righe, scontoTotale: 5m);
        var calcolato = svc.CalculateTotal(quote);

        Assert.Equal(quote.Totale, calcolato);
        // FAILS: quote.Totale = 1043.10, calcolato = 1098.00
        // CalculateTotal hardcoda 1.22 e ignora ScontoTotale
    }

    // ────────────────────────────────────────────────────────────
    // TEST FUNZIONALI (devono passare)
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreaPreventivo_ScontoRigaEScontoTotale_TotaleCorretto()
    {
        // Arrange
        using var db = CreateDb();

        var category = new Category { Name = "Test", Description = "" };
        db.Categories.Add(category);

        var product = new Product
        {
            Codice = "RG-ARG-200",
            Nome = "Riduttore argon 200 bar",
            Prezzo = 100.00f,
            Stock = 50,
            CategoryId = category.Id,
            Attivo = true
        };
        db.Products.Add(product);

        var customer = new Customer
        {
            RagioneSociale = "GasTech SpA",
            PartitaIVA = "09876543210",
            Email = "ordini@gastech.com"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var service = new QuoteService(db);

        // 10 pezzi x 100€ = 1000€
        // sconto riga 10% → subtotale riga = 900€
        // sconto totale 5% → 900 * 0.95 = 855€
        // IVA 22% → 855 * 1.22 = 1043.10€
        var righe = new List<QuoteItem>
        {
            new QuoteItem
            {
                ProductId = product.Id,
                Quantita = 10,
                PrezzoUnitario = 100.00m,
                ScontoPercentuale = 10m
            }
        };

        // Act
        var quote = await service.CreaPreventivo(customer.Id, righe, scontoTotale: 5m);

        // Assert — con sconto riga 10% + sconto totale 5% + IVA 22%
        var atteso = 1043.10m;
        Assert.Equal(atteso, quote.Totale); // FALLISCE: ScontoTotale ignorato, Totale = 1098€
    }
}