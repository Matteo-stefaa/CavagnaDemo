using CavagnaDemo.Models;
using CavagnaDemo.Services;
using CavagnaDemo.Tests.Helpers;

namespace CavagnaDemo.Tests.Tests;

public class ProductServiceTests
{
    [Fact]
    public async Task GetAllProducts_EmptyDb_ReturnsEmpty()
    {
        await using var db = DbContextFactory.Create();
        var svc = new ProductService(db);

        var result = await svc.GetAllProducts();

        Assert.Empty(result);
    }

    [Fact]
    public async Task CreateProduct_ThenGetAll_ContainsProduct()
    {
        await using var db = DbContextFactory.Create();
        var cat = await TestSeeder.SeedCategory(db);
        var svc = new ProductService(db);

        await svc.CreateProduct(new Product
        {
            Codice = "P-001",
            Nome = "Valvola Test",
            Prezzo = 50f,
            Stock = 10,
            CategoryId = cat.Id,
            Attivo = true
        });

        var result = await svc.GetAllProducts();
        Assert.Single(result);
        Assert.Equal("Valvola Test", result[0].Nome);
    }

    [Fact]
    public async Task LoadActiveProducts_ReturnsOnlyActive()
    {
        await using var db = DbContextFactory.Create();
        var cat = await TestSeeder.SeedCategory(db);
        var svc = new ProductService(db);

        await svc.CreateProduct(new Product { Codice = "A", Nome = "Attivo", Prezzo = 10f, Stock = 5, CategoryId = cat.Id, Attivo = true });
        await svc.CreateProduct(new Product { Codice = "B", Nome = "Inattivo", Prezzo = 10f, Stock = 5, CategoryId = cat.Id, Attivo = false });

        var result = await svc.LoadActiveProducts();

        Assert.Single(result);
        Assert.True(result[0].Attivo);
    }

    [Fact]
    public async Task SearchByName_MatchingQuery_ReturnsProducts()
    {
        await using var db = DbContextFactory.Create();
        var cat = await TestSeeder.SeedCategory(db);
        var svc = new ProductService(db);

        await svc.CreateProduct(new Product { Codice = "R1", Nome = "Regolatore di pressione", Prezzo = 100f, Stock = 5, CategoryId = cat.Id, Attivo = true });
        await svc.CreateProduct(new Product { Codice = "V1", Nome = "Valvola sferica", Prezzo = 30f, Stock = 5, CategoryId = cat.Id, Attivo = true });

        var result = await svc.SearchByName("Regolatore");

        Assert.Single(result);
        Assert.Contains("Regolatore", result[0].Nome);
    }

    [Fact]
    public async Task SearchByName_NoMatch_ReturnsEmpty()
    {
        await using var db = DbContextFactory.Create();
        var cat = await TestSeeder.SeedCategory(db);
        var svc = new ProductService(db);
        await svc.CreateProduct(new Product { Codice = "V1", Nome = "Valvola", Prezzo = 30f, Stock = 5, CategoryId = cat.Id, Attivo = true });

        var result = await svc.SearchByName("XYZ");

        Assert.Empty(result);
    }

    [Fact]
    public async Task CheckStockForOrder_SufficientStock_ReturnsTrue()
    {
        await using var db = DbContextFactory.Create();
        var product = await TestSeeder.SeedProduct(db, (await TestSeeder.SeedCategory(db)).Id);
        var svc = new ProductService(db);

        var result = svc.CheckStockForOrder(product.Id, 10);

        Assert.True(result);
    }

    [Fact]
    public async Task CheckStockForOrder_InsufficientStock_ReturnsFalse()
    {
        await using var db = DbContextFactory.Create();
        var cat = await TestSeeder.SeedCategory(db);
        var svc = new ProductService(db);
        await svc.CreateProduct(new Product { Codice = "S1", Nome = "Scarso", Prezzo = 10f, Stock = 2, CategoryId = cat.Id, Attivo = true });
        var product = (await svc.GetAllProducts())[0];

        var result = svc.CheckStockForOrder(product.Id, 100);

        Assert.False(result);
    }

    [Fact]
    public async Task DeleteProduct_Existing_ReturnsTrueAndRemoves()
    {
        await using var db = DbContextFactory.Create();
        var product = await TestSeeder.SeedProduct(db, (await TestSeeder.SeedCategory(db)).Id);
        var svc = new ProductService(db);

        var deleted = await svc.DeleteProduct(product.Id);
        var all = await svc.GetAllProducts();

        Assert.True(deleted);
        Assert.Empty(all);
    }

    [Fact]
    public async Task DeleteProduct_NonExisting_ReturnsFalse()
    {
        await using var db = DbContextFactory.Create();
        var svc = new ProductService(db);

        var result = await svc.DeleteProduct(9999);

        Assert.False(result);
    }
}
