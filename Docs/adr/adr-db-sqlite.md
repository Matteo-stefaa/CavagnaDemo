# ADR: Database — SQLite con EnsureCreated

**Stato:** Accettato  
**Data:** 2026-06-17

---

## Context

Il progetto è un sistema B2B demo per gestione catalogo e preventivi di componenti gas industriali.

Caratteristiche rilevanti derivate dal codice:

- **Schema fisso e stabile** — `CavagnaDbContext` definisce 7 entity (`Products`, `Categories`, `Customers`, `Quotes`, `QuoteItems`, `Orders`, `OrderItems`) con relazioni FK configurate in `OnModelCreating`. Non sono previste evoluzioni frequenti dello schema.
- **Nessuna persistenza richiesta tra sessioni di sviluppo** — `EnsureCreated()` in `Program.cs` ricrea il DB se non esiste; `SeedData.Initialize()` ripopola automaticamente a ogni avvio (guard: `if (db.Products.Any()) return`).
- **Dataset di sviluppo piccolo e deterministico** — seed carica 4 categorie, 13 prodotti, 3 clienti. Quantità gestibile in un file singolo (`cavagna.db`).
- **Ambiente target: sviluppo/demo locale** — nessun requisito di deploy su server condiviso, nessuna autenticazione, nessuna concorrenza multi-processo.
- **Zero infrastruttura esterna** — nessun server DB da installare, configurare o avviare. La connessione è `"Data Source=cavagna.db"` (file locale).

---

## Decision

SQLite scelto perché il progetto è un sistema demo/prototipo. Obiettivo: azzerare la friction di setup. Nessun server, nessuna configurazione, un file. `EnsureCreated` + seed sostituisce le migrations perché lo schema non evolve in produzione — si ricrea da zero a ogni cambio modello.

---

## Consequences

**Positive:**

- `dotnet run` è sufficiente per avere un ambiente funzionante da zero — nessun prerequisito esterno.
- Il file `cavagna.db` può essere cancellato e rigenerato in qualsiasi momento senza perdita di dati critici (i dati sono tutti nel seed).
- Nessuna cartella `Migrations/` da mantenere — lo schema viene sempre ricreato coerente col modello corrente.
- Portabilità totale: funziona identicamente su Windows, macOS, Linux senza configurazione.

**Negative / Vincoli:**

- `EnsureCreated()` non supporta migrazioni incrementali: qualsiasi modifica allo schema richiede di cancellare `cavagna.db` e riavviare (perdita dei dati runtime non-seed).
- SQLite non supporta ALTER TABLE DROP COLUMN e ha supporto limitato alle FK a runtime — vincoli referenziali non sono enforced dal DB ma solo da EF Core.
- Concorrenza in scrittura limitata: SQLite serializza le write. Non scalabile oltre un singolo processo.
- Non adatto a produzione B2B reale senza sostituire il DB engine e introdurre migrations.
