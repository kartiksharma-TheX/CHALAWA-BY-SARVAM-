# DEVELOPMENT ROADMAP — APEX: WORLD TOUR

**Horizon: phone-buildable sprint → Early Access quality pass.** Dates are targets, not guarantees.

## Now — Stabilization sprint (week of 2027-01-01)

- [x] Phases 1–2: foundation, URP, input, physics shell
- [x] Phases 3–4: Tokyo Neon playable + AI rivals
- [x] Phase 5: garage, 38-car roster (31 original + APEX Concept One real mesh + 6 CC0 imports), upgrades, customization
- [x] Phase 6: all 13 race modes
- [x] Phase 7 (partial): 8 maps defined; Tokyo Neon fully dressed
- [x] Phase 8 (partial): full UI shell, generated audio, procedural camera rig
- [x] CI: static gates + Unity APK workflow
- [ ] **UNITY VERIFICATION WINDOW (next CI run):** scene generation, URP asset wiring, full compile, EditMode test run, APK build → published as GitHub Release
- [ ] In-editor camera/physics tuning (drive 3 laps Tokyo Neon, record findings in TEST_REPORT)
- [ ] Android device smoke test (Pixel/One UI): frame pacing, touch latency, heat

## Next — Content depth (2–3 weeks)

- Dress the remaining seven destinations to Tokyo Neon's bar (props per map: Dubai billboards+sand FX, Alpine tunnels+snow banks, Miami palms+sunset grade, London rain neon+bus shelters, Italian cliffs+cypress, Industrial fog volumes+gantries, Hyperloop banked ring+light rails)
- Addressables split: per-map bundles + car livery textures
- VFX pass: nitro flames, drift smoke, impact sparks, rain streaks, underglow light cookies
- Haptics (vibration toggle is wired; hook Android vibration on nitro/impacts)
- Difficulty director: adaptive rubber-band tuned against real playtest telemetry
- Photo mode and 60fps replay theater (deterministic input log)

## Later — Roadmap 2027

| Milestone | Target |
|---|---|
| v0.2 — Early Access alpha | 2027-02 · full 8-map dressing, tuned AI, daily challenge rotation live |
| v0.5 — Console-quality polish | 2027-04 · post FX (bloom, motion blur, film grain), adaptive music layers |
| v0.8 — Online foundations | 2027-06 · live leaderboards (best laps), account-free async ghosts |
| v1.0 — Full launch | 2027-09 · 40+ cars (Legends Pack: Group B homage — original designs), 4 more maps |

## Risks & open items

1. **Editor access** — every build claim rides on the Android CI workflow succeeding; until the first green APK run, project state is "source-complete, editor-unverified".
2. **Physics tuning** — arcade-sim curves need instrument feedback; plan a 20-scenario test lap telemetry capture (input replay) via `RaceSession` mode timers.
3. **Android memory** — procedural generation keeps heap small; URP asset loads must be audited on 3 GB RAM devices (Redmi/Moto G class).
4. **License hygiene** — ASSET_MANIFEST is enforced; any external asset needs review before merge.
5. **Save migration** — schema versioned; v1→v2 migration must land with first public build.
