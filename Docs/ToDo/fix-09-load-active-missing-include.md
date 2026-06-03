# Spec: Fix #9 — `LoadActiveProducts` non include `Category`

## Priorità: P3 — Media / Qualità del codice

## Obiettivo

Rendere `LoadActiveProducts` (o `GetActiveProductsAsync` dopo Fix #8) coerente con gli altri metodi del service che includono la navigation property `Category`, prevenendo `NullReferenceException` nei chiamanti che accedono a `p.Category.Name`.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Aggiungere `.Include(p => p.Category)` |

---

## Problema attuale

```csharp
public async Task<List<Product>> LoadActiveProducts()
{
    return await _db.Products.Where(p => p.Attivo).ToListAsync();
}
```

`GetAllProducts` e `GetLowStockProducts` includono entrambe `Category`. `LoadActiveProducts` no — incoerenza che può causare `NullReferenceException` quando il chiamante accede a `p.Category?.Name`.

---

## Fix

```csharp
public async Task<List<Product>> GetActiveProductsAsync()
{
    return await _db.Products
        .Include(p => p.Category)
        .Where(p => p.Attivo)
        .ToListAsync();
}
```

Il nome aggiornato (`GetActiveProductsAsync`) presuppone Fix #8 già applicato. Se Fix #8 non è ancora applicato, il nome rimane `LoadActiveProducts`.

---

## Vincoli

1. Solo aggiunta di `.Include` — nessuna modifica al filtro `Attivo` o all'ordinamento.
2. Non aggiungere altri `Include` (es. `QuoteItems`) — solo `Category`.

---

## Definizione di fatto

- [ ] `GET /api/products/active` restituisce prodotti con campo `categoria` popolato
- [ ] Nessuna `NullReferenceException` su `p.Category.Name` nei chiamanti esistenti
- [ ] `dotnet build` senza errori
