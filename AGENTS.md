# AGENTS.md — CavagnaDemo

## Panoramica del progetto

Sistema B2B di gestione catalogo e preventivi per componenti gas industriali (regolatori pressione, valvole, raccordi, bombole).

- **Stack:** .NET 8 · C# 12 · ASP.NET Core MVC + Minimal API · EF Core 8 · SQLite · Razor Views · Swagger
- **Nessuna autenticazione** implementata — accesso libero a tutte le route
- **DB:** `cavagna.db` (SQLite), inizializzato con `EnsureCreated()` + seed dati a ogni startup

---

## Architettura

Pattern ibrido **MVC + Minimal API** con service layer.

```
Browser → MVC Controllers  → Services → CavagnaDbContext → cavagna.db
       → Minimal API (/api) ↗
```

**Mappa file — usa questa per trovare qualsiasi cosa:**

```
Api/
  ProductEndpoints.cs     → static ProductEndpoints · MapProductEndpoints()
                            CRUD /api/products + /active + /search + /price-with-vat
  QuoteEndpoints.cs       → static QuoteEndpoints · MapQuoteEndpoints()
                            record CreateQuoteRequest, CreateQuoteLine
  OrderEndpoints.cs       → static OrderEndpoints · MapOrderEndpoints()
                            record CreateOrderRequest, CreateOrderLine

Controllers/
  HomeController.cs       → HomeController : Controller
  ProductsController.cs   → ProductsController (Index + Details)
  CustomersController.cs  → CustomersController (Index + Details)
  QuotesController.cs     → QuotesController (Index + Details)

Data/
  CavagnaDbContext.cs     → CavagnaDbContext : DbContext
                            DbSet: Products, Categories, Customers, Quotes, QuoteItems, Orders, OrderItems
  SeedData.cs             → static SeedData · Initialize(db)
                            Seed: 4 categorie, 13 prodotti, 3 clienti

Models/
  Product.cs              → Id, Codice, Nome, Descrizione, Prezzo:float, Stock, CategoryId, Attivo:bool
  Category.cs             → Id, Name, Description, Products:List<Product>
  Customer.cs             → Id, RagioneSociale, PartitaIVA, Email, Telefono,
                            Indirizzo, Citta, CAP, Nazione, DataRegistrazione
  Quote.cs                → Id, NumeroPreventivo, CustomerId, Stato, Totale:decimal,
                            ScontoTotale:decimal, DataCreazione, DataScadenza, Righe:List<QuoteItem>
  QuoteItem.cs            → Id, QuoteId, ProductId, Quantita, PrezzoUnitario:decimal,
                            ScontoPercentuale:decimal, Subtotale:decimal
  Order.cs                → Id, NumeroOrdine, CustomerId, QuoteId?, Stato, Totale:decimal,
                            IndirizzoSpedizione, DataOrdine, DataSpedizione, Items:List<OrderItem>
  OrderItem.cs            → Id, OrderId, ProductId, Quantity, UnitPrice:decimal,
                            Discount:decimal, LineTotal:decimal

Models/ViewModels/
  ProductListViewModel.cs → ProductListViewModel(Search, Items:List<ProductListItem>)
                            ProductListItem(Id, Codice, Nome, CategoryName, Prezzo:float, PrezzoIvaInclusa:float, Stock, Attivo)

Services/
  ProductService.cs       → ProductService  (logica catalogo + ricerca + prezzo IVA)
  CustomerService.cs      → CustomerService (anagrafica clienti)
  QuoteService.cs         → QuoteService    (creazione preventivi, cambio stato, totali)
  OrderService.cs         → OrderService    (creazione ordini, cancellazione, spedizione)
  PricingHelper.cs        → static PricingHelper (calcoli IVA e sconti volume)

Views/                    → Razor template (una sottocartella per controller)
wwwroot/                  → Asset statici
Program.cs                → Entry point: DI Scoped + middleware + MapXxxEndpoints()
appsettings.json          → ConnectionStrings.Default = "Data Source=cavagna.db"
```

**Route attive:**
- MVC: `/`, `/products`, `/customers`, `/quotes`
- API: `/api/products`, `/api/quotes`, `/api/orders`
- Swagger UI: `/swagger` (solo in Development)
- URL: `https://localhost:7080` / `http://localhost:5080`

**Stato macchine dominio:**
- Quote: `Bozza → Inviato → Accettato / Rifiutato`
- Order: `Confermato → InPreparazione → Spedito → Consegnato / Annullato`

**Pricing:**
- IVA = 22% (centralizzata in `PricingHelper`)
- Sconto volume: 2% oltre 1.000€ · 5% oltre 5.000€
- Sconto riga: `QuoteItem.ScontoPercentuale`

---

## Convenzioni di codice

**Namespace:** file-scoped, speculari alla cartella fisica.
```csharp
namespace CavagnaDemo.Services;          // Services/ProductService.cs
namespace CavagnaDemo.Models.ViewModels; // Models/ViewModels/...
```

**Naming:**
- Metodi: PascalCase (`GetAllProducts`, `CreateOrder`, `GetByIdAsync`)
- Campi privati: `_camelCase` (`_db`, `_productService`)
- Proprietà entity: **italiano** (`Nome`, `Prezzo`, `RagioneSociale`, `PartitaIVA`, `Attivo`)
- Eccezione: `Category` usa inglese (`Name`, `Description`)

**Services:** classi concrete senza interfacce, iniettate direttamente nel costruttore.

**ViewModels:** sempre in `Models/ViewModels/`, mai mescolati alle entity di dominio.

**Async:** usa `async`/`await` per tutte le chiamate EF Core.

---

## Comandi utili

```bash
# Avvia in modalità Development (seed automatico del DB)
dotnet run

# Avvia con hot reload
dotnet watch run

# Build
dotnet build
```

Swagger disponibile su `https://localhost:7080/swagger` solo in Development.

---

## Cosa da NON fare

- **Non usare EF Migrations.** Usa `EnsureCreated()`. Non creare cartella `Migrations/`.
- **Non aggiungere interfacce ai Services.** Non è il pattern del progetto.
- **Non usare `.Result` o `.Wait()` su Task.** Usa `await`.
- **Non rinominare campi entity in inglese.** Le proprietà sono deliberatamente in italiano.
- **Non usare `float` per nuovi campi monetari.** Usa `decimal`. (`Product.Prezzo` è `float` per legacy bug, non replicare.)
- **Non duplicare la logica IVA.** Usa `PricingHelper`. (`QuoteService.CreaPreventivo` usa 20% — bug noto da non propagare.)
- **Non aggiungere autenticazione** senza accordo esplicito.
- **Non spostare business logic nei Controller.** Appartiene ai Services.
