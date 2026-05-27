# Spec: GET /api/products/low-stock

## Obiettivo

Esporre un endpoint che restituisce tutti i prodotti attivi il cui stock è inferiore a una soglia configurabile per request. Usato da dashboard di riassortimento e alert automatici.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Aggiungere metodo `GetLowStockProducts(int threshold)` |
| `Api/ProductEndpoints.cs` | Aggiungere route `GET /low-stock` + record `LowStockItem` |

---

## Comportamento atteso

### Request

```
GET /api/products/low-stock?threshold={n}
```

- `threshold` — intero opzionale, default **10**
- Unità: pezzi in magazzino (`Product.Stock`)

### Validazione input

| Caso | Risposta |
|------|----------|
| `threshold` omesso | Usa default 10 |
| `threshold <= 0` | `400 Bad Request` con messaggio `"threshold deve essere maggiore di zero"` |
| `threshold > 1000` | `400 Bad Request` con messaggio `"threshold non può superare 1000"` |
| `threshold` valido (1–1000) | `200 OK` con array (vuoto se nessun prodotto sotto soglia) |

### Logica di filtro (in ProductService)

```csharp
_db.Products
   .Include(p => p.Category)
   .Where(p => p.Attivo && p.Stock < threshold)
   .OrderBy(p => p.Stock)          // dal più critico al meno critico
   .ToListAsync()
```

### Response JSON

Array di oggetti slim. Mai `null`, al più array vuoto.

```json
[
  {
    "id": 3,
    "codice": "REG-002",
    "nome": "Regolatore Alta Pressione",
    "stock": 2,
    "categoria": "Regolatori"
  }
]
```

Il record DTO `LowStockItem` viene definito come `record` in cima a `ProductEndpoints.cs`,
coerente con il pattern `CreateQuoteRequest` / `CreateOrderRequest` già nel progetto.

---

## Vincoli

1. **Solo prodotti `Attivo = true`** — prodotti disattivati non sono in vendita, non servono in riassortimento.
2. **`threshold` nell'intervallo 1–1000** — soglia ≤ 0 o > 1000 va rifiutata con 400.
3. **Nessuna interfaccia su `ProductService`** — coerente con il pattern del progetto.
4. **Async/await obbligatorio** — EF Core query deve essere `await ... .ToListAsync()`.
5. **`decimal` non usato** — Stock è `int`, nessun campo monetario aggiunto.
6. **Non duplicare logica IVA** — la response non include il prezzo, nessun calcolo IVA necessario.
7. **Ordinamento: `Stock ASC`** — i prodotti più critici (stock più basso) appaiono per primi.
8. **200 + array vuoto se nessun match** — non restituire 404 quando la lista è vuota, 404 è per risorse singole.

---

## Definizione di fatto

- [ ] `GET /api/products/low-stock` restituisce `200` con array filtrato correttamente
- [ ] Prodotti con `Attivo = false` non compaiono mai nella risposta
- [ ] `?threshold=5` restituisce solo prodotti con `Stock < 5`
- [ ] Parametro omesso (`/low-stock`) usa default 10
- [ ] `?threshold=0` e `?threshold=-1` restituiscono `400 Bad Request`
- [ ] `?threshold=1001` restituisce `400 Bad Request`
- [ ] Array vuoto `[]` se nessun prodotto sotto soglia (non 404)
- [ ] Risultati ordinati per `Stock` crescente
- [ ] Swagger mostra il nuovo endpoint in Development
