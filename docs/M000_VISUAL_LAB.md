# M000 - Visual Lab: handover and technical assessment

Interactive prototype for modular vehicles, generated pixel art and a visible production line. The delivery assessment below records the original build; the owner review at the end approves the visual direction and records requested refinements. Those refinements are now implemented; see [Refinement build](#refinement-build-2026-12-30).

## Try it

Since M001 the lab opens from the main menu (Visual Lab); its close button returns there. Run `CarForge.exe`. Hover anything for a tooltip.

| Area | What to do |
| --- | --- |
| Workshop `1` | Left column picks a part category, thumbnails install parts. A swap badge means the part does not fit now; the tooltip says why and what else will change. Dice randomise (`Space`), drag or `Q`/`E` turns, `X` pulls the car apart, the Assembly slider shows build states, the cube shows the 3D source. |
| Factory `2` | Play (`Space`), speed (`F`). Click a station thumbnail, then the floor, to build; `R` turns, `C` connects, `Del` removes, `Esc` cancels. Click a station for workers, move and connect. The bottom strip chooses which designs are produced. Right-drag or `WASD` pans, wheel zooms. |
| Compare `3` | The current vehicle in both views at 16, 24, 32 and 48 px/m, all shown at the same size. |
| Developer controls `F1` | Density, sampling, tones, dither, outlines, light, shadow, colour, top-down pitch, directions, cache budget; three look presets, benchmark, PNG sheet export, cache reset. |
| Pixel density | Four buttons at the top left, or `P` for the next one: 16, 24, 32, 48 px/m, in Workshop and Factory. |
| Everywhere | `Tab` switches isometric / angled top-down, `F11` window / full screen. |

Suggested factory experiment: start the line at 8x. Finishing becomes the bottleneck. Add workers to it, or build a second finishing station and connect it between Wheel installation and Dispatch. The bottleneck then moves to Body installation.

## How it is built

| Layer | Location | Notes |
| --- | --- | --- |
| Rules and simulation | `Assets/CarForge/Core` | Plain C#, no Unity references. Module catalogue, compatibility, assembly states, factory. |
| Lab (rendering, UI, input) | `Assets/CarForge/Lab` | Reads the core; all interface and art is built from code and data. |
| Content | `Assets/CarForge/Resources/CarForge/*.json` | 49 modules, 16 paints, 6 presets, 6 stations, materials. |
| Content authoring | `Tools/author_content.py` | Generates `vehicles.json` and `factory.json`. Edit this, not the generated files. |

- **Vehicle definition**: nine module ids and two paint ids. It knows nothing about meshes or sprites.
- **Attachment**: modules plug into named sockets (`cowl.wide`, `grille.tall`, `lamp.pod`, `axle.front`...). Fronts, cabins and rears share two standard body joints, narrow and wide. Cabins stretch to the chassis bay; grilles and bumpers scale to their opening.
- **Compatibility**: socket and tag matching plus three measured limits (cabin bay, wheel radius, engine room). Installing a part that does not fit replaces the fewest other parts possible.
- **Sprites**: 3D parts are drawn at up to 4x4 samples per pixel into a surface buffer. Each output pixel then votes for one surface, so thin chrome survives, and gets stepped tones, dither and outlines. One fixed light. Transparent background with a separate cast shadow.
- **Composition**: sprites keep per-pixel depth, so cars pass correctly through gantries and booths without sorting rules. Everything is drawn on one low-resolution canvas shown at an integer scale.
- **Render pipeline**: untouched. Sprites use explicit command buffers and do not depend on URP features.

## Assessment

Measured in the Windows build on an RTX 3070 Ti at 1920 x 1080, with the built-in self-check.

| Topic | Finding |
| --- | --- |
| Modularity | 213,696 valid part combinations before paint. 400 random designs and 400 random installs produced no invalid vehicle; 0.9 other parts changed per install on average. |
| Sprite cost | About 1.5 ms per vehicle sprite at 16 px/m, 2.2 ms at 32, 4.3 ms at 64, including GPU work; about 0.1 ms of that is CPU. |
| Sprite memory | 33 KB at 16 px/m, 122 KB at 32, 468 KB at 64. |
| Cache | The whole factory with three designs, seen in both views, used about 230 sprites and 82 MB. The hall background is the largest single item. |
| Frame rate | About 1,400 fps in the factory without vsync. Not a limit at this scale. |
| Factory | One finishing station: 19 vehicles in 10 minutes. Two in parallel: 24, limited by body installation. Same input gives the same result. |

**Readability.** Era and body type are recognisable at 16 px/m, but grilles and lamps need 24 or more. 32 px/m keeps grille teeth, spokes and trim. 48 starts to look pre-rendered rather than like pixel art.

**Isometric or angled top-down.** Isometric shows front, side and roof together, so vehicles and tall machines have more character; gantries and booths hide more behind them. Top-down is clearer for layout and uses screen space better, but cars running left to right show little of their fronts and tall machines look thin. Both work from the same content at no extra art cost.

**Assembly states.** Six states (rails, chassis, body in primer, powertrain, wheels, finished) read clearly, mainly through the primer colour and open hood. In the first build parts appeared at 60 % of a step; the refinement build animates the work.

**Scaling.** Generate on demand; do not pre-render combinations. One design at 32 px/m needs at most 96 sprites (16 directions x 6 states), about 11 MB, and far fewer in practice.

## Limitations

- Module shapes are simple generated geometry. There are no interiors, opening doors or damage, and some mixed-era combinations look odd at the body joint although they are valid.
- Only one GPU was tested. Integrated graphics are unknown.
- Turning vehicles step through 16 directions; at 8 or 4 the steps are visible.
- Changing a style setting regenerates everything on screen at once, which can cause a short hitch.
- Conveyors cannot cross. Moving a station may leave a connection without a path; it is then marked as not connected.
- Moving or removing parts of a running line can scrap vehicles that no longer fit. Materials are unlimited, workers are free, quality is not simulated.
- The factory layout is not saved between sessions. Garage designs are.
- The bottleneck label needs one to four simulated minutes to settle, because it reports what limits the line right now.

## Recommendations

1. Keep the core / presentation split and the socket rules as the base for M001.
2. Keep 32 px/m as a working candidate; final density is explicitly open pending in-context comparisons.
3. Both views are selected for different purposes. Verify station art and animations in both; do not choose a single primary projection.
4. Test on integrated graphics before setting hardware targets.
5. Next visual steps with most effect: parts carried by the machines, a second paint finish, more body families per era.

## Decisions still needed from the owner

- Final pixel density and look preset (crisp, chunky or soft), after comparing normal workshop and factory zoom. Both projections and the original pixel-art direction are selected.
- Whether mixed-era vehicles stay possible, or eras restrict parts.
- Whether the workshop shows the sprite, the 3D model or both.
- Whether hand-laid conveyors are wanted, or automatic routing between stations is enough.

## Owner review and final M000 refinements (2026-12-30)

The owner found the factory and both camera presentations very promising. Preserve the existing style, modular vehicles, icon-first controls and visually detailed cutaway factory. The longer-term game design deliberately assigns **angled top-down to Planning** (unobstructed layout; hide cars/workers visually) and **isometric to Live** (watch cars and workers operate). Both use the same simulation; a mode change must not alter production or reset factory state. Keep the Visual Lab as a reusable internal tool. Purpose-built gameplay mode UX can follow in M001; the current lab already supports changing projection, but the dual roles are a design decision rather than a completed feature.

Requested final M000 visual refinement scope, implemented in the refinement build below:
1. Make the current 16 / 24 / 32 / 48 px/m density options readily selectable and effective in Workshop and Factory, not only the comparison screen. The owner could not readily select them in the other views. Reuse the existing density/developer-control infrastructure where possible. Changing density must preserve the layout, selected vehicle(s), time state, camera and zoom. Compare at ordinary gameplay zoom; 32 px/m is a working suggestion, not a locked choice.
2. Chassis station: welding sparks and intermittent localized bluish-white glow, active only while welding.
3. Powertrain station: show the engine on a stand beside the car; a hoist/crane lifts it, moves it over the vehicle and lowers it onto its mount, then retracts.
4. Body station: suspended body gradually descends onto the chassis as the station progress fills, completing at the correct attachment point.
5. Wheel station: wheels slide smoothly inward onto the axle positions and seat, instead of appearing.
6. Paint station: progress drives bottom-to-top application of the selected color over paintable bodywork, with a slight dithered moving transition; windows, chrome, wheels and non-painted surfaces remain unchanged and completed paint is clean.
7. Make the factory feel like a working industrial space: place pallet racks, crates/boxes, bins, tools and storage props sensibly beside relevant stations, with recognizable parts/materials already available in the lab. Avoid random obstructive clutter. For M000, these are decoration only, not real stock.

Animation principles: use existing modular asset transforms/cache/visual layers and small progress-driven effects instead of per-frame sprite generation, costly lighting or physics where possible. Respect paused time and simulation speed; visuals never change production behavior. Verify both projections, correct depth/occlusion, attachment positions, color masks and clean finished states, and check for visible hitches or regressions on the owner hardware. No additional economy, R&D, staffing simulation, real stock, office system, full-era equipment content or campaign in this refinement. Long-term directions are in [GAME_DESIGN.md](GAME_DESIGN.md), which does not authorize implementation.

## Refinement build (2026-12-30)

### What was added

| Area | Implementation |
| --- | --- |
| Pixel density | Selecting a density changes only the drawing. Design, layout, camera, on-screen scale and production are kept (checked by the self-check). Sprites of other densities stay cached, so switching back is immediate. |
| Chassis | Two welding arms swing between seams. White and orange sparks and a blue-white glow on nearby surfaces appear only while an arc is lit. Axles are then jacked into place. |
| Body | Hangs in slings above the chassis, descends with the progress bar, seats at 94 %, then the empty slings rise. |
| Powertrain | Engine waits on a stand; the hoist lifts it, crosses, lowers it into the bay and returns empty. |
| Wheels | Four carriages press the wheels inward onto the axles, tighten and retract. |
| Paint | At Finishing and inspection. Glass, hood and trim are fitted first, then both colours rise from sill to roof with a dithered edge. Glass, chrome, tyres and wheels are unaffected. |
| Factory | Racks with real engine, wheel and body modules along the walls; crates, cartons, bins, benches, cabinets, cylinders, drums, pallets and trolleys. Each station brings its own supplies, which move and turn with it. |

### How it works

- `StationShow.cs`: every position is a function of station progress. Pause, speed and crew size therefore apply automatically, and nothing feeds back into the simulation. Production figures are identical to the first build.
- Moving parts are cached sprites drawn at an offset, with a separate shadow sprite. In a warmed-up line almost no sprites are generated.
- Paint combines the primer and the finished sprite, choosing per pixel by height above the floor. Height is rebuilt from the stored sprite depth.
- The weld glow is one small pass over the finished canvas that uses its depth. There are no dynamic lights or physics.
- Decoration is data in `factory.json` (`props`, `dressing`, `nearby`). Anything touching a station, conveyor or placement preview is not drawn, so it never blocks building.

### Limitations

- At the default framing 24 and 48 px/m are shown at 2.67x and 1.33x, so seams between pixels are slightly blended. One zoom step in from the default at 32 px/m (96 screen pixels per metre), all four densities are exact whole multiples; use that for a strict comparison.
- At 48 px/m the workshop strip shows four directions instead of eight.
- The next body, engine or wheels dissolve in while the vehicle rolls in; they are not carried from the racks.
- Glass and hood dissolve in at the start of finishing; there is no glazing or hood animation.
- The glow brightens by distance only: it does not cast shadows.
- In the isometric view the engine stand is partly hidden behind the vehicle when a station runs left to right.
- Decoration never depletes and is not saved or editable in the lab.
- The animated, furnished factory runs at about 600 fps without vsync at 1920 x 1080 (about 1,300 before). Switching density took 15-30 ms to redraw the factory view. Tested on the RTX 3070 Ti only.

## Self-check

`CarForge.exe -cfshots <folder>` walks through every screen, drives the interface with a virtual mouse and keyboard, saves screenshots and `report.txt`, and quits with code 1 if anything failed. It does not touch saved designs.
