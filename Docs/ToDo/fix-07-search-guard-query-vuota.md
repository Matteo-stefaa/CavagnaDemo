# Spec: Fix #7 — `SearchByName` senza guard su query nulla/vuota

## Priorità: P2 — Alta severità

## Obiettivo

Evitare che una query stringa vuota o nulla in `SearchByName` restituisca silenziosamente l'intero catalogo, con spreco di risorse e comportamento sorprendente per i chiamanti.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Aggiungere early-return per query nulla/vuota |
| `Api/ProductEndpoints.cs` | Rendere `q` nullable + validazione esplicita con messaggio |

---

## Problema attuale

### In `ProductService.SearchByName`

Nessun guard: una chiamata con `query = ""` o `query = null` esegue `Contains("")` che ritorna **tutti i prodotti** senza avviso.

### In `ProductEndpoints.cs`

`q` è required implicito: se omesso, ASP.NET Core restituisce `400` senza corpo o messaggio utile.

---

## Fix

### `ProductService.cs`

```csharp
public async Task<List<Product>> SearchByName(string query)
{
    if (string.IsNullOrWhiteSpace(query)) return [];
    // ... resto del metodo
}
```

### `ProductEndpoints.cs` — endpoint search

```csharp
group.MapGet("/search", async (string? q, ProductService svc) =>
{
    if (string.IsNullOrWhiteSpace(q))
        return Results.BadRequest("Il parametro 'q' è obbligatorio");
    var results = await svc.SearchByName(q);
    return Results.Ok(results);
});
```

La doppia validazione (service + endpoint) è intenzionale: il service è difensivo per i chiamanti futuri; l'endpoint dà un messaggio utile al client HTTP.

---

## Vincoli

1. `SearchByName` con query vuota restituisce lista vuota `[]` — non `null`, non eccezione.
2. L'endpoint con `q` mancante restituisce `400` con messaggio in italiano, coerente con gli altri messaggi di errore del progetto.
3. Non aggiungere paginazione o limite risultati — fuori scope.

---

## Definizione di fatto

- [ ] `GET /api/products/search` (senza `q`) → `400 Bad Request` con body `"Il parametro 'q' è obbligatorio"`
- [ ] `GET /api/products/search?q=` (stringa vuota) → `400 Bad Request`
- [ ] `SearchByName("")` chiamato direttamente → lista vuota `[]`, nessuna eccezione
- [ ] `dotnet build` senza errori
