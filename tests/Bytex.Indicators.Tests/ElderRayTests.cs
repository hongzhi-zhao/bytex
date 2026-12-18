using Bytex.Core.Indicators;
using Bytex.Indicators.Tests.Support;

namespace Bytex.Indicators.Tests;

// Elder Ray: Bull Power = high - EMA(period) of the close, Bear Power = low -
// EMA(period) of the close. The EMA seeds at the first close and then moves
// by alpha = 2 / (period + 1) of the gap to each new close, the same EMA the
// rest of the library uses. Expectations below are derived by hand from that
// recurrence, not read off the implementation.
public class ElderRayTests
{
    [Fact]
    public void Values_match_a_hand_computed_table()
    {
        // period 3, alpha = 1/2. EMA seeds at the first close.
        // bar   H   L   C    EMA    Bull = H-EMA   Bear = L-EMA
        // 1     10  8   9    9      1              -1
        // 2     12  9   11   10     2              -1
        // 3     11  7   8    9      2              -2
        // 4     13  10  13   11     2              -1
        // 5     12  10  10   10.5   1.5            -0.5
        // 6     9   6   7    8.75   0.25           -2.75
        ElderRay elder = new(3);

        elder.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        Assert.False(elder.IsInitialized);
        Check.Close(1m, elder.BullPower);
        Check.Close(-1m, elder.BearPower);

        elder.Update(Make.Bar(high: 12m, low: 9m, close: 11m));
        Assert.False(elder.IsInitialized);
        Check.Close(2m, elder.BullPower);
        Check.Close(-1m, elder.BearPower);

        elder.Update(Make.Bar(high: 11m, low: 7m, close: 8m));
        Assert.True(elder.IsInitialized);
        Check.Close(2m, elder.BullPower);
        Check.Close(-2m, elder.BearPower);

        elder.Update(Make.Bar(high: 13m, low: 10m, close: 13m));
        Check.Close(2m, elder.BullPower);
        Check.Close(-1m, elder.BearPower);

        elder.Update(Make.Bar(high: 12m, low: 10m, close: 10m));
        Check.Close(1.5m, elder.BullPower);
        Check.Close(-0.5m, elder.BearPower);

        elder.Update(Make.Bar(high: 9m, low: 6m, close: 7m));
        Check.Close(0.25m, elder.BullPower);
        Check.Close(-2.75m, elder.BearPower);
    }

    [Fact]
    public void Default_period_initializes_on_the_thirteenth_bar()
    {
        // alpha = 2/14 = 1/7. Twelve closes of 100 hold the EMA at 100.
        ElderRay elder = new();
        for (int i = 0; i < 12; i++)
        {
            elder.Update(Make.Bar(high: 101m, low: 99m, close: 100m));
            Assert.False(elder.IsInitialized);
        }

        // Bar 13: EMA still 100, so Bull = 105 - 100, Bear = 98 - 100.
        elder.Update(Make.Bar(high: 105m, low: 98m, close: 100m));
        Assert.True(elder.IsInitialized);
        Check.Close(5m, elder.BullPower);
        Check.Close(-2m, elder.BearPower);

        // Bar 14: EMA = 100 + (107 - 100) / 7 = 101.
        elder.Update(Make.Bar(high: 110m, low: 99m, close: 107m));
        Check.Close(9m, elder.BullPower);
        Check.Close(-2m, elder.BearPower);
    }

    [Fact]
    public void Flat_market_reads_zero_on_both_sides()
    {
        ElderRay elder = new(3);
        elder.Update(Make.Bar(high: 50m, low: 50m, close: 50m));
        elder.Update(Make.Bar(high: 50m, low: 50m, close: 50m));
        elder.Update(Make.Bar(high: 50m, low: 50m, close: 50m));

        Assert.True(elder.IsInitialized);
        Check.Close(0m, elder.BullPower);
        Check.Close(0m, elder.BearPower);
    }

    [Fact]
    public void Bull_minus_bear_is_the_bar_range()
    {
        // Both powers subtract the same EMA, so their gap is high - low
        // whatever the EMA has converged to.
        ElderRay elder = new(3);
        elder.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        elder.Update(Make.Bar(high: 12m, low: 9m, close: 11m));
        elder.Update(Make.Bar(high: 14m, low: 6m, close: 7m));

        Check.Close(8m, elder.BullPower - elder.BearPower);
        Assert.True(elder.BullPower >= elder.BearPower);
    }

    [Fact]
    public void Raw_values_are_flat_bars_so_both_powers_agree()
    {
        // period 2, alpha = 2/3. A raw value is a bar with high = low = close,
        // so Bull = Bear = value - EMA.
        // value 10: EMA = 10 (seed), powers 0.
        // value 20: EMA = 10 + 20/3 = 50/3, powers = 20 - 50/3 = 10/3.
        ElderRay elder = new(2);

        elder.UpdateRaw(10m);
        Check.Close(0m, elder.BullPower);
        Check.Close(0m, elder.BearPower);

        elder.UpdateRaw(20m);
        Assert.True(elder.IsInitialized);
        Check.Close(10m / 3m, elder.BullPower);
        Check.Close(10m / 3m, elder.BearPower);
    }

    [Fact]
    public void Reset_clears_state_and_warmup_starts_over()
    {
        ElderRay elder = new(2);
        elder.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        elder.Update(Make.Bar(high: 12m, low: 9m, close: 12m));
        Assert.True(elder.IsInitialized);

        elder.Reset();

        Assert.False(elder.HasInputs);
        Assert.False(elder.IsInitialized);
        Check.Close(0m, elder.BullPower);
        Check.Close(0m, elder.BearPower);

        // The EMA seeds again at the first new close: EMA = 10, then
        // EMA = 10 + (13 - 10) * 2/3 = 12.
        elder.Update(Make.Bar(high: 12m, low: 9m, close: 10m));
        Assert.False(elder.IsInitialized);
        Check.Close(2m, elder.BullPower);
        Check.Close(-1m, elder.BearPower);

        elder.Update(Make.Bar(high: 13m, low: 11m, close: 13m));
        Assert.True(elder.IsInitialized);
        Check.Close(1m, elder.BullPower);
        Check.Close(-1m, elder.BearPower);
    }

    [Fact]
    public void Factory_creates_it_under_elderray()
    {
        BuiltinIndicatorFactory factory = new();
        IIndicator indicator = factory.Create("ELDERRAY", new Dictionary<string, string> { ["period"] = "3" });

        ElderRay elder = Assert.IsType<ElderRay>(indicator);
        elder.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        elder.Update(Make.Bar(high: 12m, low: 9m, close: 11m));
        elder.Update(Make.Bar(high: 11m, low: 7m, close: 8m));
        Check.Close(2m, elder.BullPower);
        Check.Close(-2m, elder.BearPower);
    }

    [Fact]
    public void Period_below_one_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ElderRay(0));
    }
}
