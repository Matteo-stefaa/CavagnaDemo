# Spec: Fix #12 — `GET /search` senza `q` genera `400` senza messaggio utile

## Priorità: P3 — Media / Qualità del codice

## Obiettivo

Restituire un messaggio di errore esplicito quando il parametro `q` è assente o vuoto nella chiamata a `GET /api/products/search`, al posto del `400` silenzioso generato automaticamente da ASP.NET Core.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Api/ProductEndpoints.cs` | Rendere `q` nullable, aggiungere validazione con messaggio |

---

## Problema attuale

```csharp
group.MapGet("/search", async (string q, ProductService svc) =>
{
    var results = await svc.SearchByName(q);
    return Results.Ok(results);
});
```

`q` è non-nullable: se omesso, ASP.NET Core restituisce automaticamente `400` con body vuoto o con schema di errore ProblemDetails non descrittivo. Il client non sa cosa correggere.

---

## Fix

```csharp
group.MapGet("/search", async (string? q, ProductService svc) =>
{
    if (string.IsNullOrWhiteSpace(q))
        return Results.BadRequest("Il parametro 'q' è obbligatorio");
    var results = await svc.SearchByName(q);
    return Results.Ok(results);
});
```

---

## Comportamento atteso dopo il fix

| Request | Risposta |
|---------|----------|
| `GET /api/products/search` | `400 Bad Request` — `"Il parametro 'q' è obbligatorio"` |
| `GET /api/products/search?q=` | `400 Bad Request` — `"Il parametro 'q' è obbligatorio"` |
| `GET /api/products/search?q=  ` (solo spazi) | `400 Bad Request` — `"Il parametro 'q' è obbligatorio"` |
| `GET /api/products/search?q=reg` | `200 OK` — array risultati |

---

## Nota su Fix #7

Questo fix e Fix #7 (`SearchByName` guard interno) si sovrappongono parzialmente. Con entrambi applicati:
- L'endpoint filtra prima e dà messaggio chiaro al client HTTP.
- Il service è difensivo per chiamanti interni futuri.

---

## Vincoli

1. Il messaggio `400` è una stringa semplice — coerente con gli altri messaggi di errore dell'endpoint `/low-stock` già nel progetto.
2. Non modificare `SearchByName` in questo fix — le modifiche al service sono in Fix #6 e #7.

---

## Definizione di fatto

- [ ] `GET /api/products/search` senza `q` → `400` con body `"Il parametro 'q' è obbligatorio"`
- [ ] `GET /api/products/search?q=` → `400` con stesso messaggio
- [ ] `GET /api/products/search?q=valvola` → `200 OK` con risultati
- [ ] `dotnet build` senza errori
