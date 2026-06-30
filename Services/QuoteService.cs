using CavagnaDemo.Data;
using CavagnaDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace CavagnaDemo.Services;

public class QuoteService
{
    private readonly CavagnaDbContext _db;

    public QuoteService(CavagnaDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Restituisce tutti i preventivi con <see cref="Quote.Customer"/> e <see cref="Quote.Righe"/> caricati.
    /// </summary>
    /// <returns>Lista di tutti i preventivi presenti a DB (nessun filtro, nessun ordinamento).</returns>
    /// <remarks>
    /// ⚠ A differenza di <see cref="OttieniPreventivo"/>, NON include <c>Righe.Product</c>:
    /// la navigation property del prodotto su ogni riga resta null.
    /// </remarks>
    public async Task<List<Quote>> GetAll()
    {
        return await _db.Quotes
            .Include(q => q.Customer)
            .Include(q => q.Righe)
            .ToListAsync();
    }

    /// <summary>
    /// Carica un singolo preventivo per id, con <see cref="Quote.Customer"/>, <see cref="Quote.Righe"/>
    /// e il <c>Product</c> di ogni riga.
    /// </summary>
    /// <param name="id">Id del preventivo da cercare.</param>
    /// <returns>Il preventivo, oppure <c>null</c> se non esiste.</returns>
    /// <remarks>
    /// Unico metodo che popola <c>Righe.Product</c> (eager load completo Customer + Righe + Product),
    /// al contrario di <see cref="GetAll"/> che lascia il prodotto delle righe null.
    /// </remarks>
    public async Task<Quote?> OttieniPreventivo(int id)
    {
        return await _db.Quotes
            .Include(q => q.Customer)
            .Include(q => q.Righe)
                .ThenInclude(r => r.Product)
            .FirstOrDefaultAsync(q => q.Id == id);
    }

    /// <summary>
    /// Crea e persiste un nuovo preventivo a partire dalle righe fornite.
    /// </summary>
    /// <param name="customerId">Id del cliente intestatario (non viene verificata l'esistenza del cliente).</param>
    /// <param name="righe">Righe del preventivo; <c>Subtotale</c> viene (ri)calcolato e sovrascritto.</param>
    /// <param name="scontoTotale">Sconto globale espresso in percentuale (default 0).</param>
    /// <returns>Il preventivo creato e già salvato a DB (con <c>Id</c> valorizzato).</returns>
    /// <remarks>
    /// Comportamento reale:
    /// <list type="bullet">
    ///   <item>Stato iniziale <c>"Bozza"</c>, <c>DataCreazione</c> = ora, <c>DataScadenza</c> = ora + 30 giorni.</item>
    ///   <item><c>NumeroPreventivo</c> = <c>"PRV-{yyyyMMdd}-{numero casuale 1000-9999}"</c>.</item>
    ///   <item>Per ogni riga calcola <c>Subtotale</c> = PrezzoUnitario × Quantita meno lo sconto riga (<c>ScontoPercentuale</c>).</item>
    ///   <item>Somma i subtotali, applica <paramref name="scontoTotale"/> come percentuale e aggiunge l'IVA tramite <see cref="PricingHelper.AddVat"/>; il risultato finisce in <see cref="Quote.Totale"/> (IVA inclusa).</item>
    /// </list>
    /// Assunti e incoerenze:
    /// <list type="bullet">
    ///   <item>⚠ CLAUDE.md indica che questo metodo applica un'IVA al 20% (bug noto): NON è vero nel codice attuale, usa <see cref="PricingHelper.AddVat"/> al 22%. La nota in CLAUDE.md è disallineata rispetto al codice.</item>
    ///   <item>⚠ <paramref name="scontoTotale"/> è interpretato come PERCENTUALE, non come importo assoluto, nonostante il tipo <c>decimal</c> e il default 0.</item>
    ///   <item>⚠ NON viene applicato lo sconto volume (<see cref="PricingHelper.ApplicaScontoVolume"/>): la scontistica per fascia di importo è ignorata qui.</item>
    ///   <item>⚠ <c>NumeroPreventivo</c> usa <see cref="System.Random"/>: nessuna garanzia di univocità, possibili collisioni.</item>
    ///   <item>⚠ La lista <paramref name="righe"/> viene usata direttamente e i suoi <c>Subtotale</c> vengono modificati in place.</item>
    /// </list>
    /// </remarks>
    public async Task<Quote> CreaPreventivo(int customerId, List<QuoteItem> righe, decimal scontoTotale = 0)
    {
        var quote = new Quote
        {
            CustomerId = customerId,
            DataCreazione = DateTime.Now,
            DataScadenza = DateTime.Now.AddDays(30),
            NumeroPreventivo = $"PRV-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Stato = "Bozza",
            Righe = righe,
            ScontoTotale = scontoTotale
        };

        // Calcola subtotale per riga
        foreach (var r in righe)
        {
            var subtotale = r.PrezzoUnitario * r.Quantita;
            r.Subtotale = subtotale - (subtotale * r.ScontoPercentuale / 100m);
        }

        // Applica eventuale sconto globale e IVA
        var totaleRighe = righe.Sum(r => r.Subtotale);
        var totaleConSconto = totaleRighe - (totaleRighe * quote.ScontoTotale / 100m);
        quote.Totale = PricingHelper.AddVat(totaleConSconto);

        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync();
        return quote;
    }

    /// <summary>
    /// Aggiorna lo stato di un preventivo e salva.
    /// </summary>
    /// <param name="quoteId">Id del preventivo da aggiornare.</param>
    /// <param name="nuovoStato">Nuovo valore di stato (stringa libera, non validata).</param>
    /// <returns><c>true</c> se il preventivo esiste ed è stato aggiornato; <c>false</c> se non trovato.</returns>
    /// <remarks>
    /// ⚠ NESSUNA validazione: <paramref name="nuovoStato"/> viene scritto così com'è.
    /// Non è verificato contro la macchina a stati (Bozza → Inviato → Accettato/Rifiutato),
    /// quindi è possibile impostare stati arbitrari o transizioni non valide.
    /// </remarks>
    private static readonly HashSet<string> StatiValidi = new() { "Bozza", "Inviato", "Accettato", "Rifiutato" };

    public async Task<bool> AggiornaStato(int quoteId, string nuovoStato)
    {
        if (!StatiValidi.Contains(nuovoStato))
        {
            return false;
        }

        var quote = await _db.Quotes.FindAsync(quoteId);
        if (quote == null)
        {
            return false;
        }

        quote.Stato = nuovoStato;
        await _db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Ricalcola il totale di un preventivo (IVA inclusa) a partire dalle sue righe, senza persistere nulla.
    /// Per ogni riga: PrezzoUnitario × Quantita meno lo sconto riga, poi sull'intero totale applica l'IVA 22%.
    /// </summary>
    /// <param name="quote">Preventivo di cui calcolare il totale (deve avere <c>Righe</c> popolate).</param>
    /// <returns>Totale IVA inclusa, senza lo sconto globale del preventivo.</returns>
    /// <remarks>
    /// ⚠ Duplica la logica IVA con un <c>* 1.22m</c> hard-coded invece di usare <see cref="PricingHelper.AddVat"/>
    /// (viola la regola "non duplicare la logica IVA").
    /// ⚠ IGNORA <see cref="Quote.ScontoTotale"/> (lo sconto globale): per lo stesso preventivo restituisce
    /// un valore DIVERSO da quello calcolato in <see cref="CreaPreventivo"/> quando lo sconto globale è ≠ 0.
    /// ⚠ Presuppone che <c>quote.Righe</c> sia caricato; se è null solleva <see cref="System.NullReferenceException"/>.
    /// </remarks>
    // Calcolo totale a parte (potrebbe servire)
    public decimal CalculateTotal(Quote quote)
    {
        decimal total = 0;
        foreach (var r in quote.Righe)
        {
            var sub = r.PrezzoUnitario * r.Quantita;
            total += sub - (sub * r.ScontoPercentuale / 100m);
        }

        total -= total * quote.ScontoTotale / 100m;

        return PricingHelper.AddVat(total);
    }
}