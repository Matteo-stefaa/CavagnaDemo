using CavagnaDemo.Data;
using CavagnaDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Services;

public class CategoryService
{
    private readonly CavagnaDbContext _db;

    public CategoryService(CavagnaDbContext db)
    {
        _db = db;
    }

    public async Task<List<Category>> GetAllCategories()
    {
        return await _db.Categories.Include(c => c.Products).ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Category> CreateCategory(Category category)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return category;
    }

    public async Task<bool> UpdateCategory(Category category)
    {
        var existing = await _db.Categories.FindAsync(category.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Name = category.Name;
        existing.Description = category.Description;
        return await _db.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteCategory(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null)
        {
            return false;
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return true;
    }
}