# Milestones

The owner approves milestones in conversation; this file only records them. Conventions: `.frogbox/docs/CONVENTIONS.md`.
Statuses: Proposed -> Approved -> In progress -> Delivered -> Accepted (or Rejected / Parked).

## Current

### M001 - From Garage to Factory
- Status: Delivered 2026-12-30, played by the owner 2026-12-31, who was very pleased with its potential and approved M002 on top of it. Formal acceptance still open. Checkpoint: commit `8d1f57a`, branch `m001-garage-to-factory`
- Target version: 0.1.0, set when the owner accepts
- Scope: complete playable vertical slice, 1908 onwards. Main menu, new company, design, purchasing, production, workforce, one regional market with three buyer groups, two autonomous rivals, reliability consequences, period newspaper, financial reports, save and load. Factory Planning and Live at 24 px/m, design workshop at 32 px/m; the Visual Lab stays available from the main menu.
- Out of scope (directions preserved, not started): own engine development, component manufacturing, later eras and automation, international markets, visual offices, R&D, hybrid/electric/hydrogen, detailed recalls and investigations, later-era media.
- Acceptance (owner tests): the loop design > buy > configure > build > sell > review > reinvest for 30-60 minutes; both an affordable and an expensive strategy; checklist in [M001_GARAGE_TO_FACTORY.md](M001_GARAGE_TO_FACTORY.md#playtest-checklist).
- Build required: yes (Win64)

### M002 - Markets & Innovation
- Status: Delivered 2026-12-31, awaiting the owner's playtest. Branch `m002-markets-innovation`, based on `8d1f57a`
- Target version: set when the owner approves a release
- Playtest findings from M001 that shaped the scope:
  - Building a line station by station and connecting them afterwards is awkward; construction should start from the route.
  - Connection icons only updated when the clock ran, so a line could not be checked while paused.
  - It was unclear which station can follow which, and what was missing.
  - Shed doors could stand in the middle of the floor; cars should leave through an outer wall.
  - Every line built every model; lines need their own model.
  - Problems went unnoticed on other screens.
  - One anonymous region and a fully open parts catalogue gave the later game too little to aim for.
- Scope:
  1. Route-first factory construction: drawn directed routes, snapping stations, lines as selectable entities, immediate validation while paused, dispatch doors in outer walls.
  2. A model per line, per-line pause and statistics, retooling that depends on the parts that differ.
  3. Internal memos and an inbox reachable from every screen, separate from the newspapers, without repeated reports.
  4. World map, choice of starting city with researched regional differences, paid expansion of sales reach.
  5. Rivals with home regions, territories and product ranges; explained results per market.
  6. Research and development with founder and engineers; unlocks usable parts and manufacturing methods.
  7. Integration, balance, save and load, M001 saves preserved.
- Out of scope (stays in the GDD): full historical campaign, modern machinery and automation, own engine manufacture, hybrid and electric cars, simulated offices, trade regulations in detail, accident investigations and recalls.
- Acceptance (owner tests): checklist in [M002_MARKETS_AND_INNOVATION.md](M002_MARKETS_AND_INNOVATION.md#playtest-checklist)
- Build required: yes (Win64), shared as a draft GitHub prerelease with screenshots

<!-- Template - copy above this comment when a milestone is approved:
### M003 - <title>
- Status: Approved (YYYY-MM-DD)
- Target version: 0.1.0
- Scope:
- Out of scope:
- Acceptance (owner tests):
- Build required: no | yes (Win64)
-->

## History

| ID | Title | Status | Version | Date | Notes |
| --- | --- | --- | --- | --- | --- |
| M000 | Visual Lab | Accepted | - | 2026-12-30 | Owner accepted the refined lab and approved the visual direction. Commit `18d796c`, branch `m000-visual-lab`. Handover: [M000_VISUAL_LAB.md](M000_VISUAL_LAB.md) |
