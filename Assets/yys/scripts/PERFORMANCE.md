# Performance Verification

The project records Unity Profiler markers for game-data loading, skill resolution, turn-queue refresh, floating combat text, and Buff UI refresh.

## Verification workflow

1. Create a Development Build and attach the Unity Profiler.
2. Enter and leave battle ten times through the normal transition scene.
3. Capture CPU and Memory Profiler data before the first battle and after the tenth return.
4. Confirm pooled floating text and Buff icons stop creating objects after warm-up.
5. Confirm `[PerformanceCheckpoint]` reports zero Addressables handles after returning to a scene that does not require game data.

Record measured values here after profiling; do not substitute estimates.

## Verified build baseline

- Addressables local content build: 23.42 s.
- Windows Development Build: 345,130,716 bytes in 37.57 s, 0 build errors.
- Headless player smoke test: initialized Unity 2022.3.62f3c1 and loaded the first scene without managed exceptions. Null graphics shader warnings are expected under `-nographics`.
- Build Settings reference scan: 7 scenes, 185 script references, 0 unresolved script GUIDs.
- Core EditMode suite: 13 passed, 0 failed.

The ten-cycle gameplay and Memory Profiler captures still require an interactive profiling session. Values below remain pending until those captures are recorded.

| Metric | Baseline | Optimized |
| --- | ---: | ---: |
| Game-data initialization time | pending | pending |
| Peak GC Allocated In Frame | pending | pending |
| Total used memory after 10 cycles | pending | pending |
| Floating text instances created after warm-up | pending | pending |
| Addressables handles after returning to main | pending | 0 expected |
