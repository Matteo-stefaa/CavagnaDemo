# Spec: Fix #5 — Over-posting su POST e PUT (introdurre DTO)

## Priorità: P2 — Alta severità

## Obiettivo

Impedire che il client possa impostare campi arbitrari come `Id` o `CategoryId` nella request body degli endpoint di creazione e modifica prodotto, introducendo record DTO dedicati.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Api/ProductEndpoints.cs` | Aggiungere `CreateProductRequest` e `UpdateProductRequest`; aggiornare `POST /` e `PUT /{id}` |

---

## Problema attuale

```csharp
group.MapPost("/", async (Product product, ProductService svc) => { ... });
group.MapPut("/{id:int}", async (int id, Product product, ProductService svc) => { ... });
```

Il client può inviare qualsiasi campo dell'entità `Product` — inclusi `Id`, `CategoryId`, ecc. — e il model binder li accetta tutti senza filtro.

---

## Fix

### Nuovi record DTO — aggiungere in cima a `ProductEndpoints.cs`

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

`Attivo` è presente solo in `UpdateProductRequest` — in creazione il prodotto parte sempre come attivo.

### Endpoint POST aggiornato

```csharp
group.MapPost("/", async (CreateProductRequest req, ProductService svc) =>
{
    var product = new Product
    {
        Codice      = req.Codice,
        Nome        = req.Nome,
        Descrizione = req.Descrizione,
        Prezzo      = req.Prezzo,
        Stock       = req.Stock,
        CategoryId  = req.CategoryId,
        Attivo      = true
    };
    var created = await svc.CreateProduct(product);
    return Results.Created($"/api/products/{created.Id}", created);
});
```

### Endpoint PUT aggiornato

```csharp
group.MapPut("/{id:int}", async (int id, UpdateProductRequest req, ProductService svc) =>
{
    var product = new Product
    {
        Id          = id,
        Codice      = req.Codice,
        Nome        = req.Nome,
        Descrizione = req.Descrizione,
        Prezzo      = req.Prezzo,
        Stock       = req.Stock,
        CategoryId  = req.CategoryId,
        Attivo      = req.Attivo
    };
    var ok = await svc.UpdateProduct(product);
    return ok ? Results.NoContent() : Results.NotFound();
});
```

Nota: `Results.NotFound()` al posto di `Results.BadRequest()` — con Fix #4 applicato, `false` significa solo "id non trovato".

---

## Vincoli

1. Il record DTO deve essere `record` (non `class`) — pattern già stabilito da `LowStockItem` e `CreateQuoteRequest`.
2. Non modificare `ProductService.CreateProduct` o `UpdateProduct` — il mapping DTO→entity avviene nell'endpoint.
3. `Prezzo` rimane `float` nel DTO per coerenza con l'entity legacy — non convertire in `decimal`.
4. `Attivo` default `true` in `CreateProduct` — non esporlo nel DTO di creazione.

---

## Definizione di fatto

- [ ] `POST /api/products` ignora eventuali campi `Id` nella request body
- [ ] `PUT /api/products/{id}` ignora eventuali campi `Id` nel body (usa il path param)
- [ ] `POST` con body senza `Codice` o `Nome` → Swagger mostra i campi required
- [ ] `PUT /api/products/9999` (id inesistente) → `404 Not Found`
- [ ] `dotnet build` senza errori
