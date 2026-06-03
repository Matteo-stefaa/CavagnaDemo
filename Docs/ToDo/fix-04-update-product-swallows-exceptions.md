# Spec: Fix #4 — `UpdateProduct` swallows tutte le eccezioni

## Priorità: P2 — Alta severità

## Obiettivo

Rimuovere il `catch (Exception)` generico da `UpdateProduct` che nasconde silenziosamente errori reali (concurrency conflict, constraint violation, errore DB), rendendo impossibile diagnosticare i problemi in produzione.

---

## File da modificare

| File | Modifica |
|------|----------|
| `Services/ProductService.cs` | Riscrivere `UpdateProduct` senza try/catch generico |

---

## Comportamento attuale

```csharp
public async Task<bool> UpdateProduct(Product product)
{
    try
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync();
        return true;
    }
    catch (Exception)
    {
        return false;
    }
}
```

**Problema:** Qualsiasi eccezione — `DbUpdateConcurrencyException`, `DbUpdateException`, errori di rete, violazioni FK — viene inghiottita e restituisce `false`. Il chiamante non può distinguere "prodotto non trovato" da "database irraggiungibile".

---

## Fix

Sostituire con verifica esplicita dell'esistenza. `false` significa solo "id non trovato". Tutte le altre eccezioni propagano normalmente.

```csharp
public async Task<bool> UpdateProduct(Product product)
{
    var exists = await _db.Products.AnyAsync(p => p.Id == product.Id);
    if (!exists) return false;

    _db.Products.Update(product);
    await _db.SaveChangesAsync();
    return true;
}
```

### Semantica del valore di ritorno dopo il fix

| Caso | Risultato |
|------|-----------|
| Prodotto trovato e aggiornato | `true` |
| Prodotto non trovato (`Id` inesistente) | `false` |
| Errore DB / concurrency | eccezione propagata al chiamante |

---

## Impatto sull'endpoint

Con questo fix, `PUT /api/products/{id}` che restituisce `false` significa prodotto non trovato → risposta corretta `404 Not Found` (vedi Fix #5 per l'endpoint aggiornato).

---

## Vincoli

1. Non aggiungere logging nel service — non è il pattern del progetto.
2. Non catturare `DbUpdateConcurrencyException` a meno che non ci sia logica di retry esplicita da implementare.
3. La query `AnyAsync` aggiunge un round-trip DB — accettabile dato il contesto B2B a basso volume.

---

## Definizione di fatto

- [ ] `UpdateProduct` non contiene `catch (Exception)`
- [ ] `UpdateProduct` restituisce `false` solo quando `Id` non esiste nel DB
- [ ] Un errore DB reale durante `SaveChangesAsync` causa eccezione propagata (non `false`)
- [ ] `dotnet build` senza errori
