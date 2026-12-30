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
- **Visual direction to explore:** original pixel art / modular 3D-to-2D sprite generation; compare angled top-down and isometric. No final art style selected. Reference methods, not visuals, from existing projects.
- **Code location:** `Assets/CarForge/` (`Core` = engine-free rules and simulation, `Lab` = M000 presentation). Handover: [M000_VISUAL_LAB.md](M000_VISUAL_LAB.md).
- **Out of scope unless separately approved:** recreating existing games or assets, mandatory detailed engine engineering, design proposals outside the active milestone.
- **Scope:** No gameplay milestone is activated by this brief or the GDD. Owner approval is required before implementation.

See [GAME_DESIGN.md](GAME_DESIGN.md) for detailed systems, classic inspirations (Detroit, Oil Imperium and Ports of Call), design rationale, UX, prototype questions, prioritization and open decisions.
