# Spec: Fix #8 — Naming inconsistente in `ProductService`

## Priorità: P3 — Media / Qualità del codice

## Obiettivo

Allineare i nomi dei metodi di `ProductService` al pattern `GetXxxAsync` indicato in CLAUDE.md, eliminando i nomi non coerenti (`RetrieveById`, `LoadActiveProducts`).

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Rinominare i metodi |
| Chiamanti di `LoadActiveProducts` | Aggiornare riferimento (solo `Api/ProductEndpoints.cs:28`) |

Nota: `RetrieveById` viene rinominato in `GetByIdAsync` nel Fix #2. Questo fix riguarda solo `LoadActiveProducts`.

---

## Rename da eseguire

| Attuale | Nuovo |
|---------|-------|
| `LoadActiveProducts()` | `GetActiveProductsAsync()` |

`RetrieveById` → `GetByIdAsync` è già coperto dal Fix #2 e non va duplicato qui.

---

## Chiamanti di `LoadActiveProducts`

```
Api/ProductEndpoints.cs:28   → await svc.GetActiveProductsAsync()
```

---

## Fix

### `ProductService.cs`

```csharp
// Prima
public async Task<List<Product>> LoadActiveProducts()

// Dopo
public async Task<List<Product>> GetActiveProductsAsync()
```

Corpo invariato.

### `ProductEndpoints.cs:28`

```csharp
// Prima
var list = await svc.LoadActiveProducts();

// Dopo
var list = await svc.GetActiveProductsAsync();
```

---

## Vincoli

1. Nessuna modifica al corpo dei metodi — solo rename.
2. Non rinominare metodi in `OrderEndpoints.cs` o `QuoteEndpoints.cs` — fuori scope di questo fix.
3. Applicare dopo Fix #2 per evitare conflitti sul metodo `RetrieveById`.

---

## Definizione di fatto

- [ ] `ProductService` non espone più `LoadActiveProducts` (simbolo rimosso)
- [ ] `ProductService.GetActiveProductsAsync` esiste e funziona
- [ ] Nessun chiamante usa ancora il vecchio nome
- [ ] `dotnet build` senza errori
