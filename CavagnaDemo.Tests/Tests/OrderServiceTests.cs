using CavagnaDemo.Models;
using CavagnaDemo.Services;
using CavagnaDemo.Tests.Helpers;

namespace CavagnaDemo.Tests.Tests;

public class OrderServiceTests
{
    private async Task<(int customerId, int productId)> SeedPrerequisites(CavagnaDemo.Data.CavagnaDbContext db)
    {
        var cat = await TestSeeder.SeedCategory(db);
        var customer = await TestSeeder.SeedCustomer(db);
        var product = await TestSeeder.SeedProduct(db, cat.Id);
        return (customer.Id, product.Id);
    }

    [Fact]
    public async Task CreateOrder_ValidData_StatoIsConfermato()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new OrderService(db);

        var items = new List<OrderItem>
        {
            new() { ProductId = productId, Quantity = 2, UnitPrice = 100m, Discount = 0m }
        };

        var order = await svc.CreateOrder(customerId, items);

        Assert.Equal("Confermato", order.Stato);
        Assert.True(order.Id > 0);
        Assert.NotEmpty(order.NumeroOrdine);
    }

    [Fact]
    public async Task CreateOrder_TotaleIncludesVat()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new OrderService(db);

        var items = new List<OrderItem>
        {
            new() { ProductId = productId, Quantity = 1, UnitPrice = 1000m, Discount = 0m }
        };

        var order = await svc.CreateOrder(customerId, items);

        // LineTotal = 1000 - 0 = 1000; Totale = 1000 * 1.22 = 1220
        Assert.Equal(1220m, order.Totale);
    }

    [Fact]
    public async Task CancelOrder_ExistingOrder_ReturnsTrueAndSetsAnnullato()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new OrderService(db);
        var items = new List<OrderItem> { new() { ProductId = productId, Quantity = 1, UnitPrice = 50m, Discount = 0m } };
        var order = await svc.CreateOrder(customerId, items);

        var result = await svc.CancelOrder(order.Id);
        var updated = await svc.GetById(order.Id);

        Assert.True(result);
        Assert.Equal("Annullato", updated!.Stato);
    }

    [Fact]
    public async Task CancelOrder_NonExistingId_ReturnsFalse()
    {
        await using var db = DbContextFactory.Create();
        var svc = new OrderService(db);

        var result = await svc.CancelOrder(9999);

        Assert.False(result);
    }

    [Fact]
    public async Task MarkAsShipped_ExistingOrder_ReturnsTrueAndSetsSpedito()
    {
        await using var db = DbContextFactory.Create();
        var (customerId, productId) = await SeedPrerequisites(db);
        var svc = new OrderService(db);
        var items = new List<OrderItem> { new() { ProductId = productId, Quantity = 1, UnitPrice = 50m, Discount = 0m } };
        var order = await svc.CreateOrder(customerId, items);

        var result = await svc.MarkAsShipped(order.Id);
        var updated = await svc.GetById(order.Id);

        Assert.True(result);
        Assert.Equal("Spedito", updated!.Stato);
        Assert.NotNull(updated.DataSpedizione);
    }

    [Fact]
    public async Task MarkAsShipped_NonExistingId_ReturnsFalse()
    {
        await using var db = DbContextFactory.Create();
        var svc = new OrderService(db);

        var result = await svc.MarkAsShipped(9999);

        Assert.False(result);
    }

    [Fact]
    public async Task GetOrdersByCustomer_FiltersByCustomerId()
    {
        await using var db = DbContextFactory.Create();
        var (customer1Id, productId) = await SeedPrerequisites(db);
        var customer2 = await TestSeeder.SeedCustomer(db);
        var svc = new OrderService(db);

        var items = new List<OrderItem> { new() { ProductId = productId, Quantity = 1, UnitPrice = 50m, Discount = 0m } };
        await svc.CreateOrder(customer1Id, items);
        await svc.CreateOrder(customer2.Id, new List<OrderItem> { new() { ProductId = productId, Quantity = 1, UnitPrice = 50m, Discount = 0m } });

        var result = svc.GetOrdersByCustomer(customer1Id);

        Assert.Single(result);
        Assert.All(result, o => Assert.Equal(customer1Id, o.CustomerId));
    }
}
