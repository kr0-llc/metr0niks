# Neon lighting GPU gate (2026-11-13)

Linux dev player, 1920x1080, seed 4242, `mobperf-100.json`, 45 s probes, RTX 3090 on OpenGLCore, merged tree (neon + origin/main 6254d42f). `-hldev "look neon off"` vs default. Three alternating pairs (off-on, on-off, off-on). No other Editor open. Gate: neon additions under 1.5 ms.

| Run | Frames | Avg ms | P50 | P95 | P99 | Max | Load (1/5/15 min at start) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| off1 | 10583 | 3.97 | 3.93 | 5.54 | 6.51 | 28 | 8.11 6.69 8.55 |
| on1 | 10514 | 4.00 | 3.95 | 5.57 | 6.47 | 10 | 6.53 6.47 8.36 |
| on2 | 10235 | 4.10 | 4.09 | 5.62 | 6.51 | 10 | 6.12 6.37 8.22 |
| off2 | 10245 | 4.10 | 4.08 | 5.60 | 6.46 | 13 | 5.44 6.12 8.03 |
| off3 | 10223 | 4.11 | 4.07 | 5.69 | 6.54 | 11 | 4.95 5.85 7.83 |
| on3 | 10002 | 4.20 | 4.18 | 5.81 | 6.70 | 10 | 10.30 7.06 8.12 |

Mean avg: off 4.06 ms, on 4.10 ms, delta +0.04 ms (P50 +0.05, P95 +0.06). Pair deltas +0.03, 0.00, +0.09.

**Verdict: under the gate by a wide margin, and not distinguishable from noise.** The load average was 5 to 10 on the 8-core CPU (not quiet: the build and test runs just before), the off runs span 3.97 to 4.11 on their own, and the on3 run started at load 10. What the data support: neon costs well under 1.5 ms at 1080p on this GPU; they cannot resolve a delta below about 0.1 ms. No GPU timer on OpenGLCore. Reports and logs: `{off,on}{1,2,3}.json/.log`, `load.txt`, `run.sh`.
