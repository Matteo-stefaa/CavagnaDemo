using CavagnaDemo.Data;
using CavagnaDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Services;

public class ProductService
{
    private readonly CavagnaDbContext _db;

    public ProductService(CavagnaDbContext db)
    {
        _db = db;
    }

    public async Task<List<Product>> GetAllProducts()
    {
        return await _db.Products.Include(p => p.Category).ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<List<Product>> GetActiveProductsAsync()
    {
        return await _db.Products
            .Include(p => p.Category)
            .Where(p => p.Attivo)
            .ToListAsync();
    }

    public async Task<List<Product>> GetProductsForQuote(List<int> productIds)
    {
        return await _db.Products
            .Where(p => productIds.Contains(p.Id) && p.Attivo)
            .ToListAsync();
    }

    public async Task<bool> CheckStockForOrderAsync(int productId, int requestedQty)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return false;
        return product.Stock >= requestedQty;
    }

    public async Task<Product> CreateProduct(Product product)
    {
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return product;
    }

    public async Task<bool> UpdateProduct(Product product)
    {
        var exists = await _db.Products.AnyAsync(p => p.Id == product.Id);
        if (!exists) return false;

        _db.Products.Update(product);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteProduct(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return false;
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Product>> SearchByName(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var q = query.ToLower();
        return await _db.Products
            .Where(p => p.Nome.ToLower().Contains(q))
            .ToListAsync();
    }

    public async Task<List<Product>> GetLowStockProducts(int threshold)
    {
        return await _db.Products
            .Include(p => p.Category)
            .Where(p => p.Attivo && p.Stock < threshold)
            .OrderBy(p => p.Stock)
            .ToListAsync();
    }
}
