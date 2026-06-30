using CavagnaDemo.Models;
using CavagnaDemo.Services;

namespace CavagnaDemo.Api;

public record LowStockItem(int Id, string Codice, string Nome, int Stock, string Categoria);

public record CreateProductRequest(
    string Codice,
    string Nome,
    string? Descrizione,
    float Prezzo,
    int Stock,
    int CategoryId
);

public record UpdateProductRequest(
    string Codice,
    string Nome,
    string? Descrizione,
    float Prezzo,
    int Stock,
    int CategoryId,
    bool Attivo
);

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", async (ProductService svc) =>
        {
            var products = await svc.GetAllProducts();
            var dto = products.Select(p => new
            {
                p.Id,
                p.Codice,
                p.Nome,
                p.Descrizione,
                p.Prezzo,
                p.Stock,
                p.Attivo,
                Categoria = p.Category?.Name ?? ""
            });
            return Results.Ok(dto);
        });

        group.MapGet("/{id:int}", async (int id, ProductService svc) =>
        {
            var p = await svc.GetByIdAsync(id);
            return p is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    p.Id,
                    p.Codice,
                    p.Nome,
                    p.Descrizione,
                    p.Prezzo,
                    p.Stock,
                    p.Attivo,
                    Categoria = p.Category?.Name ?? ""
                });
        });

        group.MapGet("/active", async (ProductService svc) =>
        {
            var list = await svc.GetActiveProductsAsync();
            return Results.Ok(list);
        });

        group.MapGet("/low-stock", async (ProductService svc, int threshold = 10) =>
        {
            if (threshold <= 0)
            {
                return Results.BadRequest("threshold deve essere maggiore di zero");
            }

            if (threshold > 1000)
            {
                return Results.BadRequest("threshold non può superare 1000");
            }

            var items = await svc.GetLowStockProducts(threshold);
            var dto = items.Select(p => new LowStockItem(p.Id, p.Codice, p.Nome, p.Stock, p.Category?.Name ?? ""))
                           .ToList();
            return Results.Ok(dto);
        });

        group.MapGet("/search", async (string? q, ProductService svc) =>
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return Results.BadRequest("Il parametro 'q' è obbligatorio");
            }

            var results = await svc.SearchByName(q);
            return Results.Ok(results);
        });

        group.MapPost("/", async (CreateProductRequest req, ProductService svc) =>
        {
            var product = new Product
            {
                Codice = req.Codice,
                Nome = req.Nome,
                Descrizione = req.Descrizione,
                Prezzo = req.Prezzo,
                Stock = req.Stock,
                CategoryId = req.CategoryId,
                Attivo = true
            };
            var created = await svc.CreateProduct(product);
            return Results.Created($"/api/products/{created.Id}", created);
        });

        group.MapPut("/{id:int}", async (int id, UpdateProductRequest req, ProductService svc) =>
        {
            var product = new Product
            {
                Id = id,
                Codice = req.Codice,
                Nome = req.Nome,
                Descrizione = req.Descrizione,
                Prezzo = req.Prezzo,
                Stock = req.Stock,
                CategoryId = req.CategoryId,
                Attivo = req.Attivo
            };
            var ok = await svc.UpdateProduct(product);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        group.MapDelete("/{id:int}", async (int id, ProductService svc) =>
        {
            var ok = await svc.DeleteProduct(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        // Endpoint speciale che calcola il prezzo IVA inclusa
        group.MapGet("/{id:int}/price-with-vat", async (int id, ProductService svc) =>
        {
            var p = await svc.GetByIdAsync(id);
            if (p is null)
            {
                return Results.NotFound();
            }

            var prezzoIva = PricingHelper.CalcolaConIVA(p.Prezzo);
            return Results.Ok(new { p.Id, p.Codice, p.Nome, Prezzo = p.Prezzo, PrezzoIvaInclusa = prezzoIva });
        });
    }
}