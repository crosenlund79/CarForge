# CarForge — Game Design Document

**Project:** CarForge | **Studio:** FrogBox Games  
**Document version:** 0.5 (M003 the industrial age, M004 engineering and reputation) | **Date:** 2026-12-31  
**Status:** Living design reference; not an approved implementation commission.

## 0. How to use this document

This document establishes the creative direction, the proposed systems and the criteria by which CarForge should be judged. It is not a request to implement all of the features below. Read the current owner-approved milestone in [MILESTONES.md](MILESTONES.md) before touching code. The concise [PROJECT_BRIEF.md](PROJECT_BRIEF.md) is the authoritative summary of confirmed project decisions.

Decision language:
- **Confirmed:** explicitly selected by the owner, or already established in the project configuration.
- **Direction:** agreed or broadly endorsed creative goal; details require iteration.
- **Proposal:** a concrete design hypothesis, not a locked requirement or permission to implement.
- **Deferred:** intentionally excluded from the initial prototype; reconsider only when it serves the game.

If a later approved milestone or owner decision disagrees with this document, record that decision and update the relevant text. Do not silently reinterpret the vision. An independent research handover may inform a later revision, but does not automatically override these decisions.

### 0.1 Decision register

| Decision | Status |
| --- | --- |
| Working project and repository name: CarForge | Confirmed |
| Unity project, with version and render pipeline defined by the existing project | Confirmed |
| Original automotive business and industrial management game | Confirmed |
| Modular vehicle construction inspired by the project's existing development approach, not copied visuals | Confirmed |
| Detailed, playable production-line system; not just a capacity number | Confirmed |
| Price and quality are fundamental, with different markets and historical eras rewarding different products | Confirmed |
| Accessible gameplay without requiring automotive engineering knowledge | Confirmed |
| Icon-first and image-led controls where meaningful; hover tooltips instead of excessive button text; reports remain readable text | Confirmed |
| Independent competing car manufacturers are essential participants in the economy | Confirmed |
| International markets, historical progression, research, competition, finances, brand identity and corporate growth | Direction |
| Original pixel-art presentation generated from modular 3D assets, as demonstrated in M000 | Confirmed; accepted with M000 |
| Angled top-down Planning mode and isometric Live mode serve different purposes in the same factory | Confirmed; retain both projections |
| Pixel density: factory Planning and Live 24 px/m, design workshop and showroom 32 px/m; the Visual Lab keeps all four densities as a permanent developer tool | Confirmed (M001) |
| Planning hides vehicles and people, shows grid, footprints and routes, and works while paused. Live shows everything and allows inspection. Both show one simulation; switching never changes it | Confirmed (M001) |
| First playable period: a founder in a garage, about 1905-1910 (implemented: March 1908), fictional makers and designs | Confirmed (M001) |
| Important news as a period newspaper with the actual car pictured, and an archive; media evolve with later eras | Confirmed (M001: newspaper only) |
| No manual character control or repetitive crafting; no individual personalities or needs | Confirmed (M001) |
| Factories are built route-first: a directed route is drawn, stations snap onto it, and it ends at a doorway in an outer wall. Everything can be checked while paused | Confirmed (M002) |
| A production line is an entity with its own model, pace, statistics and pause. Changing its model means retooling, with cost and downtime shown first | Confirmed (M002) |
| Internal messages are separate from the newspapers: handwritten and typed memos with an inbox, one per unresolved problem. Departmental reports, e-mail and mobile notifications follow in later eras | Confirmed (M002: memos only) |
| The player chooses a starting city. Regional differences follow research, balance values are marked as abstractions, stereotypes are avoided | Confirmed (M002) |
| Sales reach is local at first and extended by investing in outlets with limited capacity, not by clicking countries | Confirmed (M002) |
| Rivals have home regions, territories and product ranges | Confirmed (M002) |
| Research separates available parts, parts to be developed and later eras; it unlocks usable parts and methods | Confirmed (M002) |
| Cars are judged against the standard of their year; engineering values never change, expectations do. Events change conditions, never results | Confirmed (M003) |
| Routes may join with a chosen order and have storage tracks; joined routes build one model. Newer equipment is an alternative, never forced | Confirmed (M003) |
| Departments are real capacity with visible desks, without managing individuals | Confirmed (M003) |
| Own engines need research, engineers, time and money, and improve by version; buying stays a full alternative | Confirmed (M004) |
| Every repair has a true cause in the simulation; the player learns it by investigating. Accidents follow only from real defects and are told soberly | Confirmed (M004) |
| Self-contained simulation core, data-driven content, explainable outcomes | Proposed architecture |
| Campaign spanning the birth of the automobile to around 2050, starting as a garage-scale founder | Direction endorsed by owner; approximately 1890–2050 is a planning target, exact dates/pacing open |
| Develop proprietary engine/powertrain families, with later hybrid and battery-electric technologies and possible hydrogen | Direction; future gameplay, not M000 |
| Factories, stations, workforce and visible office departments evolve with era, staffing and investment | Direction; future gameplay, not M000 |
| PC single-player first, with optional scenario modes | Proposal |
| M000 visual and technical exploration, then staged gameplay milestones | M000 accepted; M001, M002, M003 and M004 delivered; later milestones not approved |

---

## 1. Vision and player fantasy

CarForge is an original game about founding an automobile manufacturer and developing it into a recognizable industrial business over generations. The player identifies opportunities in a changing world, creates cars, builds and optimizes factories, manages the money and sells the resulting products. Their company's products, identity, technical expertise, assets, reputation and competitors develop together.

**Design it. Build it. Sell it. Build an empire.**

The player should feel like the founder who becomes the CEO of an automobile company. In the earliest campaign, the founder is initially a visible working member of a tiny garage or workshop, building an original simple motor car characteristic of the pioneering era. Hiring employees should free the founder from floor work very early and shift the player toward design and management. Thereafter the player controls the company across generations, not an immortal individual. They are not required to become a mechanical engineer, accountant, warehouse worker or assembly-line technician; those disciplines have real consequences without mandatory repetitive manual work.

There is no one correct type of automobile or company. An affordable reliable small car, an expensive luxury sedan, a rugged utility vehicle and an advanced performance model should all be capable of success if the right product, price, production system and market are matched. A successful niche manufacturer need not become the largest company in the world.

### 1.1 Pillars

1. **Vehicle creativity:** make original, visually recognizable models and generations from a modular system with understandable engineering choices.
2. **Industrial management:** build, configure, observe and improve actual production lines; production decisions affect cost, quality, availability and risk.
3. **Corporate strategy:** respond to customer demand, competitors, financial constraints, geography, technology and world change.
4. **Tangible progress and personal ownership:** see the vehicles and factories the company built, remember its successes and failures, and develop a recognizable history.
5. **Depth through interaction, not friction:** simple actions should have meaningful combined consequences; obscure interfaces and arbitrary micromanagement are not difficulty.

### 1.2 Design boundaries

CarForge is not a replica of Detroit, Production Line, Automation or any other game. It must use original code, art, diagrams, interface layouts, names and authored content. Historical automobile eras are reference material, not a license to reproduce a particular vehicle or brand. Use original fictional manufacturers, component families and car silhouettes unless independently authorized.

Do not turn this into a full engine CAD package, an accounting training exercise, a city walker, or a mandatory sequence of unrelated action games. Detailed production lines are a pillar, not a detached minigame. The economic and creative layers must remain meaningful.

## 2. Inspiration and competitive lessons

### 2.1 The classic management-game spirit

**Detroit (1994):** the broad experience of making cars, researching components, manufacturing, pricing, competing and expanding into different countries over a century. Preserve the founder-to-industry-leader fantasy while improving feedback, progression and clarity.

**Oil Imperium (1989, also known as Black Gold):** a compelling mix of corporate strategy, visual locations, resource investments, supply and demand, time pressure, rival businesses, incidents and hands-on operations. Its choice between doing tasks personally and paying experts is especially relevant. CarForge should make operations visible and concrete while keeping the executive role meaningful. The original also received criticism for repetitive activities and menu friction; do not make frequent compulsory minigames a requirement.

**Ports of Call (1987):** start with a modest physical asset, undertake understandable contracts, manage maintenance and risks, and reinvest into a growing fleet. Ships, voyages and destinations gave business figures meaning. The player's investment moved through the world and produced stories. Translate this into cars, factories, orders, shipments and company history. Preserve the feeling of watching something you own go to work.

These inspirations are principles, not templates for replicating existing game content.

### 2.2 Later automotive games

| Reference | What works | Risk to avoid |
| --- | --- | --- |
| Car Tycoon (2001) | Physical facilities and a visible automobile business | Limited market scope, bugs, unfinished systems |
| GearCity | Serious global economic simulation, corporate decisions, historical depth | Navigation friction and opaque information; excessive interaction cost when scaling |
| Automation | Creative vehicle design and a strong enthusiast community | Engineering complexity that is inappropriate for our audience |
| Production Line | Visible flow, factory layouts, bottlenecks and efficiency | Optimizing throughput without enough broader company context |
| Car Manufacture | Tangible workshops, workers and historical production | Routine repetition, limited reasons to replace models, weak feedback |

Steam review counts are indicators of engagement, not confirmed sales or evidence of any project's profitability. Player-review complaints are observations, not proof of causal explanations for commercial outcomes. GearCity's developer reported 30,000 purchases by February 2020; Automation has built a substantial positively reviewing audience. Do not assume the genre is commercially empty or that previous games failed.

### 2.3 CarForge's proposed differentiation

Combine the pleasure of owning and building something physical with a credible, accessible market. The product should have an identity; the factory should visibly manufacture that product; the market should reward or reject it for understandable reasons. Offer multiple legitimate routes to success rather than one mandatory progression tree.

The intended audience includes management/tycoon players who may have little automotive engineering knowledge as well as car enthusiasts. The first hour should demonstrate the relationship between the three pillars. Do not spend most of onboarding on terminology or preconditions before allowing the player to create and sell a car.

## 3. Core gameplay loop and pacing

1. Identify a market opportunity or a problem with an existing product.
2. Design a vehicle or variant: choose target, platform, modular components, appearance, expected quality and cost.
3. Commission development and validate feasibility. Review forecasts and potential compromises.
4. Set up a suitable production line, source components, hire the necessary workforce and choose manufacturing methods.
5. Manufacture and test the car. Observe bottlenecks, output, costs and quality.
6. Distribute and sell through suitable channels, with explicit regional allocation and pricing.
7. Review demand, actual cost, profit, cash, inventory, customer experience and competition.
8. Improve the vehicle, adjust its price or production, develop the next generation, or reinvest in the company.

This loop should work even with one workshop, one model and one market. The first playable prototype should complete a full loop, not merely open attractive disconnected screens.

### 3.1 Time model (proposal)

Use a clear strategic clock with pausable progression, selectable speed and important-event stopping rules. Monthly reporting and market clearing are a useful baseline. Factory operations may need a finer-grained working-day or production-event clock to make local throughput meaningful. Strategic time and factory time must reconcile: vehicles produced locally become the same inventory used by the economic system, never phantom output from two separate simulations.

Visible machinery and workers are allowed to represent batches or events for performance; the displayed flow must be consistent with authoritative production records. Moving cameras or switching screens must not alter business outcomes. Support advancing an individual month or a longer interval with configurable interruption for high-impact decisions. Exact cadence remains a prototype decision.

### 3.2 Company-scale progression

| Stage | Player focuses on |
| --- | --- |
| Founder in a garage | Handcrafted first car, scarce capital, founder labor, first sale and first employee |
| Small workshop | Staff take over floor work, production basics, capacity and repeatable manufacturing |
| Growing company | Capacity, staff, bottlenecks, product reliability and distribution |
| Established manufacturer | Multiple models, generations, platform reuse and brand positioning |
| International manufacturer | Regional preferences, trade, sourcing and factories |
| Multinational corporation | Brands, subsidiaries, shared technology, acquisitions and delegation |
| Mature industry leader | Technology transitions, new entrants, legacy assets and reinvention |

Growth must improve the kinds of decisions the player can make, not only multiply repetitive actions. Keep a meaningful way to operate a small specialist company throughout the campaign. Early founder labor is a short introductory phase, not a required walking or manual crafting minigame. The exact starting year, degree of founder depiction, first hiring thresholds and optional later starting eras remain design/prototype questions.

## 4. Vehicle design: creative, modular and accessible

The vehicle studio is a central feature. A player should be able to create a recognizable car without understanding the details of piston geometry or suspension tuning.

### 4.1 Modular model

The player combines compatible modules. Proposed categories:
- Platform/chassis: physical size, structural type, weight envelope and compatibility.
- Body family: compact, sedan, wagon, coupé, utility vehicle, van, truck, etc.; era-appropriate.
- Appearance: front/rear treatments, grilles, lights, wheels, paint and original styling options.
- Powertrain: pre-engineered engine or electric/hybrid family, broad output and efficiency class.
- Transmission and drivetrain: compatible package choices with readable implications.
- Comfort and equipment: seating, climate, convenience, cabin material and trim.
- Brakes, safety and electronics: relevant to the era, cost and availability.
- Engineering investment and component-quality choices.

Compatibility must be enforced by data, not a proliferation of hard-coded special cases. Show unavailable options with the reason and the route to unlock them. No choices should be described only with technical jargon.

The player may set broad development priorities and let engineers propose a feasible combination: for example, design a durable affordable family car with a manufacturing cost target. Allow the player to change the proposal. Expert detail is optional; assembly of a complete viable vehicle should never require advanced automotive knowledge.

### 4.2 Attributes, costs and meaningful tradeoffs

Each model has a comprehensible profile: affordability, performance, fuel/energy efficiency, reliability, safety, comfort, utility/capacity, appearance, technical sophistication, weight and build quality. Some attributes may be measured in real units, others on explained relative scales.

A change may raise one attribute and lower another, require investment or alter time and production needs. Example: better interior materials improve comfort and perceived quality but increase unit cost, changing the break-even price and the eligible buyer pool.

A low-cost, technically simple car is not inherently badly built. A prestigious technologically advanced car is not automatically reliable. Price, build quality, engineering maturity and suitability are independent enough to support different product strategies.

Forecast:
- Engineering time and cost.
- Estimated manufacturing cost per unit, at an explicit production assumption.
- Required production processes and tooling.
- Target markets and customer fit.
- Estimated retail price range and demand, with uncertainty.
- Compliance or compatibility issues.
- Major reliability and development risks.

Avoid a single global vehicle score or universally optimal component choice.

### 4.3 Model families, platforms, generations and variants

A model name can live across generations. Allow continuing a successful identity, introducing a facelift, creating trim levels, launching a new generation or retiring the model. Reuse designs and modules where compatible to save engineering, tooling and procurement costs.

A platform can support multiple vehicles with real limitations. Sharing components saves money but can introduce correlated defect risk, supply dependency and design compromises. Higher trim levels may require additional station operations or better quality settings. Reusing an old generation in another market should be possible if legal, affordable and suited to demand.

Example: a fictional 1960s affordable sedan becomes a wagon variant, gets a more efficient second generation during a fuel-price shock, and later spawns a premium trim. A future electric generation is not an automatic upgrade; it may require a new platform, battery suppliers, facilities and customers with suitable infrastructure.

Store lineage, first/last production date, lifetime units, changes, reputation and historical performance. Include a showroom/archive or museum where these results can be seen. Actual graphics must represent the chosen modules and era rather than generic stock illustrations.

### 4.4 Proprietary engines and powertrain families (future direction)

The company should be able to develop its own engines, not merely select a generic purchased engine. Preserve accessible management choices (configuration, displacement/output class, fuel or energy source, efficiency, reliability, manufacturing cost and development time) rather than a mandatory engine CAD simulator. A proprietary engine/powertrain family can be refined over generations and shared among compatible vehicle models, with meaningful tooling, expertise, compatibility and supply consequences.

Investigate three sourcing strategies: buying completed units from suppliers, licensing designs where appropriate, and developing/producing in-house. The latter may warrant dedicated engine/powertrain fabrication and assembly lines, intermediate inventory, tooling, transport to vehicle assembly and internal cost accounting. Actual engine availability should constrain assembly; avoid representing the same unit twice. Exact depth and licensing mechanics remain proposals. Hybrid, battery-electric and potentially hydrogen/fuel-cell systems introduce different parts, processes, expertise and supply constraints as technology matures. Do not equate every powertrain with a combustion engine or automatically require the same station sequence.

Engine R&D and production are explicitly future gameplay, outside the M000 Visual Lab; the lab depicts installation of the available mock powertrain only.

## 5. Production lines: a primary gameplay layer

**Confirmed direction:** the owner wants a more detailed, enjoyable production-line system than a simple factory capacity upgrade, inspired by the satisfaction of Production Line but independently designed. The goal is to create a factory that visibly manufactures the exact models the player designed.

### 5.1 Production system

A factory is a managed site with a footprint and original modular stations, routes, buffers, storage, staff and equipment. Player-configurable sequences may include, as technology permits:
1. Chassis/frame preparation.
2. Body fabrication or pressing and welding.
3. Surface treatment and painting.
4. Engine, drivetrain or other powertrain installation.
5. Electrical and mechanical fit-out.
6. Interior trim and body finishing.
7. Quality inspection / rework.
8. Dispatch to finished-goods inventory.

Early workshops may use multipurpose manual stations and later factories introduce specialization, assembly lines, automation and flexible manufacturing. Do not make a century of manufacturing visually or mechanically identical.

**Era-appropriate equipment and labor:** station appearance, required skills, staff per station, throughput, capital and operating costs, product compatibility, and automation level should change with available technology and player investment. Manual and labor-intensive stations should be credible in pioneering/early eras; cranes, specialized lines, hydraulics, later robots and advanced automation appear as capabilities advance. Old equipment does not magically modernize when a year changes: retain, retrofit or replace it with a meaningful cost/capacity tradeoff. An older line may remain competitive in some contexts but require more labor per car. Exact historical adoption dates and equipment tiers are content/research decisions, not fixed by this direction.

Each station has:
- Required compatible inputs and processes.
- Processing capacity/time, batching and setup or changeover requirements.
- Staffing, skill, maintenance and operating costs.
- Equipment configuration and era availability.
- Input and output buffer capacity.
- Output quality, fault and rework behavior.
- Visible operating state and reason for starvation, blockage or downtime.

Support original grid/module placement, connections and sensible movement paths. Design and test the degree of conveyor/routing detail during prototyping; detailed production lines do not mean every cable, tool or screw needs a mechanic. The user must be able to diagnose bottlenecks at a glance and from traceable reports.

**As built in M002:** routes without branches on a 2 m grid, one model per line, retooling per station according to the parts that differ. See [M002_MARKETS_AND_INNOVATION.md](M002_MARKETS_AND_INNOVATION.md). Junctions remain open.

**As built in M003:** a route may begin at or end in another one; joined routes form a group that builds one model, with a rank for each branch and storage tracks for six cars. Newer stations replace old ones in place, with days of installation. Sorting different models on a shared stretch remains open.

### 5.2 Throughput and production constraints

Production is governed by resources, workstations, staff, tooling, route/buffer capacity and customer orders or stock targets. A line cannot manufacture more completed units than its slowest effective process can sustain. Consider rejects, rework, changeovers, component shortages and downtime.

Illustrative example, not a specified balancing formula:

| Department | Effective capacity/day |
| --- | ---: |
| Body fabrication | 90 |
| Paint | 55 |
| Assembly | 80 |
| Inspection | 75 |

The maximum steady-state finished output is at most 55/day before further losses. Adding a 90/day assembly station does not resolve the paint constraint. A second paint station may help, but it costs capital, space, labor and maintenance. More capacity is not automatically the best answer if demand is only 40 vehicles/day.

Factory views should show throughput, queued work, utilization, inventory state, idle reasons, target versus actual production, marginal improvement projections and cost per completed good vehicle. Highlight causal paths rather than only painting every idle station red. Distinguish failures that need player action from normal waiting or low demand.

### 5.3 Quality and manufacturing strategy

Build quality results from the selected components, equipment/process suitability, workforce expertise, working conditions, tolerances, inspection and rework policies. Speed and quality create meaningful tradeoffs, but cheap and reliable are both possible with simple proven designs.

Quality dimensions:
- Engineering robustness and maturity.
- Supplier/component durability.
- Assembly consistency.
- Material and finish quality.
- Inspection effectiveness.
- Actual field reliability and warranty rate.

A manufacturer can prioritize cost and throughput, hand craftsmanship, precise premium production, dependable mass production or flexible multi-model facilities. Different strategies should be commercially viable when matched to customers. The first prototype should demonstrate at least one capacity/cost choice and one quality/cost choice that lead to different market outcomes.

### 5.4 Scaling and delegation

Keep local factory-building enjoyable, but avoid forcing the CEO to inspect 20 identical plants each month. As the company grows, propose factory templates/blueprints, copying configurations, bulk upgrades, line priority rules, minimum/maximum stock targets, group wage/training policies, maintenance scheduling and plant managers operating within budgets.

Managers should report exceptions rather than hide them. The player can still enter any factory to inspect and manually improve it. Later capabilities must not make hands-on optimization pointless, and should not require constant manual input to function.

### 5.5 Supplies and logistics

Make-or-buy decisions: procure raw materials, engines, tires, electronics, batteries and other compatible components from suppliers, or produce selected parts internally if justified. Suppliers differ in quality, price, reliability, capacity, lead time and location. A cheap single supplier can reduce cost while concentrating risk. Contracts specify quantities, duration, delivery and quality terms at an appropriate level of abstraction.

Track inputs, work-in-progress and finished vehicles without duplicating inventory across systems. Ship from production to storage, distributors or dealerships; transport takes time and money. Do not require the player to simulate individual truck drivers or every shipment in the initial version, but keep the company's flow of goods tangible.

**Visible storage and industrial atmosphere:** pallet racks, wooden crates, cartons, metal bins, parts containers and workstations with recognizable nearby supplies (wheels, engine blocks, body panels and other available components) make the building feel like a working factory. Include tool cabinets/benches, gas cylinders, drums, trolleys and other sensible era-appropriate props where they belong. Preserve circulation, station footprints, conveyor visibility and planning readability. M000 dressing is decorative only. In future gameplay, visible stock/rack occupancy should reflect authoritative inventory at an appropriate level of abstraction; supplies deplete/replenish as the line consumes/receives parts rather than becoming unrelated decorative stock.

## 6. Markets, demand, price, and quality

**Confirmed pillar:** high-quality, technically sophisticated vehicles should not dominate everywhere. The market should reward the fit between a product and the people, institutions and conditions of that market.

### 6.1 Customers and regions

Simulate customer cohorts, not millions of individual people. Each region has segment sizes, incomes/budget ranges, transport and service infrastructure, competing vehicles, relevant regulations, ownership preferences, change over time and access to trade.

Segment examples: budget buyers, families, commercial fleets, rural/utility purchasers, enthusiasts, premium buyers, public/institutional procurement. These exist at different proportions in different countries and eras. No market should be reduced to a fixed stereotype.

In some postwar Eastern European contexts, affordability, repairability, durable simple technology and institutional purchasing may reward a basic mass-produced vehicle; centrally planned structures, trade restrictions and access must also be considered. In a modern German premium segment, advanced engineering, safety, build quality and brand perception may be decisive. Germany still has economy-car buyers, and Eastern European countries have other segments and changing preferences. Model historical and economic conditions explicitly rather than attributing immutable preferences to nationalities.

### 6.2 Demand model (proposal, to prototype and calibrate)

Inputs:
- Eligible buyers and replacement/new-purchase propensity this period.
- Local purchasing power and total cost of ownership, including expected repair costs.
- Each model's relevant normalized attributes, price, segment fit, maturity and brand reputation.
- Awareness, distribution reach, availability, regulatory eligibility and competitor options.
- Local economic changes, seasonality or shocks where justified.

Use a transparent segment utility or comparable-fit calculation relative to buyer expectations and alternatives. A possible prototype uses weighted attribute fit minus price/budget penalty plus familiarity and brand factors, then converts relative utilities into choice shares including an outside option (buy nothing or defer). Apply distribution restrictions, available stock and inventory allocation without manufacturing imaginary sales. Model substitution to another available option deliberately, preserving the cohort's maximum demand and recording lost sales.

Avoid a single universal quality rating, demand independent of price, artificial scarcity from arbitrary caps, or the possibility to sell infinite vehicles at enormous margins simply because a model has become popular. Reputation, novelty and mature-model benefits should have diminishing returns and real countervailing pressures.

No exact weights or formula are approved. Prototype, trace and calibrate them before adding data for many decades.

### 6.3 Explainable outcomes

Every demand result must give meaningful reasons:
- 18% of the eligible market found this model too expensive.
- This model fits utility buyers better than family buyers.
- A competitor introduced a comparable, more affordable alternative.
- Dealership coverage is limiting reach.
- Forecast demand exceeded allocated vehicles; stockouts lost orders.
- Reliability problems have damaged the model's reputation.
- A region no longer permits sale of this configuration.

These are examples, not promised percentages; any presented number must be derived from the simulation. Distinguish actual lost sales, unmet demand estimates, forecasts, observed facts and uncertainty.

Offer model-versus-market and model-versus-competitor comparisons. Show price, expected unit cost, demand range, market share and quality/attribute fit together at the decision point, so the player does not need five screens and a notebook to decide on a price.

### 6.4 Sales channels, marketing and geography

Use a strategic map with readable layers and region detail. Potential channels: export, local dealership/distribution networks, local assembly, regional production, licensing, or joint venture. Early prototype may aggregate dealerships as a coverage/capacity network; later visual locations may represent meaningful assets.

Dealer/service network coverage affects reach, delivery, ownership confidence and customer perception. Marketing changes awareness or positioning, not unlimited demand. Campaigns and channels change with time: exhibitions and newspapers, radio/TV and later online media. Marketing choices should be linked to measurable objectives and actual effects.

Contract opportunities can provide useful alternative demand: public fleet/utility orders, rental fleets, distributors, commercial customers, special markets. Contracts specify achievable volume, quality, price, delivery window and consequences. Player chooses between committing capacity for stability and selling in open markets for potentially higher returns. No contract should require unavoidable damage or impossible conditions without advance warning.

**As built in M002:** seven regional markets on a period map, three sizes of sales outlet, advertising per region, carriage paid by the maker and duty paid by the buyer. Dealers are aggregated; contracts, licensing and foreign works remain open.

**As built in M004:** orders for many cars by twelve kinds of customers, with demands judged by the standard of the year, a fixed price and a date. Licensing and foreign works remain open.

## 7. Business finance and corporate strategy

The financial backbone must be internally consistent. Build depth in accounting/data, but present concise executive information. The player should be able to answer: What made money? Where did it go? What constrains our expansion? How long can we afford this?

### 7.1 Core financial model

- Cash, sales revenue, cost of goods sold, operating expense and gross/operating profit.
- Input, WIP and finished-goods inventory; material, labor, manufacturing overhead and purchasing/transport costs represented consistently.
- Capital investments, equipment/factory assets, depreciation where modeled.
- Debt, interest, loan repayment and financing constraints.
- Product/market/factory profitability and estimated break-even.
- Development costs, warranty liabilities/expenses, receivables/payables at a later appropriate accounting depth.
- Cash, profit and stock reconciliation with traceable transaction/event sources.

Example (fictional amounts; no opening stock; immediate settlement; finished goods unit cost includes all production expenditures; other cash operating costs are separate):
- Manufacture 10,000 vehicles at $12,000 each. Manufacturing cash outflow: $120m.
- Sell 8,000 vehicles at $18,000 net to the manufacturer. Revenue/cash inflow: $144m.
- Cost of goods sold: $96m. Gross profit: $48m.
- Other operating expense: $30m. Operating profit: $18m.
- 2,000 unsold vehicles carry $24m inventory value.
- Operating cash change: $144m - $120m - $30m = -$6m.

The company appears profitable, but is tying cash up in unsold vehicles. This is a strategic problem, not an invitation to make the player manually post journals. The dashboard should surface the cause, possible responses and likely consequences.

Specify the treatment of currency, inflation, amortization, credit settlement and capital expenditure before adding complexity. A prototype can use a simplified ledger with explicit assumptions.

### 7.2 Growth options and risks

Expand workshops, build new factories, invest in research, improve quality, expand dealer networks, acquire a supplier, license technology, start a brand, or enter a new region. Each consumes capital and creates obligations or risk. Sustained success opens new choices; it should not render all decisions irrelevant.

Late-game proposals include subsidiaries, acquisitions, distinct brands and shared assets/platforms. Keep each brand identity and report separately from the parent where appropriate. Avoid speculative stock-market complexity until the product/manufacturing/market loop works.

## 8. World, competitors, research, and historical change

### 8.1 AI manufacturers — confirmed core requirement

CarForge must have competing companies, not merely an anonymous market or a set of fixed comparison vehicles. The world continues without the player. Competition is integral to the main game loop from the first competitive economy prototype, and must grow into multiple distinctive rival manufacturers. Rival decisions change actual market shares, product prices, stock, opportunities and strategic pressures; their results follow the world rules.

Rivals are autonomous companies with product portfolios, market segments, technology, finances, capacity, strategy and brand perception. They respond to changing conditions and one another. New entrants can appear, companies may merge or fail, and regional competition changes even if the player does nothing.

AI should make legal business decisions through the same simulation interfaces as the player. A smaller-scale prototype may abstract AI factory layout while applying equivalent costs, capacity, constraints and quality relationships. Clearly define any simplifications. Avoid unexplained money/stock spawning and arbitrary difficulty cheats. Produce visible explanations of what competitors did and why it matters.

Strategies could include affordability/scale, prestige/design, innovation, durability, regional concentration, global expansion or commercial specialization. Information about rivals may be incomplete but sufficiently reliable for meaningful decisions.

### 8.2 R&D and technological eras

Research unlocks capabilities rather than universally superior stat increments. Technologies have availability, time, cost, prerequisites, maturity, engineering capacity, process requirements and reliability/cost tradeoffs. Innovation is a strategic option, not always the optimal one; early adoption can yield prestige or problems. The player can choose to become a pioneer, fast follower or mature-technology specialist.

Research domains: powertrains, manufacturing, safety, comfort, efficiency/materials and electronics. Research staff gain relevant expertise; a well-developed discipline contributes to future related projects.

**Long-campaign direction:** from the birth of automobiles to approximately 2050 (working range ~1890–2050; exact start/end and optional later starting scenarios remain open). The following are broad design bands, not prescribed historical unlock dates:

| Illustrative period | Technology, manufacturing and business transition |
| --- | --- |
| 1890–1910 | Pioneering garage/workshop, handmade simple motor cars, competing early propulsion concepts, founder labor and first hires |
| 1910–1930 | Standardization, affordable motoring, repeatable assembly, specialized workers and first substantial factories |
| 1930–1960 | Depression/wartime disruption and postwar expansion; larger lines, market differentiation, more developed engineering and offices |
| 1960–1985 | Global competition, oil/fuel shocks, safety and efficiency pressures, semi-automation |
| 1985–2010 | More automation, robotics, global platforms, electronics, computer-assisted design, emissions tradeoffs and modern hybrid options |
| 2010–2030 | Increasingly diverse electric/hybrid/combustion portfolios, batteries, charging infrastructure, software and fuel-cell experimentation |
| 2030–2050 | Speculative technologies and alternative market outcomes: batteries, hydrogen where viable, more advanced automation and other plausible innovations |

Hybrid and battery-electric powertrains must eventually be playable technologies; hydrogen is an option to explore, not a mandated winning technology. Early combustion, electric and other plausible propulsion routes can coexist according to research, infrastructure, production capability and demand. Technologies unlock choices, not compulsory adoption or an automatic linear upgrade. The future is speculative and should not be represented as a forecast or a predetermined historical result.

Exact dates and regional regulations need historical research and careful game abstraction. Consider fixed major historical events with alternate-history variability as separate modes. This should not impose a deterministic historical outcome on the player's fictional company.

**As built in M002:** 18 projects of about 1908-1910 in four fields, done by the founder and engineers and paid by the day; five later technologies are shown as an outlook. Own engine development is untouched.

**As built in M003 and M004:** 73 projects to about 1935, each with the year in which it becomes possible, and 14 economic events. Engine families are developed apart from research, by the same engineers.

### 8.3 Disruptions and field quality

Real consequences of earlier choices create memorable stories:
- Supplier quality issues, interruptions or price changes.
- Unexpected demand surge, lost orders, costly overexpansion.
- Equipment breakdown or capacity restriction.
- Vehicle defect discovered through inspections or warranty reports.
- Shared component defect affecting several models.
- Regulatory changes affecting market access.
- New competition, recessions, fuel-price changes or shifting taste.

Give actionable warning signs where reasonable. Outcomes should derive partly from exposure, maturity, maintenance, quality policy or market state rather than a random punishment button. Use understandable tradeoffs in response: repair, pause production, replace supplier, pay for quality improvements, change price, withdraw/replace a product, notify and service affected customers. Major consequences feed reputation, money and available capacity.

## 9. The business itself should feel like an adventure

Oil Imperium and Ports of Call suggest a distinctive, potentially valuable direction: a strategic simulation can have atmosphere, stakes and tangible business activity without requiring excessive technical simulation.

### 9.1 Event-driven executive experience

Use a central inbox or headquarters with messages from department heads, suppliers, rivals, dealerships, automotive publications and contract opportunities. Important choices interrupt a longer time advance only according to configured player preferences. Messages name the affected product, factory or market and link directly to the relevant view.

Examples:
- A dealer reports that the first batch of the new model sold out.
- A supplier offers a lower-cost replacement part, with a stated quality tradeoff.
- A fleet tender requires a variant and committed delivery capacity.
- Inspection notices a higher-than-expected defect rate in a shared component.
- A competitor launches a vehicle that targets the company's strongest market.
- A newly acquired site becomes ready for production.
- The automotive press publishes a review based on actual model strengths and weaknesses.

Not every issue is an emergency. Distinguish information, recommendations, required decisions and urgent operational exceptions. Give the player useful control; don't use pop-ups to simulate personality at the expense of management speed.

### 9.2 Optional practical activities (proposals, not approved scope)

Consider original, short and relevant activities at the transition from plans to action:
- Commissioning the first version of a production line, checking its flow and resolving a bottleneck interactively.
- Watching or optionally participating in a vehicle test session to understand its characteristics.
- Motor exhibition/model launch presentation, with choices about audience and positioning.
- Acceptance inspection or diagnosis of a prototype defect using understandable evidence.
- Visiting a factory or watching completed cars leave dispatch.

These are hypotheses to evaluate, not a requirement for separate physics-heavy minigames. They should be fun, brief, directly tied to the simulation, and delegable or skippable after appropriate staffing/experience. Skill at arbitrary arcade tasks should never be the sole determinant of business success. Passive observation and meaningful management events may deliver the desired feeling more efficiently than creating extra minigames.

### 9.3 Progress and identity

Remember assets and products: first car, first profitable month, factory number one, new market entry, bestselling model, first export shipment, major technological milestone and model retirement. Show a company timeline, brand history and a visual collection of historical designs. Let the player revisit what they built decades ago.

An individual car is a design/production result, a factory is an investment with a history, and a dealership or contract is a visible presence in a market. The game should make numbers represent things the player cares about.

### 9.4 Visible departments and changing workforce (future direction)

From the angled factory/planning view, provide a visual window into the management side of the same company: production planning, engineering/R&D, marketing, procurement/finance/administration and other departments as justified. The earliest business may share a single small office; departments expand in footprint, desks, equipment, visible staff and activity according to actual workforce, workload and responsibilities, not merely the passing year. Later offices should become visibly busier and more technologically sophisticated where company growth requires it. Tools/furnishings should reflect the era (e.g. drawing boards, paper files and typewriters giving way to computer-aided design and digital offices); avoid instantaneous visual upgrades disconnected from company investment.

Staffing should affect capacity and output (e.g. engineering projects, marketing reach, production scheduling, sourcing and support), with comprehensible management decisions and no requirement to micromanage every employee. Automation may reduce floor labor per car while engineering/technical and office requirements change or grow as the company grows; total headcount and mix must reflect decisions rather than a scripted increase. Keep the connection between the visible rooms and the authoritative company simulation; exact staffing formulas, office layout/construction and individual-worker simulation remain open. No office/corporate system is commissioned for M000.

## 10. Art direction and presentation

**Approved direction after the M000 visual review:** retain the original pixel-art style, modular 3D-to-2D conversion workflow, cutaway factory presentation, recognizable cars, machinery and workers. Individual assets, final density and settings may still be refined. The reference is the development method used for Chicago's 3D-to-2D character conversion and Stronghold's modular construction approach, not the appearance, assets, levels or interface of those projects.

### 10.1 Established pipeline and refinement

- Author original simplified 3D modules with standard anchors, scale, material and compatibility metadata.
- Assemble representative compatible vehicles from data.
- Render consistent orthographic views under controllable lighting to transparent sprite targets.
- Quantize/downsample and apply deliberate pixel-art styling where appropriate; preserve silhouettes and readability.
- Generate required rotation/facing views and, where useful, intermediate assembly states. Do not generate every possible combination in advance without evidence it is needed.
- Establish deterministic asset IDs and a generation/cache strategy. Validate generation latency, memory, texture sizes, sorting, color variation, animation and zoom legibility.
- Use the same model data in the design studio, factory and archive so they refer to the same vehicle. Decide if the studio uses a 3D preview, generated sprites or both after testing.

**Confirmed two-view factory design:** use both presentations for distinct purposes, not two competing art directions.
- **Planning mode — angled top-down:** hide moving cars and workers as a presentation-only choice to make placement and planning unobstructed. Retain stations, grid/footprints, routes, state and meaningful overlays (bottlenecks/throughput/conveyor direction). Provide construction/editing and a practical pause option.
- **Live mode — isometric:** show cars, workers and station mechanisms operating; prioritize an attractive, legible industrial diorama that the player can simply watch. Minimize intrusive state indicators; optional overlays or problem-only display are suitable proposals. Keep inspection available.
- Both display the same authoritative factory simulation, inventory and production progress; switching cannot reset or alter it. Preserve practical focus/zoom when switching where feasible. Hidden cars still exist in planning mode. Existing M000 toggle is the technical foundation; these purposeful modes are the design direction for gameplay/M001, not a claim that the lab already implements them.

**Density is still open.** Expose/apply 16, 24, 32 and 48 px/m in actual Workshop and Factory views, as well as comparison, so the owner can judge normal zoom, component detail, coherence and performance. Keep all four available in the lab. 32 px/m is a provisional recommendation for gameplay, with 48 px/m a possible higher-detail workshop/showroom option. Do not lock either before owner comparison; current implementation may have density in developer controls but the owner could not readily select it in those views. Preserve vehicle design, factory layout, camera and simulation when changing render settings; investigate cache/regeneration cost rather than silently resetting the scene.

**M000 visual refinements (owner requests; record for next scoped commission):** make stations visibly perform their actual job, driven by existing station progress rather than disconnected timers.
| Station | Visual change |
| --- | --- |
| Chassis fabrication | Short welding spark bursts and localized blue-white welding light/hue on nearby parts |
| Powertrain installation | Engine starts on a stand beside the car; crane/hoist lifts it, moves it above the mounting position, lowers it into the car, retracts empty hook |
| Body installation | Body suspended above chassis, lowered gradually as station progress fills, seated at completion; gantry retracts as feasible |
| Wheel installation | Wheels slide from slightly outside the car into their correct axle positions; subtle final seating |
| Painting | New color progressively covers paintable bodywork bottom-to-top, with a slight dithered transition boundary to evoke sprayed paint; unaffected parts keep their material, and the finish is clean at completion |
| Factory dressing | Add era-appropriate pallet racks, recognizable parts, crates/boxes, bins, tools and sensible nearby industrial clutter without obstructing the functional line |

Maintain correct occlusion with the existing sprite/depth approach, reuse cached/modular assets and lightweight transforms, properties or particles where practical. For paint, prefer masked/shader compositing or equivalent cached visual layers over regenerating every sprite every frame; no expensive dynamic lights or complex physics needed for the welding/hoist/assembly effects. All animations must track actual simulation progress, pause/resume and speed and settle into correct finished states at completion. Rendering must not change production timing, throughput or compatibility. Treat low overhead as a target to validate, not a demonstrated result. The lab remains an internal reusable visual/technical tool; do not add economics, engine R&D, real inventory, campaign or corporate simulation to it.

Keep the environment readable rather than a busy photorealistic factory. Show progress through visible upgrades, era-appropriate buildings, advertisements, equipment, vehicle forms and changing infrastructure. Original icons and concise hover information should make management efficient. Color must not be the only state indicator.

**Confirmed UI principle: icon-first and image-led, not text-heavy.** Use original, consistent pictograms for recognizable actions, navigation, categories, machine and vehicle states; use model thumbnails, component images, station silhouettes and visual previews where they communicate more effectively than descriptions. Buttons do not need to repeat a full label when the icon and context make their purpose clear. Hovering over an icon or image reveals a concise tooltip explaining the action or item; show relevant cost, reason for a disabled state, effect or shortcut when that helps the decision. Tooltip information should also be accessible via keyboard focus and a suitable alternative to hovering where required. Provide accessible names for controls, use text labels where an icon would be ambiguous, and never rely on color or a tooltip alone for a critical warning or irreversible action. Reports, financial statements, detailed comparisons, status messages and instructions remain clear, legible text where appropriate. This is a rule against unnecessary text-heavy controls, not against useful information.

### 10.2 Interface and navigation

Proposed views: HQ/dashboard, vehicle studio, production sites, world market and company archive. Use direct navigation and shortcuts; no mandatory walking or transition animation. The player can see company-wide summaries, drill into a problem, make a decision and return without losing context.

The HQ and visible factory-adjacent administrative departments should change look and scale with era, staffing and activity (see §9.4), but do not copy the arrangement of an older game's interface. Use a distinct, practical layout. Maintain readable text and scalable interface for laptop, desktop and ultrawide use. The gameplay simulation must work without loading 3D scenes.

Examples of tasks that should be quick:
- Is the current vehicle profitable, and why?
- Which stage limits production?
- Which market values our vehicle most at its current price?
- Why did orders fall last month?
- Can we fund development without running out of cash?
- Which currently researched component would improve the next generation?

Do not expose every internal parameter at once. Provide layered information, tooltips, compare views, direct links and explainable forecasts. Large tables need sorting/filtering, batch operations and sensible defaults, not ornamental labels.

### 10.3 Audio

Audio direction not locked. Propose era-appropriate original atmosphere: mechanical workshop/assembly sounds, offices and exhibition ambiance, notifications and subtle music. Sounds should communicate states where useful. Avoid mandatory licensed recordings or music from referenced games. Original/authorized assets only. Audio is not a precondition for the first simulation prototype.

### 10.4 Rival visibility

Provide a competitor overview with original company logos, recognizable model thumbnails, visible market share, recent launches, geographic presence and comparable price/quality/positioning metrics. Where meaningful, allow selecting a rival product to compare directly against one of the player's products. Reports may use tables and text, but the main view should make it immediately apparent who the business is competing against. Publicly observable information and uncertain estimates must be distinguished from actual confidential AI state.

## 11. Difficulty, tutorials, delegation and replayability

Teach the player through participating in an operating business:
- Create a viable first car with clear suggested choices.
- Place and connect the required basic manufacturing stages.
- Source a component and produce the first completed unit.
- Set an understandable price, sell it and see actual financial consequences.
- Identify a bottleneck or mismatch, solve it, and observe improvement.

A guided mode can provide recommended designs, forecasts and explanations. Standard mode provides meaningful competition and economic pressure. Expert mode may increase forecasting uncertainty, competition or constraints rather than silently cheating. Difficulty modes and content are proposed, not selected. Preserve optional deeper information for enthusiasts without making it mandatory.

Delegation should support progressively larger companies: research director, finance, manufacturing, purchasing, sales/regional managers. Player provides policy, goals, budget/reserve thresholds and exceptions. Managers operate within authority and explain what they did. Preserve manual override and the ability to learn from delegated actions.

Replayability comes from multiple markets, starting eras, company specializations, historical variability, rivals, contract offers and product lineage. Candidate sandbox goals include survival, lifetime profit, units sold, prestige, reliability, innovation and regional share. Not all should be maximized by the same strategy.

## 12. Architecture and development approach (proposal)

The existing Unity project is the integration root. Inspect its actual version and render pipeline; never upgrade or change either just to suit this proposal. Follow the FrogBox starter pack, current milestone conventions, GitHub sync rules and GameDevTracker. Do not modify managed pack files without the correct approved workflow.

### 12.1 Simulation and presentation separation

Propose a standalone C# core that does not require rendering, scene state or frame timing to advance the strategic simulation. UI and scene layers issue validated commands and query authoritative read models. Media renderers display visual representations rather than owning economic state.

Potential domains:
- World/calendar/event scheduler and seeded randomness.
- Companies, governance, brands, financial ledger.
- Regions, cohorts, competition, market clearing, distribution.
- Vehicle/platform/component definitions, design projects, technology.
- Factories, station configurations, production orders, production events, inventory.
- Suppliers, contracts, logistics, quality/service outcomes.
- Player and AI command processing / delegation.
- Reports, explainability, progression history and persistence.
- Sprite generation/cache, presentation, input and accessibility.

Use stable identifiers and versioned data definitions; avoid encoding game rules in UI prefabs. Keep simulation determinism for a given input state, command sequence and random seed, with documented limitations. Version saves and support explicit migrations as needed. Historic data should be editable and validated rather than hard-coded all over the project.

### 12.2 Financial and material consistency

Define tick ordering and ownership of each value before coding. One illustrative strategic sequence: receive deliveries, apply decisions/operating events, advance research, simulate manufacturing, dispatch and receive distribution, calculate customer demand/allocate stock, recognize sales and expenses, update reputation/AI and publish reports. The exact scheduling must handle lead times and not grant either side hidden advantages.

Invariants:
- No negative inventory or phantom sales.
- Total units available reconcile with production, deliveries, rejects, sales and closing stock.
- Revenue is not profit; purchases/capital costs are not all identical expense types.
- Cash movements can be traced to events. No double-counting between physical factory events and monthly finance.
- Market purchases do not exceed eligible demand and accessible stock; account for unmet demand separately.
- Invalid module combinations do not create manufacturable products.
- Save/load preserves live orders, balances, designs and time.
- UI viewing and scene changes do not advance the economy.

### 12.3 Developer tools

Propose a developer-only dashboard to advance days/months/years, inspect market demand breakdown and company ledgers, view AI decisions, spawn controlled test scenarios, adjust funds/technology/market parameters in a developer sandbox, trigger disruptions, inspect production queues and export balance reports. Normal saves must clearly distinguish developer interventions if they can alter campaign outcomes.

A headless test harness should eventually simulate many years and multiple seeds, comparing bankruptcy rates, market concentration, margins, utilization, price elasticity, inventory, quality and technological transitions. It tests economic behavior, not just absence of exceptions. Keep settings data-driven and accessible to development. Runtime performance targets and supported hardware need prototype measurements before being locked.

## 13. Proposed implementation ordering

No milestone is approved merely by appearing here. Do not implement from this table without a separately approved commission. Milestone numbers are tentative and must follow the actual milestone file.

| Proposed step | Purpose and scope |
| --- | --- |
| M000 — Visual and Technical Exploration | Delivered for owner review; visual direction and both projections selected; owner-requested final density comparison, station animation and factory dressing refinements recorded separately. No economy or corporate simulation. |
| M001 — First complete business loop | Minimal product design, basic manufacturing flow/capacity, price/quality, segment demand, inventory, sales, finance, understandable summary. Includes one end-to-end loop rather than isolated subsystems. |
| M002 — Production and Industrial Growth | Expand configurable stations/flows, bottlenecks, sourcing, workers, quality, maintenance, investment and research. |
| M003 — Competitive Markets | Autonomous rivals, demand comparison, brands, contracts, market feedback and pacing. |
| M004 — International Expansion | Regions, delivery/distribution, trade access, differences in preferences and costs. |
| M005 — History and Product Generations | Era changes, garage-to-company progression, technology maturity, model lineages, platform reuse, engine/powertrain families, workplace evolution, variants and archive (timing/scope subject to commission). |
| M006+ — Scale and depth | Larger portfolios/factories, delegation, subsidiaries, disruptions, optional activities, scenarios and polishing. |

### 13.1 M000 design questions and potential evidence

M000 demonstrated modular car generation, both projections and a visible interactive production line. The owner responded very positively and selected the two-purpose view direction. Remaining visual refinement requests and density comparison are documented in §10.1 and [M000_VISUAL_LAB.md](M000_VISUAL_LAB.md); owner verification in a running build remains required. Do not conflate visual-direction approval with acceptance of the complete milestone or authorization of M001. No broad economic campaign or engine engineering simulator is within M000.

### 13.2 First complete vertical slice (M001 concept)

Implemented as M001; what was actually built, with its rules and numbers, is in [M001_GARAGE_TO_FACTORY.md](M001_GARAGE_TO_FACTORY.md). The concept below is kept for reference.

Suggested limited period/setting, to be approved later: one company, a small factory, a few original vehicle modules, 1–2 customer cohorts/markets, limited production processes, a small number of simplified autonomous competing manufacturers, price and quality choices, limited capital and inventory, a short repeatable campaign. Historical dates and specifications may be fictional placeholders labelled accordingly.

Player should be able to make a product, see it built, sell it, inspect the outcome and make a better next decision. Show both an inexpensive and a higher-quality viable strategy in suitable circumstances. A factory modification must alter actual output or cost. A price change must alter plausible demand; no arbitrary UI-only profitability. A competing manufacturer's model/price/availability decision must change actual buyer choices or market pressure, not simply act as decorative background. Demonstrate that unsold stock ties up cash. Every feature must be connected to the same simulation, even if simplified.

Prototype validation scenarios:
- High production/weak demand creates inventory accumulation and cash pressure.
- A bottleneck can be diagnosed and improved without a magic capacity bonus.
- A quality investment improves relevant outcomes but has a real cost.
- Low price can increase demand in a suitable cohort without automatically maximizing profit.
- An expensive technical package can appeal to a premium cohort while failing in a tight-budget cohort.
- Repeating the same seed/commands gives consistent results and save/load does not duplicate stock.

### 13.3 Priority matrix

| Essential for defining CarForge | Recommended following the playable loop | Optional/deferred until value proven |
| --- | --- | --- |
| Original modular design | Model generations and platform reuse | Complex engine engineering (generally avoid) |
| Detailed visible production | Suppliers, contracts and trade | Deep stock markets and tax law simulation |
| Price/quality market matching | Brand reputation and reviews | Playable detailed test driving |
| Inventory/finances and cash constraints | Autonomous rival strategies | Mandatory arcade minigames (avoid) |
| Understandable causal feedback | Era progression and disruptions | Every individual buyer/employee simulated |
| Tangible products and facilities | Delegation and multi-site management | Huge exact historical city database |
| Data-driven simulation | Historical archive and atmosphere | Multiplayer and licensed real-world brands |
| Icon-first controls and meaningful tooltips | Rival product comparisons and richer market intelligence | Text-heavy redundant buttons (avoid) |
| Genuine competing manufacturers | Advanced strategic AI, acquisitions and new entrants | AI rivals that only exist as decorative statistics (avoid) |

Do not spend heavily on final visuals before proving asset generation and gameplay. Do not implement advanced accounting, global geopolitical fidelity or a century of content before a narrow loop is demonstrably enjoyable. Conversely, do not allow the physics-free nature of the core to justify reducing the factory or vehicle studio to abstract number menus permanently.

## 14. Risks and what to measure

| Risk | Mitigation / success signal |
| --- | --- |
| Spreadsheet friction | Observe new players finding causal explanations and completing tasks without external notes |
| Too technical for non-enthusiasts | Can create and sell a viable first car from readable choices |
| Factory detached from economy | Changing layout changes authoritative goods, costs and sales outcomes |
| Production becomes repetitive | Templates, delegation and scale-appropriate challenges remain useful |
| Price irrelevant / optimal single design | Test price elasticity and different segments with viable diverse strategies |
| Snowball wealth and stale late game | Changing markets, rivals, technology and assets create new choices; no arbitrary punishment |
| Explosion of art combinations | Prototype modular rendering budget, cache, compatibility and collisions |
| Century of content before core fun | Narrow vertical slice and owner approval before scaling |
| Broken or opaque economy | Ledger/inventory invariants, headless runs, debug traces and visible explanations |
| Unclear identity versus competitors | The complete create-build-sell loop is tangible, original, enjoyable and visible in a short session |

## 15. Open decisions and owner review

- How free/formal the modular vehicle customization is, and exact module families.
- Production grid, station placement, routing granularity, buffer and workforce visualization.
- Exact strategic/factory time relationship and speed controls.
- First prototype historical era and geographic scope; exact long-campaign start/end and pacing, later start choices, historical vs alternate-history behavior, speculative future technology availability. Approx. 1890–2050 and a garage-scale origin are the intended direction.
- Exact market model, quality dimensions, forecasts, finance depth and balancing rules.
- How engineering teams, own-engine development/sourcing, office expansion, era-gated equipment, staffing/delegation and difficulty are surfaced; exact level of individual staff depiction and storage logistics.
- Which optional practical activities actually add enjoyment; whether any are worth a first prototype.
- The final game title/availability, campaign victory conditions, supported platforms beyond the initial PC assumption, audio direction and asset production budget.
- Whether independently researched recommendations change these proposals.

## 16. Research references

These are references for gameplay analysis, not sources of assets, code or game content. Review observations are qualitative and may concern older versions. Use primary sources where available and verify changing details before making claims; historic game manuals/reviews are used to understand general design principles, not to copy their expression or content.

- Detroit: [MobyGames](https://www.mobygames.com/game/2694/detroit/), [RGB Classic Games](https://www.classicdosgames.com/game/Detroit.html), [SierraVault](https://mirror.sierravault.net/1994-detroit). Historical premise and gameplay overview.
- Oil Imperium: [Lemon Amiga manual reference](https://www.lemonamiga.com/doc/oil-imperium/1165), [Amiga Computing and other contemporary reviews](https://amigareviews.leveluphost.com/oilimper.htm), [PC Games Archive](https://www.pcgamesarchive.com/oil-imperium/). Operational variety, competition, delegation and economic tradeoffs; limitations of repetitive tasks.
- Ports of Call: [MobyGames](https://www.mobygames.com/game/7390/ports-of-call/), [Giant Bomb overview](https://wiki-origin.giantbomb.com/wiki/Games/Ports_of_Call). Asset ownership, contract/risk/reinvestment loop and practical involvement.
- GearCity: [Official FAQ](https://gearcity.info/faq.php), [Steam community reviews](https://steamcommunity.com/app/285110/negativereviews/?browsefilter=mostrecent&filterLanguage=english), [developer's 2020 anniversary post](https://ventdev.com/blog/blog_1-20/blog1/). Depth, accessibility and evidence of an audience.
- Automation: [Steam](https://store.steampowered.com/app/293760/Automation__The_Car_Company_Tycoon_Game/). Vehicle design/engineering focus and campaign.
- Production Line: [Steam](https://store.steampowered.com/app/591370/Production_Line__Car_factory_simulation/). Production optimization and gameplay satisfaction.
- Car Manufacture: [Steam](https://store.steampowered.com/app/983380/Car_Manufacture/), [community review sample](https://steamcommunity.com/app/983380/reviews/?browsefilter=toprated). Factory focus and qualitative concerns about progression/feedback.
- Car Tycoon: [MobyGames](https://www.mobygames.com/game/5450/car-tycoon/). Historical review context for scope and execution.
- Automotive industrial transition: [IEA, What Next for the Global Car Industry](https://www.iea.org/reports/what-next-for-the-global-car-industry), [National Academies, Dispelling the Manufacturing Myth](https://www.nationalacademies.org/read/1890/chapter/6). Context for changing supply chains, production methods and powertrains. Specific future historical content still needs research.

---

**One-sentence test:** If a feature does not help the player create a meaningful product, manufacture it, manage the business around it, or feel invested in the company's journey, reconsider that feature before adding complexity.
