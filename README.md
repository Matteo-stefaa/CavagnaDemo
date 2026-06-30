# CavagnaDemo

Sistema B2B di gestione catalogo e preventivi per componenti gas industriali (regolatori di pressione, valvole, raccordi, bombole). Espone un catalogo prodotti, l'anagrafica clienti, i preventivi e gli ordini tramite interfaccia web MVC e API REST.

**Stack:** .NET 8 · C# · ASP.NET Core MVC + Minimal API · EF Core 8 · SQLite · Razor Views · Swagger. Nessuna autenticazione: tutte le route sono ad accesso libero.

## Come avviare

```bash
dotnet run
```

- Web app: `https://localhost:7080` (oppure `http://localhost:5080`)
- Swagger UI: `https://localhost:7080/swagger` — disponibile solo in ambiente `Development`

Il database SQLite viene creato e popolato automaticamente al primo avvio (vedi sotto). Non serve nessun passo manuale.

## Struttura del progetto

```
Api/            Minimal API: endpoint REST sotto /api (Products, Quotes, Orders)
Controllers/    MVC Controller: rendono le Razor Views (Home, Products, Customers, Quotes)
Data/           CavagnaDbContext (EF Core) + SeedData (dati iniziali)
Models/         Entity di dominio (Product, Category, Customer, Quote, QuoteItem, Order, OrderItem)
Models/ViewModels/  ViewModel per le View MVC (ProductListViewModel)
Services/       Business logic: ProductService, CustomerService, QuoteService, OrderService, PricingHelper
Views/          Template Razor (.cshtml), una sottocartella per controller
wwwroot/        Asset statici
Program.cs      Entry point: DI, middleware, mapping endpoint e route MVC
```

## Endpoint MVC

Route di default: `{controller=Home}/{action=Index}/{id?}`.

| Route | Descrizione |
|-------|-------------|
| `GET /` | Home page |
| `GET /Products?search={testo}` | Elenco prodotti, con ricerca opzionale per nome |
| `GET /Products/Details/{id}` | Dettaglio prodotto |
| `GET /Customers` | Elenco clienti |
| `GET /Customers/Details/{id}` | Dettaglio cliente |
| `GET /Quotes` | Elenco preventivi |
| `GET /Quotes/Details/{id}` | Dettaglio preventivo |

## Endpoint API

### Products — `/api/products`

| Metodo | Route | Descrizione |
|--------|-------|-------------|
| GET | `/api/products` | Tutti i prodotti |
| GET | `/api/products/{id}` | Prodotto per id |
| GET | `/api/products/active` | Solo prodotti attivi |
| GET | `/api/products/low-stock?threshold={n}` | Prodotti sotto soglia stock (default 10, range 1–1000) |
| GET | `/api/products/search?q={testo}` | Ricerca per nome (`q` obbligatorio) |
| POST | `/api/products` | Crea prodotto |
| PUT | `/api/products/{id}` | Aggiorna prodotto |
| DELETE | `/api/products/{id}` | Elimina prodotto |
| GET | `/api/products/{id}/price-with-vat` | Prezzo IVA inclusa |

### Quotes — `/api/quotes`

| Metodo | Route | Descrizione |
|--------|-------|-------------|
| GET | `/api/quotes` | Tutti i preventivi |
| GET | `/api/quotes/{id}` | Preventivo per id |
| POST | `/api/quotes` | Crea preventivo |
| PATCH | `/api/quotes/{id}/stato?nuovoStato={stato}` | Cambia stato del preventivo |

### Orders — `/api/orders`

| Metodo | Route | Descrizione |
|--------|-------|-------------|
| GET | `/api/orders` | Tutti gli ordini |
| GET | `/api/orders/{id}` | Ordine per id |
| POST | `/api/orders` | Crea ordine |
| POST | `/api/orders/{id}/cancel` | Annulla ordine |
| POST | `/api/orders/{id}/ship` | Segna ordine come spedito |

## Database

SQLite, file `cavagna.db` (connection string `Data Source=cavagna.db` in `appsettings.json`). Lo schema viene creato all'avvio con `EnsureCreated()` — **non** vengono usate le EF Migrations. Al primo avvio `SeedData.Initialize` popola il DB se vuoto: 4 categorie, 13 prodotti, 3 clienti. Per ripartire da zero, eliminare il file `cavagna.db` e riavviare.
