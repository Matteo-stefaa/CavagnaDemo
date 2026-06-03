# Spec: Fix #11 — `PUT /{id}` restituisce `BadRequest` invece di `NotFound`

## Priorità: P3 — Media / Qualità del codice

## Obiettivo

Correggere la semantica HTTP dell'endpoint `PUT /api/products/{id}`: quando il prodotto non esiste, la risposta corretta è `404 Not Found`, non `400 Bad Request`.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Api/ProductEndpoints.cs` | Cambiare `Results.BadRequest()` in `Results.NotFound()` nel delegate PUT |

---

## Problema attuale

```csharp
group.MapPut("/{id:int}", async (int id, Product product, ProductService svc) =>
{
    product.Id = id;
    var ok = await svc.UpdateProduct(product);
    return ok ? Results.NoContent() : Results.BadRequest();
});
```

`400 Bad Request` indica una request malformata. Se il prodotto non esiste, la causa è assenza di risorsa → `404 Not Found`.

---

## Fix

```csharp
return ok ? Results.NoContent() : Results.NotFound();
```

Nota: questo fix è già incluso come effetto collaterale del Fix #5 (aggiornamento endpoint PUT con DTO). Se Fix #5 è già applicato, questo fix non richiede lavoro aggiuntivo — verificare solo che la riga restituisca `Results.NotFound()`.

---

## Dipendenza

Applicare **dopo Fix #4** (`UpdateProduct` senza swallow eccezioni): con Fix #4 attivo, `false` significa solo "id non trovato", quindi `NotFound()` è semanticamente corretto.

---

## Vincoli

1. Non aggiungere body alla response `404` — `Results.NotFound()` senza messaggio è sufficiente.
2. Non modificare la logica di `UpdateProduct`.

---

## Definizione di fatto

- [ ] `PUT /api/products/9999` (id inesistente) → `404 Not Found`
- [ ] `PUT /api/products/{id}` con id valido e body corretto → `204 No Content`
- [ ] `dotnet build` senza errori
