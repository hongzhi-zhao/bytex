# Run report — DoraHacks hackathon

Prepared for the repository's Run report issue form
(`.github/ISSUE_TEMPLATE/run-report.yml`). Every number below is from an
actual run on 2026-12-18; nothing is estimated. Engine commit:
`a0e400c` (Hackathon (#2)).

## Operating system and version

Ubuntu 24.04.5 LTS, Linux 7.0.0-57-generic x86_64 (cloud VM).

## .NET SDK version

`dotnet --version` → 10.0.405 (installed with the official
dotnet-install script, channel 10.0, into a user directory; the
repository's `global.json` asks for 10.0.100 with `latestFeature`
roll-forward, which 10.0.405 satisfies).

## Quick start and EMA backtest

Full solution build: **passed** — 0 warnings, 0 errors.

```sh
dotnet run --project examples/Bytex.Examples -- backtest-ema-cross
```

**Passed.** Result summary from the run:

```text
Backtest fb1eaf8f6f5648049e06513d95d0520d (TRADER-001)
  Period:      2025-01-01T00:01:00.0000000Z -> 2025-01-04T11:20:00.0000000Z
  Iterations:  5000 in 2.315s
  Orders:      178   Positions: 86 (closed 86, open 0)
  Win rate:    22.1 %   Winners: 19   Losers: 67   Avg duration: 00:35:41.8604651
  [USDT] start 1,000,000.00  end 997,999.67  pnl -2,000.33 (-0.20%)  realized -2,000.33  unrealized 0.00  fees 4,544.20
           max drawdown 2,359.88 (0.24%)  sharpe -8.72  sortino -8.95  profit factor 0.60  expectancy -23.26
  [BTC] start 10.00  end 10.00  pnl 0.00 (0.00%)  realized 0.00  unrealized 0.00  fees 0.00
```

The example strategy loses a little on its built-in sample data,
mostly to fees (4,544.20 USDT of fees against a 2,000.33 USDT loss).
That reads as intended for a wiring demo: the fills, commissions and
accounting all show up in the log line by line, which made the engine
easy to follow.

## Live venue results

Command (see the environment note below for how it was run here):

```sh
BYTEX_LIVE_VENUE_TESTS=1 dotnet test tests/Bytex.Adapters.Tests --filter "FullyQualifiedName~Live"
```

Live history shape tests: **12 passed, 4 failed** (16 cases, 238.5s).

- Passed: OKX (okx-swap), KuCoin (kucoin-spot), Kraken (kraken-spot),
  Bitget (bitget-usdt), Gate (gate-futures), Hyperliquid — both the
  candle-shape and last-bar-of-window cases for each.
- Failed: Binance (binance-spot) — `GET /api/v3/exchangeInfo returned
  451` ("Service unavailable from a restricted location"); Bybit
  (bybit-linear) — `GET /v5/market/instruments-info returned 403`.
  Both are the venues refusing this network's exit location, not parse
  or shape failures: the requests never reached candle data.

Live instrument shape tests: **20 passed, 9 failed** (29 cases,
223.8s). The failures are the same two location refusals — Binance
spot/usdm/coinm (451) and Bybit spot/linear/inverse plus its two
derivative-field cases (403) — and one Kraken futures case that hit
the 30-second HttpClient timeout through this network's proxy.
Everything that could reach its venue passed, including OKX spot and
swap instrument listings.

An earlier attempt the same day also hit the 30-second HttpClient
timeout on several venues' instrument listings through this network's
proxy; on retry the same tests passed, so that was proxy latency, not
the adapters. The OKX live path was additionally exercised end to end
by a sandbox node run (OKX public spot feed, simulated execution)
which connected both websockets and processed live data without
errors.

Environment note: this sandbox blocks loopback TCP, so the vstest test
host cannot start here ("Received an invalid status line" from the
gateway). The suites were run with `xunit.console` in-process with
`BYTEX_LIVE_VENUE_TESTS=1` and the same test classes the filter
selects. Test projects that stub venues over loopback HTTP fail in
this sandbox for the same reason; the offline suites that do not need
loopback pass: Indicators 474/474, Documents 434/434, Data 274
(9 skipped), Backtest 728/728. One Core plugin-registry test fails
under the console runner on unmodified main too (assembly load
context type identity) and is unrelated to venue code.

## Live venue test log

```text
  Discovered:  Bytex.Adapters.Tests
  Starting:    Bytex.Adapters.Tests
    Bytex.Adapters.Tests.Live.LiveHistoryShapeTests.A_candle_still_has_the_shape_the_recordings_assert(family: "binance-spot") [FAIL]
      Bytex.Live.Network.VenueHttpException : GET /api/v3/exchangeInfo returned 451: {
        "code": 0,
        "msg": "Service unavailable from a restricted location according to 'b. Eligibility' in https://www.binance.com/en/terms. Please contact customer service if you believe you received this message in error."
      }
    Bytex.Adapters.Tests.Live.LiveHistoryShapeTests.A_candle_still_has_the_shape_the_recordings_assert(family: "bybit-linear") [FAIL]
      Bytex.Live.Network.VenueHttpException : GET /v5/market/instruments-info?category=linear&limit=1000 returned 403
    Bytex.Adapters.Tests.Live.LiveHistoryShapeTests.The_last_bar_of_a_window_is_the_one_that_opens_at_its_end(family: "binance-spot") [FAIL]
      Bytex.Live.Network.VenueHttpException : GET /api/v3/exchangeInfo returned 451
    Bytex.Adapters.Tests.Live.LiveHistoryShapeTests.The_last_bar_of_a_window_is_the_one_that_opens_at_its_end(family: "bybit-linear") [FAIL]
      Bytex.Live.Network.VenueHttpException : GET /v5/market/instruments-info?category=linear&limit=1000 returned 403
  Finished:    Bytex.Adapters.Tests
=== TEST EXECUTION SUMMARY ===
   Bytex.Adapters.Tests  Total: 16, Errors: 0, Failed: 4, Skipped: 0, Time: 238.529s
```

(The other 12 cases — OKX, KuCoin, Kraken, Bitget, Gate, Hyperliquid —
passed and print nothing at this verbosity.)

## What worked, what broke, and what was unclear?

Worked: clean build with zero warnings; the EMA quick-start backtest
ran first try and its per-fill log made the order lifecycle obvious;
document validation (`documents validate`) gives precise findings;
the sample catalog writer is deterministic (same seed, same SHA-256
across runs), which made strategy results exactly reproducible; the
OKX sandbox node connected and streamed live data with the simulated
venue matching against the real book.

Broke: nothing in the engine paths exercised here. The failures seen
were environmental: Binance and Bybit refuse this network's location
(451/403), and this sandbox's loopback-TCP block stops vstest and
loopback-stubbed adapter tests from running at all. One genuine
friction: a first sandbox start timed out at the node's 30-second
connection timeout while the OKX instrument list loaded slowly through
the proxy; the identical second attempt connected in about 2 seconds.
A longer default or a log line naming which client is still
connecting would make that easier to diagnose.

Unclear: for a first run it was not obvious that `dotnet test` needs
loopback TCP for the test host (that is a .NET platform fact, but a
one-line note in the contributing guide would save a confusing first
hour in locked-down sandboxes). The dotnet-install script also
reports "Cannot change ownership to uid 2001" on this VM and exits
non-zero even though the SDK is fully usable — an installer/VM quirk,
not a Bytex issue, recorded here so the environment description is
honest.

## Did you use AI during this run?

Yes. AI assistance was used to prepare this report and the accompanying
contributions; every command reported here was actually run and its
output pasted from the real run.

## Your first ten minutes in Bytex Studio (optional)

Not tried yet.
