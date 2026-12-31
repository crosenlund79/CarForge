# M002 - Markets & Innovation: handover

Delivered 2026-12-31, not yet accepted. Builds on [M001](M001_GARAGE_TO_FACTORY.md); only what changed is described here. Version number unchanged until the owner approves a release.

## Play

Choose New company, pick a city on the map, open the garage. The founder's notes lead on from there.

| Page | Key | New in M002 |
| --- | --- | --- |
| Company | 1 | Lines with problems or without a model |
| Vehicle design | 2 | Springs, brakes, gearbox. A light bulb marks parts that must be developed first |
| Research | 3 | Catalogue, progress, founder and engineers |
| Factory | 4 | Drawn routes, line cards along the lower edge, retooling |
| Supplies | 5 | Which line builds a model |
| Workforce | 6 | Engineers |
| Market | 7 | One region at a time, five rivals |
| World map | 8 | Sales offices, advertising, who sells where, why a car does well or badly |
| Finance | 9 | Research, retooling, sales offices, carriage |
| News | 0 | |
| Messages | M | Memos, from any page |

**Building a line** (factory planning, `Tab`): `C` or Draw route; click where it begins, click along the way, finish at a doorway or beyond the far or right-hand wall to cut one ($120). Dragging works too. Then choose a station and click on the route: it snaps on and takes the direction. `Z` takes up the last stretch, `Del` removes, `Esc` ends the tool. Starting at the end of a route extends it. All of it works while paused.

## Rules in short

- **Routes and lines**: a route is one directed track without branches, and every route is a line. Two routes may share a doorway or the last stretch to it. Green marks: the step before or after fits. Red: something is missing; the line panel says what. Check marks in the palette show what fits next.
- **Order of work**: craft bay alone, or frame shop > assembly bay > paint shop, or frame shop > body > engine > wheels > paint. The inspection bench may follow the last step.
- **Models**: a line builds one model. Changing it lets the cars on the line finish, then each station is set up for the parts that differ. The dialog shows days, cost and wages before anything happens. More people at a station set it up faster; interchangeable parts cut it by a third. The change can be called off until the setting-up starts.
- **Pausing** a line on purpose sends no warnings.
- **Messages**: people write by hand, offices type. One message per problem until it is settled; the inbox marks it settled. Go there opens the line, station or page.
- **Regions**: seven markets, five of them possible homes. Each has its own number of buyers, purses, tastes, wages, rent, parts prices, delivery time and skill of applicants.
- **Reaching further**: agent (4 cars a month) > showroom (10) > regional depot (28). Costs grow with distance and city, opening takes time, upkeep is monthly. The maker pays carriage; import duty is added to the buyer's price. Being unknown is the main obstacle: advertising and cars on the road help. Makers are trusted more at home.
- **Rivals**: Harrow & Sons (Detroit), Lakeshore Motor Works (New York), Belmont Carriage Company (London), Valmont et Fils (Paris), Rautenberg Motorenwerke (Berlin). Up to two models each, own research, own agencies. They enlarge, open, cut prices and can fail.
- **Research**: 18 projects, plus five shown as later eras. The founder does one day of research a day, an engineer half to one. Paid day by day, can be put aside. Room for engineers grows with the premises.

## Researched facts and game abstractions

The city texts in the game state facts. All multipliers are balancing choices that follow the direction of the sources, not their size.

| Subject | Found | Source |
| --- | --- | --- |
| Cars in the United States | about 194,000 (1908), 306,000 (1909), 458,000 (1910) | [FRED](https://fred.stlouisfed.org/data/A01108USA258NNBR) |
| Private cars in Britain | 71,381 on 30 September 1908 | [Grace's Guide](https://gracesguide.co.uk/1908_Automotive_Facts_and_Figures) |
| Germany, France | 36,022 motor vehicles (1908); about 23,000 private cars (1909) | Encyclopaedia Britannica 1911, vol. 18 |
| France as the early leader | 30,124 cars made in 1903, about 49 % of the world | [Wikipedia](https://en.wikipedia.org/wiki/Automotive_industry_in_France) (secondary) |
| Overproduction in France 1907 | contemporary report | [Gisborne Times](https://dynamic-rsnz.natlib.govt.nz/newspapers/GIST19071007.2.22) |
| Denmark | 207 cars about 1907; a Ford agent sold 12 cars in 1907 and 32 in 1909 | [Aalborg University](https://vbn.aau.dk/ws/portalfiles/portal/17007086/The_domestication_of_Ford_Model_T_in_Denmark.pdf) |
| Detroit, New York 1910 | 465,766 and 4,766,883 people | [US Census](https://www.census.gov/programs-surveys/decennial-census/decade/decennial-facts.1910.html) |
| Detroit's industries | ship engines, stoves, carriages | [Detroit Historical Society](https://www.detroithistorical.org/learn/online-research/blog/detroits-early-industries) |
| Copenhagen | 462,161 people (1911), free port 1894 | Statesman's Year-Book 1913; [Britannica 1911](https://en.wikisource.org/wiki/1911_Encyclop%C3%A6dia_Britannica/Copenhagen) |
| London, Berlin, Paris, Vienna | about 4.5, 2.1, 2.8 and 2.0 million; rounded | census figures quoted in reference works, not checked at the origin |
| Berlin's electrical firms building cars | NAG (AEG), Protos (Siemens) | [Wikipedia](https://en.wikipedia.org/wiki/Neue_Automobil_Gesellschaft) (secondary) |
| Wages, Germany and England | about 75 : 100 an hour, 83 : 100 a week | [Spectator 1908](https://archive.spectator.co.uk/article/4th-july-1908/16/german-and-english-workmen), [Dominion 1908](https://paperspast.natlib.govt.nz/newspapers/DOM19080814.2.104) |
| Wages, United States and England | about 240 : 100 | [Press 1911](https://paperspast.natlib.govt.nz/newspapers/CHP19110525.2.82), damaged text |
| American duty on cars | 45 %; Britain charged none until 1915 | [Hansard 1910](https://api.parliament.uk/historic-hansard/commons/1910/mar/29/motor-cars-british-and-foreign), [Hansard 1916](https://api.parliament.uk/historic-hansard/commons/1916/feb/21/motor-cars-import-duty) |
| Interchangeable parts, electric starter | Cadillac 1908 and 1912 | [Dewar Trophy](https://en.wikipedia.org/wiki/Dewar_Trophy) |
| Moving assembly line | 1913-14 | [History](https://www.history.com/articles/automobiles) |

**Abstractions and unconfirmed points**
- Buyers per month, budgets, tastes, growth, rent, parts prices, delivery days and skill are invented for balance. Wage differences are compressed: the real gap between America and Europe was much larger.
- French, German, Danish and Austrian import duties could not be confirmed. The game's 10 to 15 % are placeholders.
- All money is in dollars; there are no exchange rates.
- The years shown for the all-steel body, quick-drying lacquer and four-wheel brakes, and the start dates of the pressed-steel frame and magneto, are common knowledge that was not verified. Which part "needs research" is a game decision: most were already on sale somewhere in 1908.
- Rival makers, their cars and mottos are fictional.
- Map outlines: [Natural Earth](https://www.naturalearthdata.com/), public domain, redrawn as pixel art. Modern coastlines; borders are left out.

## Saves

M001 companies load. Cars, people, money, parts, reputation, books and news are kept, and the company is placed in Detroit. **The factory floor cannot be carried over**: M001 allowed stations and doors anywhere, which has no counterpart in drawn routes. All stations are therefore taken back at full book value, cars in work return to the stores as parts, and one craft bay stands ready on a route. A memo explains this. Before the old file could be replaced it is copied to `<name>_M001.json`, which the M001 build still opens. Checked with two M001 test companies and with a copy of a company the owner had played.

## Technical notes

- `Core` additions: `ProductionLine` (routes, snapping, checks), `CompanyLines` (models, retooling, migration), `CompanyResearch`, `CompanyMemos`, `CompanyWorld`. All of it stays free of Unity and deterministic. The lab uses the same `FactorySim` without lines.
- `Game` additions: `Atlas` (map drawing), `WorldPage` (map, founding, research, memos).
- Cities, rivals, techs, agencies and stations are data from `Tools/author_game.py`. `world.json` holds the outlines.
- Self-check `-cfgame <folder>` now draws a line with a simulated mouse while paused, retools, provokes and settles a problem, opens an agency, researches, and compares save and load. `-cfold <folder>` adds M001 saves to migrate.

## Balance

Scripted players over 36 to 48 months: staying at home ends at roughly $38,000 to $66,000 worth in every starting city; exports, research and a second expensive model reach about $130,000; rushed, untested economy cars go bankrupt. Copenhagen's first sale comes latest. Scripted players say little about pacing or fun.

## Limitations

- No branches or crossings in routes. Doorways only in the far and right-hand walls, because the other two are cut away.
- Regions are whole markets; there are no separate dealers or streets, and no factories abroad.
- Rivals are capacity models without a visible factory.
- Handwriting uses fonts installed with Windows and falls back to the serif font.
- No sound. Tested on one computer (RTX 3070 Ti, 1920 x 1080).

## Playtest checklist

1. Compare two cities before founding. Do the differences make sense and matter later?
2. With the clock paused, draw a second route to a new doorway and build frame shop > assembly bay > paint shop. Is it always clear what is missing?
3. Extend, shorten and remove a route. Move a station along it.
4. Give each line its own model, then change one. Do the announced days and costs hold?
5. Take a worker away and let parts run out. Do the messages arrive once, lead to the right place, and stop when settled?
6. Pause a line on purpose: no warnings.
7. Research a part and use it in a new model. Is the engineer worth the wage?
8. Open an agency in another region, with and without advertising. Do the explanations match what happens?
9. Watch one rival at home and abroad.
10. Load an M001 company. Is the message about the floor clear?
