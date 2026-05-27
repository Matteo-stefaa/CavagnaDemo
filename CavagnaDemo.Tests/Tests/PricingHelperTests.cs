namespace CavagnaDemo.Tests.Tests;

public class PricingHelperTests
{
    [Theory]
    [InlineData(100, 122)]
    [InlineData(0, 0)]
    [InlineData(50, 61)]
    public void AddVat_ReturnsCorrectAmount(decimal input, decimal expected)
    {
        var result = PricingHelper.AddVat(input);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalcolaConIVA_ReturnsFloatWithVat()
    {
        var result = PricingHelper.CalcolaConIVA(100f);
        Assert.Equal(122f, result, precision: 4);
    }

    [Fact]
    public void ApplicaScontoVolume_Under1000_NoDiscount()
    {
        var result = PricingHelper.ApplicaScontoVolume(500m);
        Assert.Equal(500m, result);
    }

    [Fact]
    public void ApplicaScontoVolume_Exactly1000_NoDiscount()
    {
        // soglia è > 1000, non >= 1000
        var result = PricingHelper.ApplicaScontoVolume(1000m);
        Assert.Equal(1000m, result);
    }

    [Fact]
    public void ApplicaScontoVolume_Above1000_Applies2Percent()
    {
        var result = PricingHelper.ApplicaScontoVolume(2000m);
        Assert.Equal(1960m, result);
    }

    [Fact]
    public void ApplicaScontoVolume_Exactly5000_Applies2Percent()
    {
        // soglia è > 5000, non >= 5000
        var result = PricingHelper.ApplicaScontoVolume(5000m);
        Assert.Equal(4900m, result);
    }

    [Fact]
    public void ApplicaScontoVolume_Above5000_Applies5Percent()
    {
        var result = PricingHelper.ApplicaScontoVolume(6000m);
        Assert.Equal(5700m, result);
    }

    [Fact]
    public void RoundPrice_RoundsToTwoDecimals()
    {
        var result = PricingHelper.RoundPrice(1.555m);
        Assert.Equal(2, decimal.GetBits(result)[3] >> 16 & 0xFF);
        Assert.Equal(1.56m, result);
    }

    [Fact]
    public void RoundPrice_NoRoundingNeeded_ReturnsUnchanged()
    {
        var result = PricingHelper.RoundPrice(10.50m);
        Assert.Equal(10.50m, result);
    }
}
