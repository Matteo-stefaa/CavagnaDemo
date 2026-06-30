# ProductService — Guida per neoassunti

**File:** [Services/ProductService.cs](../Services/ProductService.cs)
**Namespace:** `CavagnaDemo.Services`
**Ruolo:** service layer del catalogo prodotti. Unico punto che parla con il DB per i `Product`. Classe concreta, senza interfaccia (convenzione del progetto).

## Dipendenze

| Campo | Tipo | Origine |
|-------|------|---------|
| `_db` | `CavagnaDbContext` | iniettato nel costruttore (DI Scoped da `Program.cs`) |

Tutti i metodi sono `async`/`await` su EF Core. Nessuna logica di prezzo qui dentro — quella vive in [PricingHelper](../Services/PricingHelper.cs).

## Flusso dati generale

```
Browser
  ├─ MVC  → ProductsController  ─┐
  └─ API  → ProductEndpoints    ─┤
                                 ▼
                          ProductService
                                 ▼
                          CavagnaDbContext (EF Core)
                                 ▼
                          cavagna.db (SQLite)
```

Il service riceve id/oggetti, costruisce query LINQ→SQL, restituisce **entity di dominio** (`Product`) o `bool`. La trasformazione in DTO/ViewModel avviene **fuori** (endpoint o controller).

---

## Metodi pubblici

### 1. `GetAllProducts()`
- **Input:** nessuno
- **Output:** `Task<List<Product>>` — **tutti** i prodotti (attivi e non)
- **Opera:** `Products.Include(Category).ToListAsync()`. La categoria è caricata (eager load).
- **Usato da:** `ProductsController.Index` (lista completa), `GET /api/products`

### 2. `GetByIdAsync(int id)`
- **Input:** `id`
- **Output:** `Task<Product?>` — `null` se non esiste
- **Opera:** `FirstOrDefaultAsync(p => p.Id == id)` con `Include(Category)`
- **Usato da:** `ProductsController.Details`, `GET /api/products/{id}`, `GET /api/products/{id}/price-with-vat`

### 3. `GetActiveProductsAsync()`
- **Input:** nessuno
- **Output:** `Task<List<Product>>` — solo `Attivo == true`
- **Opera:** filtro `Where(p => p.Attivo)` + `Include(Category)`
- **Usato da:** `GET /api/products/active`

### 4. `GetProductsForQuote(List<int> productIds)`
- **Input:** lista di id prodotto
- **Output:** `Task<List<Product>>` — prodotti con id nella lista **E** attivi
- **Opera:** `Where(p => productIds.Contains(p.Id) && p.Attivo)`
- **Nota:** **niente** `Include(Category)` qui → `Category` arriva `null`
- **Usato da:** logica preventivi (QuoteService)

### 5. `CheckStockForOrderAsync(int productId, int requestedQty)`
- **Input:** id prodotto + quantità richiesta
- **Output:** `Task<bool>` — `true` se disponibilità sufficiente
- **Opera:** `FindAsync(productId)`; se `null` → `false`; altrimenti `Stock >= requestedQty`
- **Usato da:** validazione ordini (OrderService)

### 6. `CreateProduct(Product product)`
- **Input:** oggetto `Product` già popolato
- **Output:** `Task<Product>` — stesso oggetto con `Id` valorizzato dopo il save
- **Opera:** `Add` + `SaveChangesAsync`
- **Usato da:** `POST /api/products` (l'endpoint forza `Attivo = true`)

### 7. `UpdateProduct(Product product)`
- **Input:** `Product` con `Id` + tutti i campi
- **Output:** `Task<bool>` — `false` se l'id non esiste, `true` se aggiornato
- **Opera:** `AnyAsync(Id)` per esistenza → poi `Update(product)` + `SaveChangesAsync`
- **Usato da:** `PUT /api/products/{id}`

### 8. `DeleteProduct(int id)`
- **Input:** `id`
- **Output:** `Task<bool>` — `false` se non trovato, `true` se cancellato
- **Opera:** `FindAsync` → `Remove` → `SaveChangesAsync`. **Hard delete** (riga rimossa dal DB)
- **Usato da:** `DELETE /api/products/{id}`

### 9. `SearchByName(string query)`
- **Input:** stringa di ricerca
- **Output:** `Task<List<Product>>` — match per nome
- **Opera:** se vuota/whitespace → `[]`; altrimenti `query.ToLower()` + `Nome.ToLower().Contains(q)`
- **Usato da:** `ProductsController.Index` (con `search`), `GET /api/products/search`

### 10. `GetLowStockProducts(int threshold)`
- **Input:** soglia stock
- **Output:** `Task<List<Product>>` — attivi con `Stock < threshold`, ordinati per stock crescente
- **Opera:** `Where(Attivo && Stock < threshold).OrderBy(Stock)` + `Include(Category)`
- **Usato da:** `GET /api/products/low-stock` (l'endpoint valida `0 < threshold <= 1000`; default `10`)

---

## Assunti e stranezze da conoscere

### ⚠️ Critiche / trappole
1. **`Product.Prezzo` è `float`, non `decimal`** ([Product.cs:17](../Models/Product.cs#L17)). Bug legacy noto. Rischio precisione sui calcoli monetari. **Non replicare** su nuovi campi (regola in CLAUDE.md).
2. **Logica IVA duplicata e fuori da `PricingHelper`.** `ProductsController.Index` calcola `p.Prezzo * 1.22f` inline ([ProductsController.cs:34](../Controllers/ProductsController.cs#L34)) invece di usare l'helper. L'API usa `PricingHelper.CalcolaConIVA` ([ProductEndpoints.cs:127](../Api/ProductEndpoints.cs#L127)). Stesso 22%, due strade → viola "non duplicare logica IVA".
3. **`DeleteProduct` è hard delete.** Esiste il flag `Attivo` (pensato per soft-delete) ma `Delete` rimuove la riga. Nessun controllo su FK: prodotti referenziati da `QuoteItem`/`OrderItem` possono rompere l'integrità.

### Incoerenze tra metodi
4. **`Include(Category)` non uniforme.** Presente in `GetAll`, `GetById`, `GetActive`, `GetLowStock`. **Assente** in `GetProductsForQuote` e `SearchByName` → in quei risultati `Category == null` (es. la `Index` con ricerca mostra categoria `"—"`).
5. **`SearchByName` non filtra `Attivo`.** Restituisce anche prodotti disattivati — diverso da `GetActive`/`GetLowStock`.
6. **`CheckStockForOrderAsync` non filtra `Attivo`.** Verifica stock anche su prodotto disattivato.
7. **Due strategie di lookup.** `GetById` usa `FirstOrDefaultAsync` (+Include, query DB). `CheckStock`/`Delete` usano `FindAsync` (no Include, può servire dalla cache del context).

### Comportamenti minori
8. **`SearchByName(query)` con `ToLower()`** delegato a SQLite (`LIKE`). Su SQLite `LIKE` è già case-insensitive per ASCII → il doppio `ToLower` è ridondante ma innocuo.
9. **Validazione vuota duplicata.** `SearchByName` ritorna `[]` su input vuoto, ma l'endpoint già blocca con `BadRequest` prima di chiamarlo (difesa ridondante).
10. **`UpdateProduct` = full overwrite.** `_db.Products.Update(product)` marca **tutti** i campi come modificati. Il caller deve passare l'oggetto completo: campi non valorizzati sovrascrivono i valori esistenti con i default. C'è anche una doppia query (`AnyAsync` poi `Update`).
11. **Nessuna validazione nel service.** Regole input (es. `threshold`, `q` obbligatorio) vivono negli endpoint, non qui.
12. **Tutte query tracked** (no `AsNoTracking`), anche le sole-lettura.
