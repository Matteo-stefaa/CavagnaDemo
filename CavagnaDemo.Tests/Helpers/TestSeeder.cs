using CavagnaDemo.Data;
using CavagnaDemo.Models;

namespace CavagnaDemo.Tests.Helpers;

public static class TestSeeder
{
    public static async Task<Category> SeedCategory(CavagnaDbContext db)
    {
        var cat = new Category { Name = "Test Category", Description = "Test" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();
        return cat;
    }

    public static async Task<Customer> SeedCustomer(CavagnaDbContext db)
    {
        var customer = new Customer
        {
            RagioneSociale = "Azienda Test SRL",
            PartitaIVA = "12345678901",
            Email = "test@test.com"
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer;
    }

    public static async Task<Product> SeedProduct(CavagnaDbContext db, int categoryId)
    {
        var product = new Product
        {
            Codice = "TEST-001",
            Nome = "Regolatore Test",
            Prezzo = 100f,
            Stock = 50,
            CategoryId = categoryId,
            Attivo = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
