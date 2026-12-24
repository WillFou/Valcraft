# ValCraft 0.18 — Nature et faune

## Scope and compatibility

Cumulative candidate based on the 0.17.1 compilation fix. The five original region IDs, block IDs, `Progress` and the saved edit formats are unchanged. This release adds natural formations inside the five existing regions, not five additional macro-biomes. Old saves are not retrofitted with formations. Existing birds, butterflies, farm animals, dragons, quests and expeditions are retained.

## Player features

| Region | New formation | New decorative ground animal |
|---|---|---|
| Desert | Branching cacti and sandstone | Fennec |
| Volcano | Shale needles with sunstone tips | Mountain goat |
| Snow | Ice and polar crystals | Arctic fox |
| Enchanted forest | Giant glowing mushrooms | Enchanted deer |
| Tropical islands | Shallow-water coral branches | Turtle |
| Original valley / outside the five regions | Unchanged terrain | Deer |

- Create a **new world** to see natural formations. Up to three sites per region; unsuitable locations are skipped. The exact count is not guaranteed. Coordinates and names are logged at creation (`Valcraft 0.18: ... X=... Y=... Z=...`). These are small, mineable voxel formations; no new material or chest. There are no additional map markers in this version.
- Ground wildlife is also available in older worlds. It is decorative, does not attack, cannot be fed or tamed, and is not saved. Animals take short steps on suitable ground, animate their heads, tails and feet, and disappear when too far away, underground, or during high-altitude flight.
- **F8** toggles the new ground wildlife during play (session-only setting; the older flock and farm are unaffected). Up to four additional models are visible. A natural-ground survey is throttled to every 0.65 seconds and animation to about 30 Hz; shadow casting is disabled on these models. Unity Profiler marker: `Valcraft.Nature.Survey`.

## Design

`Valley.Nature.cs`: deterministic bounded search, after caches and expeditions, using existing blocks and an ordinary edit transaction preflight. Existing edited chunks and their neighbours, the central map, and fast-travel clearing are excluded. Ground-level cells require natural support. Every added cell must be natural air and inside its intended region. No new generation on reload; ordinary mining/demolition persists. Geometry and occupancy checks are conservative and may skip regions with no suitable location.

`Game.Nature.cs`: region-specific cube models, natural surface checks, bounded pool and local movement. PlayerPrefs, saved progress, farming logic and all previous shader files remain unchanged. Wildlife is reset on world change; while paused it is hidden. Surface checks are periodic, so after editing ground the model may disappear with a short delay.

## Qualification

1. Import Unity 6000.6.3f1 in a separate folder. Build Windows through Valcraft / Construire pour Windows.
2. Re-run the 0.17 cumulative recipe. Then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-NATURE.ps1
```

Expected final log marker: `VALCRAFT NATURE CHECK PASSED`. The dedicated Unity test checks 10 geometry variants, deterministic generation on a reference seed, preservation of old edits and chests, loading ordinary saved edits, construction of all six animal model types, ground placement in the original valley, bounded population, disabling and reset. It does not prove all seeds or all species have visible wildlife.

Manual tests:

- New world: inspect creation log coordinates; visit each generated formation. Look for terrain overlaps, inaccessible/unintentionally floating pieces, visual style and mining behaviour.
- Old world: compare existing buildings and regions with the backup. No new formations should be added.
- Wander in the original valley and each region; confirm appropriate wildlife when natural dry ground is nearby, no animal intersection with walls, natural walking, no active animals after high flight/cave transition or F8 off. Re-enable F8. Check change of region and world.
- Compare F3 FPS/frame time with F8 on and off in the same scene, same graphics profile, resolution, weather, camera and settings. Compare `Valcraft.Nature.Survey` in the Unity Profiler. No performance gain or frame-rate guarantee is claimed.
- Keep an untouched copy of 0.17.1 and of user saves; the 0.18 cumulative runtime qualification is pending.

`VERIFY-018.py` contains static wiring/package checks and an independent geometry/occupancy reference model. It is not a C# execution test. Actual C# compilation, Unity execution, generated terrain, all visual behaviour and performance have not been verified here.
