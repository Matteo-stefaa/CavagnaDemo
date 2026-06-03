# Spec: Fix #6 — `SearchByName` case-sensitive su SQLite

## Priorità: P2 — Alta severità

## Obiettivo

Rendere la ricerca per nome prodotto case-insensitive, in modo che "regolatore" trovi "Regolatore" e "REGOLATORE".

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Aggiungere `.ToLower()` nella clausola `Where` |

---

## Problema attuale

```csharp
public async Task<List<Product>> SearchByName(string query)
{
    return await _db.Products
        .Where(p => p.Nome.Contains(query))
        .ToListAsync();
}
```

Su SQLite, `Contains` è **case-sensitive** di default. Una ricerca con "regolatore" non restituisce prodotti con nome "Regolatore".

---

## Fix

```csharp
public async Task<List<Product>> SearchByName(string query)
{
    if (string.IsNullOrWhiteSpace(query)) return [];
    var q = query.ToLower();
    return await _db.Products
        .Where(p => p.Nome.ToLower().Contains(q))
        .ToListAsync();
}
```

Il guard su `IsNullOrWhiteSpace` è incluso per coerenza con Fix #7 — i due fix si applicano insieme sullo stesso metodo.

### Nota su EF Core + SQLite

`ToLower()` su EF Core con provider SQLite viene tradotto in `lower()` SQL, supportato nativamente. Non serve configurazione aggiuntiva.

---

## Vincoli

1. Non usare `EF.Functions.Like` — `ToLower().Contains()` è sufficiente e più leggibile.
2. Non aggiungere `Include(p => p.Category)` qui — non necessario per la ricerca.
3. La normalizzazione avviene in memoria per `q` (una volta) e via SQL per `p.Nome`.

---

## Definizione di fatto

- [ ] `GET /api/products/search?q=regolatore` restituisce prodotti con nome "Regolatore"
- [ ] `GET /api/products/search?q=REGOLATORE` restituisce gli stessi risultati
- [ ] `GET /api/products/search?q=Reg` restituisce prodotti il cui nome contiene "Reg" (qualsiasi case)
- [ ] `dotnet build` senza errori
