# M004 - Engineering & Reputation: handover

Delivered 2026-12-31, not yet accepted. Continues [M003](M003_INDUSTRIAL_AGE.md); only what changed is described here.

## What is new to play

| Page | Key | Purpose |
| --- | --- | --- |
| Engines | `E` | Engine families of the company's own, and the engine works that builds them |
| Quality | `Q` | What owners bring back, why, from which month and station, and the remedies |
| Large orders | from Market or a memo | Orders for many cars at a fixed price and date |
| Showroom | from News | Every model ever built, by family and generation, for every maker |

- **Own engines**: choose the kind, size, tune, workmanship and time on the test bench. An engineer, money and weeks of work are needed. The first version seldom beats the trade; each later version gives more power, uses less, fails less and is simpler to make. An engine fits every car that takes its kind.
- **Engine works**: foundry, machine shop, assembly and test bench beside the main hall, each with places, people and wages. Engines go into the stores and from there to the lines. When none are left, the line stops and a memo says so. Each engine comes from the own works, a contractor, or both.
- **Generations and variants**: start a new design from an existing model. Only what differs has to be developed, so a car with other paint costs little and an improved successor about what its new parts are worth. A successor keeps half of the good or bad name.
- **Quality**: every repair has a true cause: ordinary wear, cheap parts, weak design, careless work that nobody inspected, or careless work the inspector missed. Owners report what broke; only an investigation tells why. Hidden weaknesses of a design are found on the road or by investigating.
- **Remedies**: change the part, call cars back, set a station right, hold a model back, a general repair campaign, or do better in the next generation. Shared parts bring their weakness along.
- **Accidents** happen only where a dangerous part (steering, brakes, wheels, frame and the like) really fails. They cost money and reputation, and more when the weakness was known.
- **Newspapers**: engines, large orders, accidents, repairs, change of the market leader, farewell to models. The archive can be filtered.
- **Large orders**: post offices, cab owners, hotels, councils and others ask for quantities. Finished cars go to signed orders first; missed dates cost a penalty.
- **Rivals** have a character of their own, launch generations, suffer and cure defects, and take orders that are not wanted.

## Rules in short

- Engine works output is set by the slowest stage. More places and people help only there.
- A design hides a weakness more often with new parts, strained frames, cheap grades and short trials; less often with parts that proved themselves.
- A cheap car can be dependable, and a dear one can fail: price has no part in the calculation, only parts, design, work and inspection.
- A cured part is new for cars built 12 days later or more. Cars already sold need the recall.
- Saves: version 4. Companies of M001, M002 and M003 are upgraded on loading; the original stays as `<name>_M001.json`, `_M002.json` or `_M003.json`. Older models keep their data; causes of repairs are recorded from the upgrade on.

## History and abstraction

- *MacPherson v. Buick* (New York, 1916) made car makers answerable to owners who had bought from a dealer (nycourts.gov). Compensation is therefore higher from 1916. There is no recall law in the game, because there was none; calling cars back is a free decision.
- Ford's one-piece vee eight of 1932 had casting and cooling trouble at first (thehenryford.org, hagerty.com): the pattern behind first versions with hidden weaknesses.
- **Abstractions**: all chances, costs, sizes of orders and times; four stages for an engine works; accidents as single reported cases.

## For the next developer

- `Core/CompanyEngines.cs`, `CompanyQuality.cs`, `CompanyContracts.cs`, `CompanyHistory.cs`; pages in `Game/EnginesPage.cs`, `QualityPage.cs`, `HistoryPage.cs` (orders and showroom).
- An own engine is a part like any other: key `own<id>:1`, `VehicleDefinition.engine` holds its id, the picture comes from the catalogue engine it is built like.
- The self-check plays the whole chain in each company given with `-cfmature`.

## Checked

- Compile 0 errors. In-game self-check: 121 of 121 checks, no warnings or errors, 799 buttons pressed. It loads five companies of M001 and M002, one of M003 and two of M004; in the last three it develops an engine, builds it in the works, launches a next generation, investigates, signs an order, and saves and loads.
- Eight simulated companies of 27 years with different strategies and home cities: all solvent, accounts exact. Own accidents 3 to 11 each.
- A large works (8 lines, about 100 people) runs at 99 to 118 frames per second at 8x speed on the development computer.

## Known limitations

- Engines are the only parts a company can make itself.
- Engines are chosen from the kinds in the catalogue; there are no free layouts.
- Accidents of rivals are reported at most every few months, although more may happen.
- Companies upgraded from M003 have no monthly fault history for earlier years.
- Signing an order that the lines cannot fill is possible; the tooltip warns beforehand.

## Playtest checklist

1. Develop an engine in a small company. Is it clear what it costs, and whether it pays?
2. Build the engine works, let one stage fall behind, and watch the line wait. Is the reason clear at once?
3. Sell a car with short trials, then investigate it. Change the part, call the cars back, look at the months chart.
4. Bring out a next generation and a cheap variant. Do the savings make sense?
5. Take a large order that is slightly too big. Fair pressure or annoyance?
6. Look through the showroom and the archive after some years. Does it feel like the history of your company?
7. Are accidents told soberly enough?
