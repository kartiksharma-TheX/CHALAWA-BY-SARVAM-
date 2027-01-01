# GAME DESIGN DOCUMENT — APEX: WORLD TOUR

**Version 0.1.0 · Design & implementation record · 2027-01-01**

## 1. Vision

APEX: WORLD TOUR is a love letter to cinematic arcade racing and hypercar culture, rendered as an original IP. Players tour eight destinations, master thirty-one original vehicles across eight classes, climb five career acts and dismantle nine recurring rivals — ending with Kael Volkov, undefeated champion of the Hyperloop Grand Circuit.

Two design pillars:

1. **Spectacle at 300 km/h** — nitro, perfect boosts, drift-juking, camera FOV punch, synthetic synthwave score.
2. **Collection as progression** — every vehicle is distinct (model, audio profile, handling envelope), every upgrade measurably moves the needle.

## 2. Core pillars

| Pillar | Design translation |
|---|---|
| Spectacular high-speed racing | Nitro system with drift-exit perfect window (×1.5 + shockwave), speed-based FOV, rubber-banded-but-fair AI |
| Hypercar presentation | Original procedural models, deep metallic black flagship direction, carbon aero, quad exhausts |
| Living world | 8 destinations with unique layouts, weather (rain/wet/snow/sandstorm/fog), day/night lighting and prop dressing |
| Rivalry, not recycling | 9 hand-authored personalities with skill, aggression, braking and nitro heuristics |
| Meaningful progression | XP levels, credit economy, 31 cars, 7 upgrade lines × 5 levels, 12 achievements, career chapters |
| Fair competition | No teleport rubber-banding, capped adaptive aid (≤ ±8%), collisions with real consequences |

## 3. Vehicle classes & flagship direction

StreetSport · TunedPerformance · Supercar · Hypercar · TrackWeapon · ExtremeConcept · ElectricPerformance · ClassicPerformance.

The visual north star is a **deep metallic black hypercar** with wide rear tyres, sculpted fenders, a large carbon swan-neck wing, sculpted diffuser with quad tips, thin full-width red LED tail signature and low stance — realized as original geometry in `ApexMeshFactory`. Flagship: **Kaizen Blackwing** (Japanese, V12 hybrid, 12 unlock) and **Vantablack One** (Monaco, V12 hybrid, final-boss signature).

## 4. The eight destinations

| # | Map | Weather | Identity | Signature feature |
|---|---|---|---|---|
| 01 | Tokyo Neon District | Wet, night | Rain-slick expressways, neon canyons | Tunnel run + elevation sweep |
| 02 | Dubai Desert Highway | Sandstorm | Long interchange sweepers | 340 km/h main straight |
| 03 | Alpine Mountain Pass | Snow | Clifftop hairpins | Rock tunnels + whiteout fog |
| 04 | Miami Coastline | Clear (sunset) | Palms, pastel skyline | Coastal boulevard |
| 05 | London Night Circuit | Rain, night | Heritage facades + towers | Bridge & underpass |
| 06 | Italian Coast | Clear | Mediterranean switchbacks | Seaside cliffs |
| 07 | Industrial Night Run | Fog, night | Freight yards | Warehouse canyon |
| 08 | Hyperloop Grand Circuit | Clear, night | Futurist elevations | Banked high-speed ring |

Each has its own closed-spline layout, barriers, gantry, props, atmosphere and audio ambience; no two share geometry.

## 5. Race modes (all implemented)

Classic Circuit · Sprint · Elimination · Time Trial · Checkpoint Rush · Drift Challenge · Nitro Challenge · Rival Showdown · Championship Series · Final Boss · Daily Challenge · Career · Special Event.

Mode rules live in `RaceSession` (see TECHNICAL_ARCHITECTURE). Daily Challenge is date-seeded and awards double XP once per day per save.

## 6. AI rivals

Ryo "The Shinkansen" Kurogane (aggressive overtaker) · Petra "The Wall" Lindqvist (defensive) · Amara "Metronome" Osei (precision) · Luca "Laterale" Moretti (drift) · Danny "Nitrous" Reyes (nitro) · Yusuf "Shortline" Rahman (shortcut hunter) · Charlotte "The Professor" Beauchamp (professional) · Mateo "El Campeón" Vidal (adaptive champion) · Kael "Apex Predator" Volkov (final boss).

## 7. Economy

Credits from race rewards scale by finishing position and objective completion; XP feeds level 1→60. No real-money purchases, no loot boxes, no gambling. Starters: Kestrel S, Corsa Veloce (owned) — Halcyon E-S and everything above purchasable with earned credits.

## 8. Camera direction

Chase (default) · Close Chase · Hood · Cockpit — plus menu/garage orbit and results cinematic orbit. Speed-based FOV, nitro punch, impact shake with exponential decay.

## 9. Controls

Touch-first: steer buttons or tilt, GAS / BRAKE / DRIFT / N2O, pause on HUD. Sensitivity, layout (default/lefty/compact/minimal), tilt toggle, vibration toggle. Keyboard for desktop/editor.
