# ADR: Migrazione da SQLite a PostgreSQL

**Stato:** Proposto  
**Data:** 2026-06-17  
**Sostituisce:** [adr-db-sqlite.md](adr-db-sqlite.md)

---

## Context

Il progetto nasce come sistema demo con SQLite (vedi [adr-db-sqlite.md](adr-db-sqlite.md)). Quella scelta era deliberata: azzerare la friction di setup, schema fisso, dataset riproducibile da seed.

Due trigger rendono SQLite insufficiente in produzione:

1. **Deploy reale** — SQLite serializza le write, non supporta connection pooling, non è adatto a processi multipli o hosting cloud.
2. **Evoluzione schema** — `EnsureCreated()` ricrea il DB da zero. Qualsiasi modifica al modello richiede drop + recreate con perdita dei dati runtime. Non percorribile con dati clienti reali.

Requisiti produzione identificati: concorrenza in lettura/scrittura, migrations incrementali senza perdita dati, hosting su infrastruttura cloud (Azure / Railway / Supabase), FK enforced a livello DB.

---

## Decision

Quando il progetto transita a produzione o lo schema richiede la prima evoluzione incrementale, adottare **PostgreSQL** come database engine e **EF Core Migrations** come strategia di schema management.

Cambi tecnici implicati dalla decisione:
- `UseSqlite` → `UseNpgsql` (package `Npgsql.EntityFrameworkCore.PostgreSQL`)
- Rimozione di `EnsureCreated()` — sostituito da `context.Database.Migrate()` in `Program.cs`
- Introduzione cartella `Migrations/` generata da `dotnet ef migrations add`
- `SeedData.Initialize()` resta ma diventa esplicita responsabilità del team (non più automatica a ogni startup)

PostgreSQL scelto perché `Npgsql` è il provider EF Core non-Microsoft più maturo e attivamente mantenuto. Evita il licensing cost di SQL Server mantenendo parità di funzionalità rilevanti (transazioni, FK, JSON, full-text search). È lo standard de facto per applicazioni .NET in ambiente cloud-agnostic.

---

## Consequences

**Positive:**

- Migrations incrementali: `dotnet ef migrations add` genera script reversibili, nessuna perdita dati a ogni cambio modello.
- Concorrenza reale: connection pooling nativo, write concorrenti, FK enforced dal DB engine (non solo da EF Core).
- Hosting cloud standard: PostgreSQL disponibile su tutte le piattaforme rilevanti (Azure Database, Supabase, Railway, self-hosted Docker).
- Opportunità di correggere `Product.Prezzo` da `float` a `decimal` nella prima migration (bug noto documentato in [adr-db-sqlite.md](adr-db-sqlite.md)).

**Negative / Vincoli:**

- Dev locale richiede PostgreSQL attivo (Docker consigliato: `docker run -e POSTGRES_PASSWORD=... postgres`). Zero-config di SQLite non più disponibile.
- `Program.cs` deve chiamare `context.Database.Migrate()` invece di `EnsureCreated()` — su DB vuoto la prima run applica tutte le migrations.
- `SeedData.Initialize()` non è più idempotente per default — deve essere revisionata o sostituita con un migration seed.
- Connection string cambia formato: `Host=localhost;Database=cavagna;Username=...;Password=...`
- La cartella `Migrations/` entra nel source control e deve essere mantenuta coerente col modello.
