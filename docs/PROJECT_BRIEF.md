# CarForge — Project brief

Confirmed project facts and owner-approved priorities. Keep this brief short; it loads into every Claude session. For the substantial living design reference, read [GAME_DESIGN.md](GAME_DESIGN.md) before design or implementation work. The GDD distinguishes confirmed decisions, directions and proposals; do not treat all of it as an approved milestone. Read only the Current section of [MILESTONES.md](MILESTONES.md) for active scope.

- **Working game title / repository:** CarForge (FrogBox Games).
- **Unity version:** see `ProjectSettings/ProjectVersion.txt` (never change without owner approval).
- **Render pipeline:** run `.frogbox/scripts/detect.ps1` (never change without owner approval).
- **Target platforms:** Undecided; PC single-player is the initial design proposal.
- **Premise:** Original automotive company management game: design modular vehicles, build and optimize real production lines, sell to meaningful markets, and compete against other manufacturers.
- **Confirmed gameplay pillars:**
  - Modular vehicle construction with accessible choices; no automotive engineering degree required.
  - Detailed, visible and playable production lines, tied to real costs, quality, inventory and sales.
  - Price/quality fit is central; evolving markets and buyer segments favor different products.
  - Independent competing manufacturers participate in the world economy.
  - Icon-first, image-led UI where useful; concise hover tooltips instead of text-heavy buttons. Keep text for reports, essential information and clear feedback.
- **Approved visual direction:** original pixel art with modular 3D-to-2D sprites and cutaway factories. Both projections are intentional: angled top-down Planning (cars/workers hidden for clarity) and isometric Live (working machinery, visible cars/workers), sharing the same simulation. Densities: factory 24 px/m, design workshop 32 px/m. The Visual Lab stays available from the main menu as a developer tool.
- **Long-term design direction (not milestone scope):** birth of motoring to circa 2050 (working range ~1890–2050), beginning with a founder working in a small garage and quickly transitioning to management. Era-appropriate production equipment and staffing, visibly growing offices/departments and inventory, own engine/powertrain development and later hybrid/EV (possible hydrogen).
- **Code location:** `Assets/CarForge/` (`Core` = engine-free rules and simulation, `Lab` = sprite rendering and Visual Lab, `Game` = the playable game). Handovers: [M004_ENGINEERING_AND_REPUTATION.md](M004_ENGINEERING_AND_REPUTATION.md), [M003_INDUSTRIAL_AGE.md](M003_INDUSTRIAL_AGE.md), [M002_MARKETS_AND_INNOVATION.md](M002_MARKETS_AND_INNOVATION.md), [M001_GARAGE_TO_FACTORY.md](M001_GARAGE_TO_FACTORY.md), [M000_VISUAL_LAB.md](M000_VISUAL_LAB.md).
- **Out of scope unless separately approved:** recreating existing games or assets, mandatory detailed engine engineering, design proposals outside the active milestone.
- **Scope:** M001 (garage to small factory, from 1908), M002 (drawn production lines, world markets, research), M003 (1908 to about 1935, large factories, departments, sound) and M004 (own engines, quality and recalls, generations, contracts) are delivered; M001 to M004 await formal acceptance. No further milestone is activated by this brief or the GDD. Owner approval is required before implementation.

See [GAME_DESIGN.md](GAME_DESIGN.md) for detailed systems, classic inspirations (Detroit, Oil Imperium and Ports of Call), design rationale, UX, prototype questions, prioritization and open decisions.
