# Spec: Fix #1 — IVA calcolata inline in `/price-with-vat`

## Priorità: P1 — Bloccante

## Obiettivo

Eliminare il calcolo IVA duplicato nell'endpoint `GET /api/products/{id}/price-with-vat` e delegarlo a `PricingHelper.CalcolaConIVA`, rispettando la convenzione del progetto.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Api/ProductEndpoints.cs` | Sostituire `p.Prezzo * 1.22f` con `PricingHelper.CalcolaConIVA(p.Prezzo)` |

---

## Comportamento atteso

### Problema attuale

`Api/ProductEndpoints.cs:73` calcola il prezzo IVA inclusa inline:

```csharp
var prezzoIva = p.Prezzo * 1.22f;
```

Viola la convenzione CLAUDE.md: **"Non duplicare la logica IVA. Usa `PricingHelper`."**

### Fix

```csharp
var prezzoIva = PricingHelper.CalcolaConIVA(p.Prezzo);
```

`PricingHelper.CalcolaConIVA(float importo)` è già definito in `Services/PricingHelper.cs:12` e fa esattamente `importo * 1.22f`. Il risultato prodotto è identico — la modifica è puramente strutturale.

### Aggiunta using

Se non già presente, aggiungere in cima al file:

```csharp
using CavagnaDemo.Services;
```

---

## Vincoli

1. Il risultato numerico della response non deve cambiare.
2. Nessun nuovo metodo da aggiungere a `PricingHelper` — il metodo esiste già.
3. Non modificare la firma o la response shape dell'endpoint.

---

## Definizione di fatto

- [ ] `Api/ProductEndpoints.cs` non contiene più `* 1.22f` o `* 1.22m`
- [ ] L'endpoint `GET /api/products/{id}/price-with-vat` restituisce lo stesso valore di prima
- [ ] `dotnet build` senza errori
