# Spec: Fix #3 — `CheckStockForOrder` sincrono su EF Core

## Priorità: P1 — Bloccante

## Obiettivo

Rendere `CheckStockForOrder` asincrono, eliminando il blocco su thread pool causato da `_db.Products.Find()`.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Rendere async, rinominare in `CheckStockForOrderAsync` |
| `CavagnaDemo.Tests/Tests/ProductServiceTests.cs` | Aggiornare 2 test case (righe 94, 108) |

---

## Comportamento attuale

```csharp
public bool CheckStockForOrder(int productId, int requestedQty)
{
    var product = _db.Products.Find(productId);
    if (product == null) return false;
    return product.Stock >= requestedQty;
}
```

- `_db.Products.Find()` è sincrono — blocca thread pool.
- Viola la convenzione CLAUDE.md: **"Async/await obbligatorio per tutte le chiamate EF Core."**

---

## Fix

### `ProductService.cs`

```csharp
public async Task<bool> CheckStockForOrderAsync(int productId, int requestedQty)
{
    var product = await _db.Products.FindAsync(productId);
    if (product == null) return false;
    return product.Stock >= requestedQty;
}
```

### Test aggiornati

```csharp
// Prima
var result = svc.CheckStockForOrder(product.Id, 10);

// Dopo
var result = await svc.CheckStockForOrderAsync(product.Id, 10);
```

I test già hanno la firma `async Task` — basta aggiungere `await` e aggiornare il nome.

---

## Vincoli

1. La logica di confronto `Stock >= requestedQty` non cambia.
2. `FindAsync` cerca solo per chiave primaria — comportamento identico a `Find`.
3. Il metodo non è usato in production code al momento (solo nei test) — nessun altro chiamante da aggiornare.

---

## Definizione di fatto

- [ ] `ProductService.CheckStockForOrderAsync` usa `async/await` + `FindAsync`
- [ ] Nessun riferimento a `CheckStockForOrder` (sincrono) nel codebase
- [ ] `dotnet test` verde
