using Bytex.Core.Indicators;
using Bytex.Indicators.Tests.Support;

namespace Bytex.Indicators.Tests;

// Williams %R = -100 * (HH - close) / (HH - LL) over the last `period` bars,
// current bar included. Expectations below are derived by hand from that
// formula, not read off the implementation. A flat window (HH == LL) reads
// as the -50 midpoint, mirroring the Stochastics convention.
public class WilliamsPercentRTests
{
    [Fact]
    public void First_complete_window_matches_the_hand_computed_value()
    {
        // period 3; (high, low, close):
        //   (10, 8, 9), (12, 9, 10), (11, 8, 9)
        // Final window: HH = 12, LL = 8, close = 9
        // %R = -100 * (12 - 9) / (12 - 8) = -100 * 3 / 4 = -75
        WilliamsPercentR willr = new(3);
        willr.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        Assert.False(willr.IsInitialized);
        willr.Update(Make.Bar(high: 12m, low: 9m, close: 10m));
        Assert.False(willr.IsInitialized);

        willr.Update(Make.Bar(high: 11m, low: 8m, close: 9m));

        Assert.True(willr.IsInitialized);
        Check.Close(-75m, willr.Value);
    }

    [Fact]
    public void Values_match_a_hand_computed_table_as_the_window_rolls()
    {
        // period 3
        // bar   H   L   C    HH  LL   %R
        // 3     11  7   8    12  7    -100 * (12-8)/5   = -80
        // 4     13  10  13   13  7    -100 * (13-13)/6  = 0     (close at the highest high)
        // 5     12  10  10   13  7    -100 * (13-10)/6  = -50
        // 6     12  11  11   13  10   -100 * (13-11)/3  = -66.666...
        WilliamsPercentR willr = new(3);
        willr.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        willr.Update(Make.Bar(high: 12m, low: 9m, close: 11m));

        willr.Update(Make.Bar(high: 11m, low: 7m, close: 8m));
        Check.Close(-80m, willr.Value);

        willr.Update(Make.Bar(high: 13m, low: 10m, close: 13m));
        Check.Close(0m, willr.Value);

        willr.Update(Make.Bar(high: 12m, low: 10m, close: 10m));
        Check.Close(-50m, willr.Value);

        willr.Update(Make.Bar(high: 12m, low: 11m, close: 11m));
        Check.Close(-200m / 3m, willr.Value);

        // bar 7: window bars 5-7, HH = 12, LL = 9, close = 9 (at the lowest low)
        // %R = -100 * (12 - 9) / (12 - 9) = -100
        willr.Update(Make.Bar(high: 12m, low: 9m, close: 9m));
        Check.Close(-100m, willr.Value);
    }

    [Fact]
    public void Flat_window_reads_as_the_midpoint()
    {
        WilliamsPercentR willr = new(3);
        willr.Update(Make.Bar(high: 10m, low: 10m, close: 10m));
        willr.Update(Make.Bar(high: 10m, low: 10m, close: 10m));
        willr.Update(Make.Bar(high: 10m, low: 10m, close: 10m));

        Assert.True(willr.IsInitialized);
        Check.Close(-50m, willr.Value);
    }

    [Fact]
    public void Reset_clears_state_and_warmup_starts_over()
    {
        WilliamsPercentR willr = new(2);
        willr.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        willr.Update(Make.Bar(high: 12m, low: 9m, close: 12m));
        Assert.True(willr.IsInitialized);

        willr.Reset();

        Assert.False(willr.HasInputs);
        Assert.False(willr.IsInitialized);
        Check.Close(0m, willr.Value);

        // After reset the window holds only new bars: HH = 11, LL = 10, close = 10
        // %R = -100 * (11 - 10) / (11 - 10) = -100
        willr.Update(Make.Bar(high: 11m, low: 10m, close: 10m));
        willr.Update(Make.Bar(high: 11m, low: 10m, close: 10m));
        Check.Close(-100m, willr.Value);
    }

    [Fact]
    public void Factory_creates_it_under_willr()
    {
        BuiltinIndicatorFactory factory = new();
        IIndicator indicator = factory.Create("WILLR", new Dictionary<string, string> { ["period"] = "3" });

        WilliamsPercentR willr = Assert.IsType<WilliamsPercentR>(indicator);
        willr.Update(Make.Bar(high: 10m, low: 8m, close: 9m));
        willr.Update(Make.Bar(high: 12m, low: 9m, close: 10m));
        willr.Update(Make.Bar(high: 11m, low: 8m, close: 9m));
        Check.Close(-75m, willr.Value);
    }

    [Fact]
    public void Period_below_one_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WilliamsPercentR(0));
    }
}
