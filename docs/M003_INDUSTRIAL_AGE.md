# M003 - The Industrial Age: handover

Delivered 2026-12-31, not yet accepted. Builds on [M002](M002_MARKETS_AND_INNOVATION.md); only what changed is described here. Continued by [M004](M004_ENGINEERING_AND_REPUTATION.md).

## What is new to play

- **March 1908 to about 1935.** Technologies become available in their historical years, buyers expect more every year, prices and wages follow the times, and wars, booms and the depression change conditions. The newspaper icon beside the cash shows what is going on now.
- **23 cars, 120 body and chassis parts, 32 colours, 73 research projects.** Fourteen choices per car, with electrics as a new one. Six groups of buyers: thrifty, trades, well-to-do, families, firms with goods, sporting drivers.
- **Factory**: two larger premises (up to 48 x 30 m). A route may begin at or end in another route; joined routes build one model together. The storage track holds six cars. Rank buttons (First, In turn, Last) decide who is served first where routes meet. *Output of the works* lists every line with its capacity, slowest station and demand.
- **Newer equipment** for the same job: more output, fewer hours, steadier quality, but dearer, with upkeep, installation days and sometimes slower retooling. A station can be upgraded in place; old equipment stays usable for ever.
- **Offices** (`F`): administration, engineering, production planning, sales, purchasing. Desks are drawn for the people who really work there. Too few clerks lose invoices; planners speed up lines; salesmen win buyers; purchasing cuts parts prices.
- **Sound**: tools, welding, hoists, engines, the hall, newspaper, memos, cash. Volumes under Menu > Sound. Works sounds stop with the clock.
- **Quality pass**: shortcuts to the page a decision needs, prices and shortages explained where they occur, scrolling stores and parts lists, staff empty stations with one button, camera zoom that fits large halls.

## Rules in short

- **Cars are judged against the standard of their year.** Engineering values never change; expectations do. Parts get cheaper for years after their introduction, which keeps a simple, established car alive. From 1912 a used car of a better kind competes with a new one that offers next to nothing.
- **Research** becomes possible in a certain year and still has to be done and paid for.
- **Events** change demand, purses, parts and wages in the countries concerned. They never decide a result.
- **Paint**: varnish dries for weeks and has the widest finish at the price of labour, lacquer dries in hours, metallic colours come last.
- **Saves**: version 3. M001 and M002 companies are upgraded on loading; the original stays as `<name>_M001.json` or `<name>_M002.json`.

## Historical facts and their sources

| Fact used | Source |
| --- | --- |
| Electric starter by Kettering 1911, on the 1912 Cadillac | americanheritage.com |
| Moving assembly line at Highland Park, 7 October 1913; a chassis from 12.5 hours to 93 minutes in early 1914 | thehenryford.org, history.com |
| All-steel body, Dodge 1914; hydraulic brakes on four wheels, Duesenberg 1921 and Chrysler 1924 | history.com |
| Quick-drying lacquer 1923, first on the Oakland; painting falls from weeks to hours | sciencehistory.org, inventionandtech.com, hagerty.com |
| Balloon tyres, Firestone, April 1923 | automotivehistory.org |
| Synchromesh, Cadillac, August 1928 | curbsideclassic.com, jalopnik.com |
| Independent front suspension at General Motors 1933-34 | motorsportmagazine.com |
| Chromium plating 1924, on cars from 1926 | pfonline.com |
| One-piece vee eight, Ford 1932, with early casting and cooling trouble | thehenryford.org, hagerty.com |
| Closed cars from 10 % (1919) to 85 % (1927) of sales in the United States | automobileandamericanlife.blogspot.com, quoting Gunnell |
| United States output about 5.3 million (1929) to 1.3 million (1932) | ebsco.com, encyclopedia.com |
| Car makers limited to a quarter of their 1917 output in late 1918 | newspapers.lib.utah.edu |
| British duty of 33 1/3 % from 1915; French duty 45 % and more in the twenties | Hansard, motorsportmagazine.com |
| United States consumer prices 1913, 1920, 1933 | bls.gov, minneapolisfed.org |

**General knowledge, not checked against a source**: the slump of 1920-21, the American road act of 1916, instalment buying, German inflation, German, Danish and Austrian duties, the first years of oven-dried enamel and safety glass.

## Balancing abstractions (not history)

All sizes of effects, all research costs and times, the number of buyers per city, budgets per group, speeds and prices of stations, effects of departments, and the strength and exact length of events. Several technologies become researchable a little before or after their first appearance so that every year offers something. Rivals, models, colours and newspapers are invented.

## For the next developer

- Content: `Tools/author_game.py` with `Tools/author_era.py` writes the three JSON files. Edit the tools, not the JSON.
- New files: `Core/CompanyEra.cs` (years, events, paint), `Core/CompanyOffices.cs`, `Game/OfficesPage.cs`, `Game/Sound.cs` (every sound is computed; no recordings).
- Self-check: `CarForge.exe -cfgame <folder> [-cfold <folder with old saves>] [-cfmature <folder with companies>]`.
- Checked: compile 0 errors; self-check 0 errors and 0 failed checks, including five M001/M002 saves and three established companies (1916, 1927, 1934; 8 lines, up to 111 people, 73 to 119 fps at 8x speed); eight simulated 27-year companies with different strategies, all solvent, accounts exact.

## Known limitations

- Simulated companies that manage well become very rich; the depression hurts but rarely ruins them. Difficulty needs a human playtest.
- Joined routes build one model together. There is no sorting of different models on a shared stretch.
- Departments have no individual tasks; staff are shown at work, not simulated one by one.

## Playtest checklist

1. New company: is the first half hour clear without outside help?
2. Does a car from 1908 still sell in 1915, and why (Market > Cars on sale)?
3. Build a route that ends in another one, add a storage track, set the rank, watch it in Live.
4. Replace one station by newer equipment. Was it worth the money and the standstill?
5. Hire clerks and salesmen; is their effect noticeable and believable?
6. Listen at normal and at 8x speed, in the hall and on other pages. Tiring or pleasant?
7. Load an older company.
