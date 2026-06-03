# Spec: Code Review — ProductService + ProductEndpoints

## Obiettivo

Correggere i difetti rilevati in `Services/ProductService.cs` e `Api/ProductEndpoints.cs` durante la code review del 2026-05-27. I problemi sono ordinati per priorità decrescente. Ogni sezione descrive il comportamento attuale, il comportamento atteso e il fix da applicare.

---

## File da modificare

| File | Modifiche |
|------|-----------|
| `Services/ProductService.cs` | Fix #2, #3, #4, #6, #7, #8, #9 |
| `Api/ProductEndpoints.cs` | Fix #1, #5, #10, #11, #12 |
| `Api/ProductEndpoints.cs` (nuovi record) | `CreateProductRequest`, `UpdateProductRequest` (fix #5) |

---

## P1 — Bloccanti

### Fix #1 — `/price-with-vat` calcola IVA inline invece di usare `PricingHelper`

**File:** `Api/ProductEndpoints.cs:73`

**Problema:** La logica IVA è duplicata inline (`p.Prezzo * 1.22f`), violando la convenzione "Non duplicare la logica IVA. Usa `PricingHelper`." (CLAUDE.md).

**Attuale:**
```csharp
var prezzoIva = p.Prezzo * 1.22f;
```

**Fix:**
```csharp
var prezzoIva = PricingHelper.CalcolaConIVA(p.Prezzo);
```

`PricingHelper.CalcolaConIVA(float importo)` esiste già in `Services/PricingHelper.cs:12`.

---

### Fix #2 — `RetrieveById` è sincrono

**File:** `Services/ProductService.cs:21`

**Problema:** Usa `FirstOrDefault` (sincrono) su EF Core, bloccando un thread pool thread. Viola "Async/await obbligatorio per tutte le chiamate EF Core" (CLAUDE.md).

**Attuale:**
```csharp
public Product? RetrieveById(int id)
{
    return _db.Products.Include(p => p.Category).FirstOrDefault(p => p.Id == id);
}
```

**Fix:**
```csharp
public async Task<Product?> GetByIdAsync(int id)
{
    return await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
}
```

Tutti i chiamanti vanno aggiornati per usare `await`:
- `Api/ProductEndpoints.cs` (righe 22, 73)
- `Api/OrderEndpoints.cs:28`
- `Api/QuoteEndpoints.cs:32`
- `Controllers/ProductsController.cs:44`

---

### Fix #3 — `CheckStockForOrder` è sincrono

**File:** `Services/ProductService.cs:38`

**Problema:** Usa `_db.Products.Find()` (sincrono). Stessa violazione del Fix #2.

**Attuale:**
```csharp
public bool CheckStockForOrder(int productId, int requestedQty)
{
    var product = _db.Products.Find(productId);
    if (product == null) return false;
    return product.Stock >= requestedQty;
}
```

**Fix:**
```csharp
public async Task<bool> CheckStockForOrderAsync(int productId, int requestedQty)
{
    var product = await _db.Products.FindAsync(productId);
    if (product == null) return false;
    return product.Stock >= requestedQty;
}
```

Chiamanti: `CavagnaDemo.Tests/Tests/ProductServiceTests.cs` (righe 94, 108) — aggiornare i test case.

---

## P2 — Alta severità

### Fix #4 — `UpdateProduct` swallows tutte le eccezioni

**File:** `Services/ProductService.cs:44`

**Problema:** Il `catch (Exception)` generico nasconde silenziosamente errori reali (concurrency conflict, DB error, constraint violation), rendendo impossibile distinguere "prodotto non trovato" da "errore di database".

**Attuale:**
```csharp
public async Task<bool> UpdateProduct(Product product)
{
    try
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync();
        return true;
    }
    catch (Exception)
    {
        return false;
    }
}
```

**Fix:** Rimuovere il try/catch generico. Aggiungere verifica esistenza prima dell'update; lasciare propagare eccezioni inattese.

```csharp
public async Task<bool> UpdateProduct(Product product)
{
    var exists = await _db.Products.AnyAsync(p => p.Id == product.Id);
    if (!exists) return false;

    _db.Products.Update(product);
    await _db.SaveChangesAsync();
    return true;
}
```

---

### Fix #5 — `POST /` e `PUT /` accettano l'entity `Product` direttamente (over-posting)

**File:** `Api/ProductEndpoints.cs:38, 45`

**Problema:** Un client malevolo può impostare `Id`, `CategoryId` arbitrari nella request body, aggirando la logica applicativa.

**Fix:** Introdurre due record DTO in cima a `ProductEndpoints.cs`:

```csharp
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
```

**Endpoint POST:**
```csharp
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
```

**Endpoint PUT:**
```csharp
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
```

Nota: con il Fix #4 applicato, `UpdateProduct` restituisce `false` solo se il prodotto non esiste → `NotFound()` è la risposta corretta.

---

### Fix #6 — `SearchByName` è case-sensitive su SQLite

**File:** `Services/ProductService.cs:61`

**Problema:** `Contains(query)` su SQLite è case-sensitive. "regolatore" non trova "Regolatore".

**Attuale:**
```csharp
.Where(p => p.Nome.Contains(query))
```

**Fix:**
```csharp
.Where(p => p.Nome.ToLower().Contains(query.ToLower()))
```

---

### Fix #7 — `SearchByName` senza guard su query nulla/vuota

**File:** `Services/ProductService.cs:61`

**Problema:** Query stringa vuota o nulla restituisce tutti i prodotti senza segnalazione, consumando risorse inutilmente.

**Fix:** Aggiungere guard in cima al metodo:

```csharp
public async Task<List<Product>> SearchByName(string query)
{
    if (string.IsNullOrWhiteSpace(query)) return [];
    // ...
}
```

---

## P3 — Media / Qualità del codice

### Fix #8 — Naming inconsistente in `ProductService`

**File:** `Services/ProductService.cs`

**Problema:** I nomi dei metodi non seguono il pattern `GetXxxAsync` indicato in CLAUDE.md (`GetByIdAsync`, `GetAllProducts`).

| Attuale | Fix |
|---------|-----|
| `RetrieveById` | → `GetByIdAsync` (già incluso in Fix #2) |
| `LoadActiveProducts` | → `GetActiveProductsAsync` |

**Scope:** Rinominare solo in `ProductService.cs` e aggiornare i chiamanti diretti. Non toccare `OrderEndpoints.cs` / `QuoteEndpoints.cs` che verranno allineati in una spec separata.

---

### Fix #9 — `LoadActiveProducts` non include `Category`

**File:** `Services/ProductService.cs:26`

**Problema:** A differenza di `GetAllProducts` e `GetLowStockProducts`, `LoadActiveProducts` non carica la navigation property `Category`. Incoerenza che può causare `NullReferenceException` nei chiamanti che accedono a `p.Category.Name`.

**Attuale:**
```csharp
return await _db.Products.Where(p => p.Attivo).ToListAsync();
```

**Fix:**
```csharp
return await _db.Products.Include(p => p.Category).Where(p => p.Attivo).ToListAsync();
```

---

### Fix #10 — `GET /` ritorna entity con potenziale circular reference JSON

**File:** `Api/ProductEndpoints.cs:13`

**Problema:** `Product` ha `Category`, `Category` ha `List<Product>` → il serializzatore JSON può generare loop infinito o eccezione.

**Fix:** Proiettare in DTO slim, riutilizzando `ProductListItem` già presente in `Models/ViewModels/ProductListViewModel.cs`:

```csharp
group.MapGet("/", async (ProductService svc) =>
{
    var products = await svc.GetAllProducts();
    var dto = products.Select(p => new
    {
        p.Id, p.Codice, p.Nome,
        Categoria = p.Category?.Name ?? "",
        p.Prezzo,
        p.Stock,
        p.Attivo
    });
    return Results.Ok(dto);
});
```

---

### Fix #11 — `PUT /` restituisce `BadRequest()` invece di `NotFound()` quando il prodotto non esiste

**File:** `Api/ProductEndpoints.cs:45`

**Problema:** Se il prodotto non esiste, la risposta semanticamente corretta è `404 Not Found`, non `400 Bad Request`. Già risolto come effetto collaterale del Fix #5 (vedi sopra).

---

### Fix #12 — `GET /search` senza `q` genera `400` ASP.NET senza messaggio utile

**File:** `Api/ProductEndpoints.cs:33`

**Problema:** Il parametro `q` è required implicitamente; se omesso ASP.NET restituisce `400` senza corpo.

**Fix:** Rendere `q` nullable con validazione esplicita:

```csharp
group.MapGet("/search", async (string? q, ProductService svc) =>
{
    if (string.IsNullOrWhiteSpace(q))
        return Results.BadRequest("Il parametro 'q' è obbligatorio");
    var results = await svc.SearchByName(q);
    return Results.Ok(results);
});
```

Con il Fix #7 applicato, `SearchByName` restituisce `[]` per query vuota — ma la validazione nell'endpoint è comunque preferibile per dare un messaggio chiaro.

---

## Vincoli

1. **`PricingHelper.CalcolaConIVA`** è già disponibile — non duplicare calcoli IVA.
2. **Nessuna interfaccia sui service** — coerente con il pattern del progetto.
3. **Async/await obbligatorio** su tutte le chiamate EF Core — nessuna eccezione.
4. **`decimal` per campi monetari nuovi** — `Product.Prezzo` è `float` per legacy, non replicare.
5. **`EnsureCreated()` invece di migrations** — nessuna cartella Migrations da creare.
6. **DTO record** in cima a `ProductEndpoints.cs` — pattern già stabilito da `LowStockItem`.

---

## Definizione di fatto

- [ ] `GET /{id}/price-with-vat` usa `PricingHelper.CalcolaConIVA` — nessun `* 1.22f` inline
- [ ] `GetByIdAsync` è `async Task<Product?>` con `FirstOrDefaultAsync`
- [ ] `CheckStockForOrderAsync` è `async Task<bool>` con `FindAsync`
- [ ] `UpdateProduct` non swallows eccezioni; restituisce `false` solo se id non trovato
- [ ] `POST /api/products` rifiuta body con `Id` impostato (usa `CreateProductRequest`)
- [ ] `PUT /api/products/{id}` restituisce `404` se prodotto non esiste
- [ ] `GET /api/products/search?q=regolatore` trova "Regolatore" (case-insensitive)
- [ ] `GET /api/products/search` senza `q` restituisce `400` con messaggio esplicito
- [ ] `GET /api/products` non genera circular reference JSON
- [ ] `GetActiveProductsAsync` include `Category` nella query
- [ ] Build senza warning — `dotnet build` green
- [ ] Test suite verde — `dotnet test` (aggiornare chiamanti sincroni nei test)
