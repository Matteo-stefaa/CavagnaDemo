# Spec: Fix #10 — Circular reference JSON su `GET /api/products`

## Priorità: P3 — Media / Qualità del codice

## Obiettivo

Evitare il potenziale loop di serializzazione JSON causato dalla circular reference `Product → Category → Products → Product → ...` nell'endpoint `GET /api/products`, proiettando la response in un DTO slim.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Api/ProductEndpoints.cs` | Proiettare i prodotti in shape anonima invece di restituire le entity |

---

## Problema attuale

```csharp
group.MapGet("/", async (ProductService svc) =>
{
    var products = await svc.GetAllProducts();
    return Results.Ok(products);
});
```

`Product` ha `Category` (navigation property). `Category` ha `Products: List<Product>`. Il serializzatore JSON di ASP.NET Core (System.Text.Json) con la configurazione default lancia `JsonException: A possible object cycle was detected` oppure — se il cycle handler è configurato — genera JSON annidato infinito.

---

## Fix

Proiettare in shape anonima slim, pattern già usato da `LowStockItem` nello stesso file:

```csharp
group.MapGet("/", async (ProductService svc) =>
{
    var products = await svc.GetAllProducts();
    var dto = products.Select(p => new
    {
        p.Id,
        p.Codice,
        p.Nome,
        p.Descrizione,
        p.Prezzo,
        p.Stock,
        p.Attivo,
        Categoria = p.Category?.Name ?? ""
    });
    return Results.Ok(dto);
});
```

### Response JSON risultante

```json
[
  {
    "id": 1,
    "codice": "REG-001",
    "nome": "Regolatore Bassa Pressione",
    "descrizione": "...",
    "prezzo": 45.50,
    "stock": 25,
    "attivo": true,
    "categoria": "Regolatori"
  }
]
```

---

## Vincoli

1. Non aggiungere un record DTO nominato per questa shape — il tipo anonimo è sufficiente e non verrà riusato altrove.
2. Non modificare `GetAllProducts` nel service — la proiezione avviene nell'endpoint.
3. Non esporre `CategoryId` nella response — non necessario per i consumatori dell'endpoint lista.

---

## Definizione di fatto

- [ ] `GET /api/products` non genera `JsonException` né produce JSON con cicli
- [ ] La response include almeno: `id`, `codice`, `nome`, `prezzo`, `stock`, `attivo`, `categoria`
- [ ] `GET /api/products` restituisce array non vuoto con i prodotti seed
- [ ] `dotnet build` senza errori
