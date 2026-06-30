# QuoteService — Guida per neoassunti

`Services/QuoteService.cs` · namespace `CavagnaDemo.Services`

## A cosa serve

È il **service layer dei preventivi**: incapsula tutta la logica di lettura, creazione e cambio stato dei preventivi (`Quote`). I controller e gli endpoint Minimal API (`Api/QuoteEndpoints.cs`) non parlano mai direttamente col DB per i preventivi — passano sempre da qui. È una classe concreta senza interfaccia (convenzione del progetto), con un solo campo: il `CavagnaDbContext _db` iniettato dal costruttore.

```
Browser / API  →  QuoteEndpoints  →  QuoteService  →  CavagnaDbContext  →  cavagna.db
```

---

## Metodi pubblici

### 1. `GetAll()` → `Task<List<Quote>>`
Restituisce **tutti** i preventivi, con il cliente (`Customer`) e le righe (`Righe`) caricati via `Include`.
- **Perché esiste:** alimenta la lista preventivi (endpoint `GET /api/quotes`).
- ⚠️ **Nota:** carica le righe ma **non** i `Product` dentro le righe. Se ti serve il prodotto per riga, usa `OttieniPreventivo`.

### 2. `OttieniPreventivo(int id)` → `Task<Quote?>`
Restituisce **un singolo** preventivo per `Id`, oppure `null` se non esiste.
- Carica `Customer`, `Righe` e — a differenza di `GetAll` — anche il `Product` di ogni riga (`ThenInclude`).
- **Perché esiste:** vista dettaglio / endpoint `GET /api/quotes/{id}`.

### 3. `CreaPreventivo(int customerId, List<QuoteItem> righe, decimal scontoTotale = 0)` → `Task<Quote>`
Il cuore del service. Crea il preventivo, **calcola i totali**, lo salva e lo restituisce.
- Imposta i metadati: `DataCreazione = adesso`, `DataScadenza = +30 giorni`, `Stato = "Bozza"`, e un `NumeroPreventivo` tipo `PRV-20260617-4823`.
- Esegue il calcolo (vedi sotto), salva con `SaveChangesAsync`.
- **Perché esiste:** è l'unico punto in cui un preventivo nasce. Chiamato da `POST /api/quotes`.

### 4. `AggiornaStato(int quoteId, string nuovoStato)` → `Task<bool>`
Cambia lo stato del preventivo. Ritorna `false` se l'id non esiste, `true` se aggiornato.
- **Perché esiste:** transizioni della macchina a stati (`Bozza → Inviato → Accettato / Rifiutato`). Chiamato da `PATCH /api/quotes/{id}/stato`.
- ⚠️ Accetta **qualsiasi stringa** — nessuna validazione contro gli stati ammessi (vedi stranezze).

### 5. `CalculateTotal(Quote quote)` → `decimal`
Ricalcola il totale di un preventivo già esistente: somma `(prezzo × quantità − sconto riga)` e moltiplica per `1.22`.
- **Perché esiste:** il commento dice *"potrebbe servire"* → è un helper opzionale, **non chiamato da nessuna parte** del codice attuale.

---

## Come scorre il calcolo di un preventivo

Dentro `CreaPreventivo`, in ordine:

```
1. Per ogni riga:
   subtotale_lordo = PrezzoUnitario × Quantita
   riga.Subtotale  = subtotale_lordo − (subtotale_lordo × ScontoPercentuale / 100)
                     └─ sconto di RIGA applicato qui

2. totaleRighe = somma di tutti i riga.Subtotale

3. totaleConSconto = totaleRighe − (totaleRighe × ScontoTotale / 100)
                     └─ sconto GLOBALE del preventivo (default 0)

4. quote.Totale = PricingHelper.AddVat(totaleConSconto)   // × 1.22 (IVA 22%)
```

Esempio: 1 prodotto a 100€ × 10 pz, sconto riga 10%, sconto globale 0%
→ riga = 1000 − 100 = **900** → globale = 900 → +IVA = 900 × 1.22 = **1098€**

Ordine sconti: **riga → globale → IVA**. Il `Totale` salvato è **IVA inclusa**.

---

## Assunti e stranezze da conoscere

> Importante per evitare bug — leggi prima di toccare il file.

1. **IVA su `CreaPreventivo` ora è corretta (22%) via `PricingHelper.AddVat`.** ⚠️ Ma il `CLAUDE.md` avverte ancora *"CreaPreventivo usa 20% — bug noto"*: la doc è **disallineata** dal codice (il file risulta modificato in git). Verifica con il team quale è la verità prima di assumere.

2. **`CalculateTotal` duplica la logica IVA** con `1.22m` hardcoded invece di usare `PricingHelper.AddVat` → viola la regola "non duplicare la logica IVA". Inoltre **non** applica lo sconto globale (`ScontoTotale`): dà un risultato **diverso** da `CreaPreventivo`. Metodo incoerente e morto.

3. **Lo sconto volume non è mai applicato.** `PricingHelper.ApplicaScontoVolume` (2% oltre 1.000€, 5% oltre 5.000€) esiste ma `CreaPreventivo` non lo chiama. Lo sconto volume documentato **non è cablato** nella creazione preventivi.

4. **`ScontoTotale` è una percentuale, non un importo.** Il nome suggerisce un valore assoluto ma viene usato come `/100`. L'endpoint `POST /api/quotes` **non passa mai** `scontoTotale` → di fatto è sempre **0**.

5. **`AggiornaStato` non valida lo stato.** Accetta qualunque stringa: puoi scrivere `"Pippo"` e viene salvato. Nessun controllo sulla macchina a stati.

6. **Nessun arrotondamento.** `PricingHelper.RoundPrice` esiste ma non viene usato qui → il `Totale` può avere molte cifre decimali.

7. **`Totale` salva solo il lordo IVA inclusa.** Imponibile e importo IVA non sono memorizzati separatamente: per scorporarli devi ricalcolare.

8. **`PrezzoUnitario` nasce da un `float`.** L'endpoint fa `(decimal)product.Prezzo` (`Product.Prezzo` è `float` per bug legacy) → possibili imprecisioni a monte.

9. **`NumeroPreventivo` usa `Random.Shared.Next(1000,9999)`** → non garantito univoco, collisione possibile nello stesso giorno.

10. **`DateTime.Now` (ora locale), non `UtcNow`** — attenzione con fusi/server.
