# Analisi Codebase — CavagnaDemo

## Stack Tecnologico

| Componente | Tecnologia | Versione |
|-----------|-----------|---------|
| Runtime | .NET | 8.0 |
| Linguaggio | C# | 12 (nullable, implicit usings) |
| Web framework | ASP.NET Core | 8.0 (MVC + Minimal API) |
| ORM | Entity Framework Core | 8.0.0 |
| Database | SQLite | 8.0.0 (provider EF) |
| Documentazione API | Swashbuckle (OpenAPI/Swagger) | 6.5.0 |
| Frontend | Razor Views + CSS vanilla | — |

---

## Dominio Applicativo

Sistema di **gestione catalogo e preventivi** per una distribuzione di componenti gas industriali (regolatori di pressione, valvole, raccordi, bombole).

**Utenti target:**
- Sales team → crea preventivi, gestisce ordini
- Integratori esterni → consumano REST API
- (Nessuna autenticazione implementata)

---

## Architettura

Pattern ibrido **MVC + Minimal API** con service layer.

```
┌──────────────────────────────────────────────┐
│          Browser (Razor Views)               │
│     /products  /customers  /quotes           │
└──────────────────┬───────────────────────────┘
                   │ ASP.NET Core Routing
          ┌────────┴────────┐
          ▼                 ▼
┌─────────────────┐  ┌─────────────────────┐
│  MVC Controllers│  │  Minimal API        │
│ - Home          │  │  /api/products      │
│ - Products      │  │  /api/quotes        │
│ - Customers     │  │  /api/orders        │
│ - Quotes        │  └────────┬────────────┘
└────────┬────────┘           │
         └─────────┬──────────┘
                   │ Dependency Injection
                   ▼
        ┌──────────────────────┐
        │    Services Layer    │
        │ - ProductService     │
        │ - CustomerService    │
        │ - QuoteService       │
        │ - OrderService       │
        │ - PricingHelper      │
        └──────────┬───────────┘
                   │ EF Core
                   ▼
        ┌──────────────────────┐
        │  CavagnaDbContext    │
        └──────────┬───────────┘
                   │ SQLite
                   ▼
              cavagna.db
```

### Struttura cartelle

```
CavagnaDemo/
├── Api/                    → Minimal API endpoint groups
│   ├── ProductEndpoints.cs
│   ├── QuoteEndpoints.cs
│   └── OrderEndpoints.cs
├── Controllers/            → MVC Controllers
├── Data/                   → DbContext + SeedData
├── Models/                 → Entità dominio + ViewModels
├── Services/               → Business logic
├── Views/                  → Razor templates
├── wwwroot/                → Asset statici
├── Program.cs              → Entry point + DI + routing
└── appsettings.json        → Configurazione
```

---

## Modello di Dominio

### Entità e relazioni

```
Category (1) ──────────── (N) Product
                                  │
                          ┌───────┴────────┐
                          ▼                ▼
Customer (1) ── (N) Quote           Order (N) ── (1) Customer
                     │                  │
                  (N)│               (N)│
                  QuoteItem         OrderItem
                     │                  │
                  (N)▼               (N)▼
                  Product           Product
```

### Tabelle principali

| Tabella | Campi chiave |
|---------|-------------|
| **Product** | Id, Codice, Nome, Descrizione, Prezzo (float), Stock, CategoryId, Attivo |
| **Category** | Id, Name, Description |
| **Customer** | Id, RagioneSociale, PartitaIVA, Email, Telefono, Indirizzo, Citta, CAP, Nazione |
| **Quote** | Id, NumeroPreventivo, CustomerId, Stato, Totale, ScontoTotale |
| **QuoteItem** | Id, QuoteId, ProductId, Quantita, PrezzoUnitario, ScontoPercentuale, Subtotale |
| **Order** | Id, NumeroOrdine, CustomerId, QuoteId?, Stato, Totale, IndirizzoSpedizione |
| **OrderItem** | Id, OrderId, ProductId, Quantity, UnitPrice, Discount, LineTotal |

**Stato Quote:** Bozza → Inviato → Accettato / Rifiutato

**Stato Order:** Confermato → InPreparazione → Spedito → Consegnato / Annullato

---

## Controller e Route MVC

| Controller | Action | Route |
|-----------|--------|-------|
| HomeController | Index | `GET /` |
| ProductsController | Index | `GET /products?search=...` |
| ProductsController | Details | `GET /products/{id}` |
| CustomersController | Index | `GET /customers` |
| CustomersController | Details | `GET /customers/{id}` |
| QuotesController | Index | `GET /quotes` |
| QuotesController | Details | `GET /quotes/{id}` |

---

## REST API Endpoints

### Prodotti `/api/products`

| Metodo | Path | Descrizione |
|--------|------|------------|
| GET | `/api/products/` | Lista tutti i prodotti |
| GET | `/api/products/{id}` | Singolo prodotto |
| GET | `/api/products/active` | Solo prodotti attivi |
| GET | `/api/products/search?q=` | Ricerca per nome |
| GET | `/api/products/{id}/price-with-vat` | Prezzo con IVA 22% |
| POST | `/api/products/` | Crea prodotto |
| PUT | `/api/products/{id}` | Aggiorna prodotto |
| DELETE | `/api/products/{id}` | Elimina prodotto |

### Preventivi `/api/quotes`

| Metodo | Path | Descrizione |
|--------|------|------------|
| GET | `/api/quotes/` | Lista preventivi |
| GET | `/api/quotes/{id}` | Dettaglio con righe e prodotti |
| POST | `/api/quotes/` | Crea preventivo |
| PATCH | `/api/quotes/{id}/stato` | Aggiorna stato |

### Ordini `/api/orders`

| Metodo | Path | Descrizione |
|--------|------|------------|
| GET | `/api/orders/` | Lista ordini |
| GET | `/api/orders/{id}` | Dettaglio con righe e prodotti |
| POST | `/api/orders/` | Crea ordine |
| POST | `/api/orders/{id}/cancel` | Annulla (ripristina stock) |
| POST | `/api/orders/{id}/ship` | Segna come spedito |

---

## Configurazione

```json
// appsettings.json
{
  "ConnectionStrings": { "Default": "Data Source=cavagna.db" },
  "AllowedHosts": "*"
}
```

- DB inizializzato con `EnsureCreated()` + `SeedData.Initialize()` a startup
- Swagger abilitato solo in ambiente Development
- URL: `https://localhost:7080` / `http://localhost:5080`

---

## Logica di Pricing

| Regola | Valore |
|--------|-------|
| IVA standard | 22% |
| Sconto per riga | % su `QuoteItem.ScontoPercentuale` |
| Sconto volume ordine >1000€ | 2% |
| Sconto volume ordine >5000€ | 5% |
| Sconto globale preventivo | `Quote.ScontoTotale` |

---

## Problemi e Inconsistenze Rilevate

| Priorità | File | Problema |
|----------|------|---------|
| ALTA | `QuoteService.cs` | `CreaPreventivo()` usa IVA 20%, `CalculateTotal()` usa 22% |
| ALTA | `Product.cs` | Campo `Prezzo` è `float` — Quote/Order usano `decimal` (perdita precisione) |
| MEDIA | `Customer.cs:25` | `FIXME`: nessuna validazione su campo `Nazione` |
| MEDIA | `OrderService.CancelOrder()` | Decrementa stock invece di ripristinarlo (logica inversa) |
| BASSA | `Product.cs:24` | `TODO`: aggiungere data ultimo aggiornamento prezzo |

---

## Funzionalità Principali (Riepilogo)

1. **Catalogo prodotti** — navigazione, ricerca, dettaglio con IVA
2. **Gestione clienti B2B** — anagrafica con storico preventivi/ordini
3. **Preventivi** — creazione con righe e sconti, workflow stato
4. **Ordini** — creazione, cancellazione con ripristino stock, spedizione
5. **API REST documentata** — Swagger UI in development

---

## Assente / Da Aggiungere

- Autenticazione e autorizzazione
- Test (nessun progetto test trovato)
- Migrazioni EF Core (usa `EnsureCreated`)
- CI/CD pipeline
- Containerizzazione (nessun Dockerfile)
- Validazione input (solo parziale)
- Centralizzazione configurazione IVA
