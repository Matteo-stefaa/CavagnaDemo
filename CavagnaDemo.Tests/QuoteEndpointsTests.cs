using CavagnaDemo.Data;
using CavagnaDemo.Models;
using CavagnaDemo.Services;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Tests;

public class QuoteEndpointsTests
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
    public async Task Bug01_CreateQuote_ProdottoNonEsistente_NonDeveLanciareNullRef()
    {
        // CRITICAL — QuoteEndpoints.cs:37
        // POST /api/quotes con un ProductId inesistente:
        //   product = await productSvc.GetByIdAsync(r.ProductId)  → null
        //   PrezzoUnitario = (decimal)product.Prezzo               → NullReferenceException → HTTP 500
        //
        // Comportamento atteso: errore gestito (HTTP 400/404), nessuna eccezione non catturata.
        // Questo test riproduce la stessa sequenza di codice dell'endpoint.
        using var db = CreateDb();
        var productSvc = new ProductService(db);
        var quoteSvc = new QuoteService(db);

        var customer = new Customer
        {
            RagioneSociale = "Test SRL",
            PartitaIVA = "00000000005",
            Email = "bug01@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var ex = await Record.ExceptionAsync(async () =>
        {
            var righe = new List<QuoteItem>();

            // ProductId 9999 non esiste nel DB
            var product = await productSvc.GetByIdAsync(9999);

            // Riproduce esattamente QuoteEndpoints.cs:33-39:
            // nessun null-check prima di accedere a product.Prezzo
            righe.Add(new QuoteItem
            {
                ProductId = 9999,
                Quantita = 1,
                PrezzoUnitario = (decimal)product!.Prezzo, // ← bug: NullReferenceException
                ScontoPercentuale = 0
            });

            await quoteSvc.CreaPreventivo(customer.Id, righe);
        });

        Assert.Null(ex);
        // FAILS: ex è NullReferenceException
        // L'endpoint deve validare che il prodotto esista prima di accedere a .Prezzo
    }
}