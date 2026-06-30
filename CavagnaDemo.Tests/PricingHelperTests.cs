using CavagnaDemo.Services;

namespace CavagnaDemo.Tests;

public class PricingHelperTests
{
    // ────────────────────────────────────────────────────────────
    // TEST REGRESSIONE BUG — devono FALLIRE finché i bug non sono corretti
    // ────────────────────────────────────────────────────────────

    [Fact]
    public void Bug04_RoundPrice_ValoreMezzopunto_DeveUsareAwayFromZero()
    {
        // HIGH — PricingHelper.cs:29
        // Il commento dice "il sistema contabile si aspetta AwayFromZero"
        // ma il codice usa Math.Round(price, 2) → MidpointRounding.ToEven (banker's rounding).
        //
        // 2.345 al punto medio tra 2.34 e 2.35:
        //   ToEven (attuale):       → 2.34  (4 è pari)
        //   AwayFromZero (atteso):  → 2.35
        var prezzo = 2.345m;

        var risultato = PricingHelper.RoundPrice(prezzo);

        Assert.Equal(2.35m, risultato);
        // FAILS: ritorna 2.34m perché usa MidpointRounding.ToEven
    }

    [Theory]
    [InlineData(0.005, 0.01)]  // ToEven → 0.00 (0 è pari), AwayFromZero → 0.01
    [InlineData(1.125, 1.13)]  // ToEven → 1.12 (2 è pari), AwayFromZero → 1.13
    [InlineData(3.455, 3.46)]  // ToEven → 3.46 (6 è pari) — questo PASSA anche con ToEven
    public void Bug04_RoundPrice_CasiMezzopunto_AwayFromZero(double prezzoDouble, double attesoDouble)
    {
        // Verifica sistematica: qualsiasi valore x.xx5 deve arrotondare verso l'alto.
        var prezzo = (decimal)prezzoDouble;
        var atteso = (decimal)attesoDouble;

        var risultato = PricingHelper.RoundPrice(prezzo);

        Assert.Equal(atteso, risultato);
        // FAILS per 0.005 e 1.125: ToEven produce risultato diverso da AwayFromZero
    }
}