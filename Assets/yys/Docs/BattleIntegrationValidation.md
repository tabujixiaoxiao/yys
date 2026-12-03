# 3v3 Battle Integration Validation

Generated: 2026-08-27T07:36:36.6157729Z UTC

- Result: **PASS**
- Scenarios: 5
- Determinism: 10/10 runs produced the same event sequence and result hash.
- Average GC/frame: 14711 bytes
- Peak GC/frame: 344446 bytes
- Average main thread: 0.939 ms

| Scenario | Result | Turns | Events | Hash | Handles after release | Errors |
|---|---|---:|---:|---:|---:|---|
| baseline-3v3 | PASS | 4 | 60 | 434416308 | 0 |  |
| passive-multihit-assist | PASS | 11 | 157 | 310923616 | 0 |  |
| shield-dispel-revive | PASS | 83 | 1049 | -2057214728 | 0 |  |
| speed-and-control | PASS | 6 | 92 | 695393404 | 0 |  |
| resource-pressure | PASS | 14 | 204 | 821130543 | 0 |  |

Raw machine-readable report: `BattleIntegrationValidation.json`.
