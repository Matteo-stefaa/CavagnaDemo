using CavagnaDemo.Models;
using CavagnaDemo.Services;

namespace CavagnaDemo.Api;

public record CreateCategoryRequest(string Name, string? Description);
public record UpdateCategoryRequest(string Name, string? Description);

public static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/categories").WithTags("Categories");

        group.MapGet("/", async (CategoryService svc) =>
        {
            var items = await svc.GetAllCategories();
            var dto = items.Select(c => new
            {
                c.Id,
                c.Name,
                c.Description,
                ProductCount = c.Products.Count
            });
            return Results.Ok(dto);
        });

        group.MapGet("/{id:int}", async (int id, CategoryService svc) =>
        {
            var c = await svc.GetByIdAsync(id);
            return c is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    c.Id,
                    c.Name,
                    c.Description,
                    Products = c.Products.Select(p => new { p.Id, p.Codice, p.Nome, p.Attivo })
                });
        });

        group.MapPost("/", async (CreateCategoryRequest req, CategoryService svc) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name))
            {
                return Results.BadRequest("Name è obbligatorio");
            }

            var category = new Category { Name = req.Name, Description = req.Description };
            var created = await svc.CreateCategory(category);
            return Results.Created($"/api/categories/{created.Id}", new { created.Id, created.Name, created.Description });
        });

        group.MapPut("/{id:int}", async (int id, UpdateCategoryRequest req, CategoryService svc) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name))
            {
                return Results.BadRequest("Name è obbligatorio");
            }

            var category = new Category { Id = id, Name = req.Name, Description = req.Description };
            var ok = await svc.UpdateCategory(category);
            return ok ? Results.NoContent() : Results.NotFound();
        });

        group.MapDelete("/{id:int}", async (int id, CategoryService svc) =>
        {
            var ok = await svc.DeleteCategory(id);
            return ok ? Results.NoContent() : Results.NotFound();
        });
    }
}