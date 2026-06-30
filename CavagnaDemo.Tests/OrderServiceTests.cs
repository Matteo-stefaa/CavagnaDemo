using CavagnaDemo.Data;
using CavagnaDemo.Models;
using CavagnaDemo.Services;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Tests;

public class OrderServiceTests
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
    public async Task Bug03_CreateOrder_QuantitaSuperioreaStock_StockDiventaNegativo()
    {
        // CRITICAL — OrderService.cs:52-54
        // CreateOrder scala lo stock senza verificare la disponibilità.
        // Stock = 3, ordine qty = 10 → stock diventa -7.
        using var db = CreateDb();

        var cat = new Category { Name = "Cat", Description = "" };
        db.Categories.Add(cat);
        var product = new Product
        {
            Codice = "BUG-03",
            Nome = "Prodotto Bug03",
            Prezzo = 50f,
            Stock = 3,
            CategoryId = cat.Id,
            Attivo = true
        };
        db.Products.Add(product);
        var customer = new Customer
        {
            RagioneSociale = "Azienda Bug03",
            PartitaIVA = "00000000001",
            Email = "bug03@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var svc = new OrderService(db);
        var items = new List<OrderItem>
        {
            new OrderItem { ProductId = product.Id, Quantity = 10, UnitPrice = 50m, Discount = 0 }
        };

        await svc.CreateOrder(customer.Id, items);

        var updated = await db.Products.FindAsync(product.Id);
        Assert.True(updated!.Stock >= 0,
            $"Bug03: stock negativo ({updated.Stock}) — CreateOrder non verifica disponibilità prima di scalare.");
    }

    [Fact]
    public void Bug02_GetOrdersByCustomer_DeveEssereAsync_PerEvitareDeadlock()
    {
        // CRITICAL — OrderService.cs:91-98
        // Metodo sincrono che chiama .Result su ToListAsync():
        // deadlock garantito in ASP.NET Core con SynchronizationContext.
        var method = typeof(OrderService).GetMethod(nameof(OrderService.GetOrdersByCustomer));
        Assert.NotNull(method);

        var isTaskBased = typeof(Task).IsAssignableFrom(method!.ReturnType);
        Assert.True(isTaskBased,
            $"Bug02: GetOrdersByCustomer ritorna {method.ReturnType.Name} usando .Result — " +
            "deve ritornare Task<List<Order>> per evitare deadlock.");
    }

    [Fact]
    public async Task Bug10_CreateOrder_ScontoAssoluto_LineTotalNegativo()
    {
        // MEDIUM — OrderService.cs:49
        // Discount è un valore assoluto senza validazione: può superare UnitPrice*Quantity.
        // 10€ articolo con sconto 1000€ → LineTotal = -990.
        using var db = CreateDb();

        var cat = new Category { Name = "Cat", Description = "" };
        db.Categories.Add(cat);
        var product = new Product
        {
            Codice = "BUG-10",
            Nome = "Prodotto Bug10",
            Prezzo = 10f,
            Stock = 100,
            CategoryId = cat.Id,
            Attivo = true
        };
        db.Products.Add(product);
        var customer = new Customer
        {
            RagioneSociale = "Azienda Bug10",
            PartitaIVA = "00000000002",
            Email = "bug10@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var svc = new OrderService(db);
        var items = new List<OrderItem>
        {
            new OrderItem { ProductId = product.Id, Quantity = 1, UnitPrice = 10m, Discount = 1000m }
        };

        var order = await svc.CreateOrder(customer.Id, items);

        Assert.True(order.Items[0].LineTotal >= 0,
            $"Bug10: LineTotal negativo ({order.Items[0].LineTotal}) — Discount {1000m} supera il totale riga {10m}. Manca validazione.");
    }

    [Fact]
    public async Task Bug08a_CancelOrder_OrdineConsegnato_NonDeveConsentire()
    {
        // MEDIUM — OrderService.cs:63-80
        // CancelOrder non verifica lo stato corrente:
        // un ordine già Consegnato viene annullato senza vincoli.
        using var db = CreateDb();

        var customer = new Customer
        {
            RagioneSociale = "Azienda Bug08a",
            PartitaIVA = "00000000003",
            Email = "bug08a@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var order = new Order
        {
            CustomerId = customer.Id,
            NumeroOrdine = "ORD-BUG08A",
            Stato = "Consegnato",
            Totale = 100m
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var svc = new OrderService(db);
        var result = await svc.CancelOrder(order.Id);

        Assert.False(result,
            "Bug08a: CancelOrder ritorna true su ordine Consegnato — manca validazione stato.");
    }

    [Fact]
    public async Task Bug09_MarkAsShipped_OrdineAnnullato_NonDeveConsentire()
    {
        // MEDIUM — OrderService.cs:82-89
        // MarkAsShipped non verifica lo stato corrente:
        // un ordine Annullato viene marcato Spedito.
        using var db = CreateDb();

        var customer = new Customer
        {
            RagioneSociale = "Azienda Bug09",
            PartitaIVA = "00000000004",
            Email = "bug09@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var order = new Order
        {
            CustomerId = customer.Id,
            NumeroOrdine = "ORD-BUG09",
            Stato = "Annullato",
            Totale = 50m
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var svc = new OrderService(db);
        var result = await svc.MarkAsShipped(order.Id);

        Assert.False(result,
            "Bug09: MarkAsShipped ritorna true su ordine Annullato — manca validazione stato.");
    }

    // ────────────────────────────────────────────────────────────
    // TEST FUNZIONALI (devono passare)
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateOrder_ScalaStockProdotto()
    {
        // Arrange
        using var db = CreateDb();

        var category = new Category { Name = "Test", Description = "" };
        db.Categories.Add(category);

        var product = new Product
        {
            Codice = "RG-ARG-200",
            Nome = "Riduttore argon 200 bar",
            Prezzo = 145.00f,
            Stock = 22,
            CategoryId = category.Id,
            Attivo = true
        };
        db.Products.Add(product);

        var customer = new Customer
        {
            RagioneSociale = "Officina Test SRL",
            PartitaIVA = "01234567890",
            Email = "test@test.it"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var service = new OrderService(db);
        var items = new List<OrderItem>
        {
            new OrderItem
            {
                ProductId = product.Id,
                Quantity = 5,
                UnitPrice = 145.00m,
                Discount = 0
            }
        };

        // Act
        await service.CreateOrder(customer.Id, items);

        // Assert
        var productAggiornato = await db.Products.FindAsync(product.Id);
        Assert.Equal(17, productAggiornato!.Stock); // 22 - 5 = 17
    }
}