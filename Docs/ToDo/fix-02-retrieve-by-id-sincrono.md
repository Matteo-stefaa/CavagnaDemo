# Spec: Fix #2 — `RetrieveById` sincrono su EF Core

## Priorità: P1 — Bloccante

## Obiettivo

Rendere `RetrieveById` asincrono e rinominarlo secondo la convenzione del progetto, eliminando il blocco su thread pool causato da `FirstOrDefault` su EF Core.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Rendere async, rinominare in `GetByIdAsync` |
| `Api/ProductEndpoints.cs` | Aggiornare 2 chiamanti (righe 22, 73) |
| `Api/OrderEndpoints.cs` | Aggiornare chiamante (riga 28) |
| `Api/QuoteEndpoints.cs` | Aggiornare chiamante (riga 32) |
| `Controllers/ProductsController.cs` | Aggiornare chiamante (riga 44) |

---

## Comportamento atteso

### Problema attuale

```csharp
public Product? RetrieveById(int id)
{
    return _db.Products.Include(p => p.Category).FirstOrDefault(p => p.Id == id);
}
```

- `FirstOrDefault` blocca un thread pool thread in attesa del DB.
- Viola la convenzione CLAUDE.md: **"Async/await obbligatorio per tutte le chiamate EF Core."**
- Il nome `RetrieveById` non segue il pattern `GetXxxAsync` del progetto.

### Fix in `ProductService.cs`

```csharp
public async Task<Product?> GetByIdAsync(int id)
{
    return await _db.Products
        .Include(p => p.Category)
        .FirstOrDefaultAsync(p => p.Id == id);
}
```

### Aggiornamento chiamanti

Ogni chiamante diventa:

```csharp
// Prima
var p = svc.RetrieveById(id);

// Dopo
var p = await svc.GetByIdAsync(id);
```

I delegate degli endpoint che prima non erano `async` vanno resi `async`:

```csharp
// Prima
group.MapGet("/{id:int}", (int id, ProductService svc) => { ... });

// Dopo
group.MapGet("/{id:int}", async (int id, ProductService svc) => { ... });
```

---

## Vincoli

1. Nessuna modifica alla response shape degli endpoint.
2. `ProductsController.Details` deve diventare `async Task<IActionResult>` se non lo è già.
3. Non modificare la logica di filtro o l'`Include`.

---

## Definizione di fatto

- [ ] `ProductService.GetByIdAsync` usa `async/await` + `FirstOrDefaultAsync`
- [ ] Nessun chiamante usa `svc.RetrieveById` (simbolo rimosso)
- [ ] Tutti i delegate endpoint che chiamano `GetByIdAsync` sono `async`
- [ ] `dotnet build` senza errori o warning
- [ ] `dotnet test` verde
