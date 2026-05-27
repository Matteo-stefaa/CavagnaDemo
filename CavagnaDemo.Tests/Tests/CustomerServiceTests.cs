using CavagnaDemo.Models;
using CavagnaDemo.Services;
using CavagnaDemo.Tests.Helpers;

namespace CavagnaDemo.Tests.Tests;

public class CustomerServiceTests
{
    [Fact]
    public async Task GetAllAsync_EmptyDb_ReturnsEmpty()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);

        var result = await svc.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task CreateAsync_SetsDataRegistrazioneAndPersists()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);

        var created = await svc.CreateAsync(new Customer
        {
            RagioneSociale = "Azienda SRL",
            PartitaIVA = "98765432101"
        });

        Assert.True(created.Id > 0);
        Assert.NotEqual(default, created.DataRegistrazione);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsCustomer()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);
        var created = await TestSeeder.SeedCustomer(db);

        var result = await svc.GetByIdAsync(created.Id);

        Assert.NotNull(result);
        Assert.Equal("Azienda Test SRL", result.RagioneSociale);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);

        var result = await svc.GetByIdAsync(9999);

        Assert.Null(result);
    }

    [Fact]
    public async Task FindByPartitaIVAAsync_Match_ReturnsCustomer()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);
        await TestSeeder.SeedCustomer(db);

        var result = await svc.FindByPartitaIVAAsync("12345678901");

        Assert.NotNull(result);
        Assert.Equal("12345678901", result.PartitaIVA);
    }

    [Fact]
    public async Task FindByPartitaIVAAsync_NoMatch_ReturnsNull()
    {
        await using var db = DbContextFactory.Create();
        var svc = new CustomerService(db);

        var result = await svc.FindByPartitaIVAAsync("00000000000");

        Assert.Null(result);
    }
}
