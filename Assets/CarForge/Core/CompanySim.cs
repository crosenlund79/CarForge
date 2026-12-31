using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// The company: owns the production line, money, stock, people and the shared market. Advances only through the
    /// line's fixed steps, so views, frame rate and game speed cannot change any result.
    /// </summary>
    public partial class CompanySim
    {
        public const int MonthDays = 30, Overtime = 60; // days a company may stay overdrawn
        public static readonly string[] Ops = { "prep", "body", "power", "wheel", "finish", "inspect" };
        /// <summary>Parts a car needs beyond the nine visible groups, with the operation that fits them and the quality group they follow.</summary>
        public static readonly string[] FitNames = { "Springs", "Brakes", "Gearbox", "Electrics" }; static readonly string[] FitKinds = { "springs", "brakes", "gearbox", "electrics" }; static readonly int[] FitOp = { 0, 0, 2, 2 }, FitGrade = { 0, 0, 1, 1 };
        static readonly Slot[][] OpSlots = { new[] { Slot.Chassis }, new[] { Slot.Front, Slot.Cabin, Slot.Rear }, new[] { Slot.Engine }, new[] { Slot.Wheels }, new[] { Slot.Grille, Slot.Lamps, Slot.Bumper }, new Slot[0] };

        public readonly GameData Data; public readonly Catalog Catalog; public readonly FactoryData Factory; public readonly FactorySim Line;
        public CompanyState S { get; private set; }
        readonly Dictionary<string, ComponentDef> components = new Dictionary<string, ComponentDef>();
        public event Action<NewsItem> Published; public event Action<string> Notice; public event Action MonthClosed;

        public CompanySim(GameData data, Catalog catalog, FactoryData factory)
        {
            Data = data; Catalog = catalog; Factory = factory;
            foreach (var c in data.components) components[c.id] = c; foreach (var t in data.techs) foreach (var p in t.parts) partTech[p] = t;
            foreach (var m in catalog.Data.modules) if (!components.ContainsKey(m.id)) throw new FormatException($"No commercial data for module '{m.id}'");
            Line = new FactorySim(data.halls[0].width, data.halls[0].depth) { Speed = data.moveSpeed, Running = true };
            Line.Gate = Gate; Line.Peek = Peek; Line.KnownStations = factory.stations; Line.NextUnit = NewUnit; Line.Worked = Worked; Line.Completed = Completed; Line.Delivered = Delivered; Line.Discarded = Dismantle; Line.Ticked = Ticked;
        }

        // ================================================================ starting, saving, time

        public void NewGame(string company, string founder, ulong seed, string city = "detroit")
        {
            if (City(city) == null) throw new FormatException("Unknown city " + city);
            S = new CompanyState { version = 4, home = city, company = company, founder = founder, rng = seed | 1, cash = Data.cash }; eraMonth = -1; Localise(); RefreshEra(); SyncEngines();
            for (int i = 0; i < 8; i++) Rnd();
            Line.Load(new LineSave { width = Data.halls[0].width, depth = Data.halls[0].depth, nextId = 1 }, StationDef);
            S.workers.Add(new Worker { id = S.nextId++, name = founder, skill = 1, founder = true });
            S.books.Add(new MonthBook { month = 0, startEquity = S.cash });
            StarterLine(); OpenMarkets(); for (int i = 0; i < Data.rivals.Length; i++) StartRival(i);
            RefreshApplicants(); RefreshCrew();
        }

        public CompanyState Save() { S.line = Line.Save(); return S; }

        public void Load(CompanyState s)
        {
            if (s == null || s.line == null || s.books.Count == 0) throw new FormatException("This is not a CarForge company");
            if (s.version < 1 || s.version > 4) throw new FormatException("This company was saved by another version of the game");
            foreach (var m in s.models) if (m.design.modules.Length != Catalog.SlotCount || Catalog.Validate(m.design).Count > 0) throw new FormatException("The company uses parts this version does not have");
            S = s; eraMonth = -1; if (s.version == 1) Upgrade(); if (s.version == 2) UpgradeOffices(); if (s.version == 3) UpgradeHistory(); foreach (var c in s.yard) while (c.faults.Count < c.defects) c.faults.Add(0); SyncEngines();
            if (City(s.home) == null) throw new FormatException("The company is in a city this version does not have");
            if (s.markets.Exists(m => m.queue.Length != Data.segments.Length || m.aware.Length != Data.rivals.Length + 1)) throw new FormatException("The markets of this company do not fit this version"); Localise(); RefreshEra(); Line.Load(s.line, StationDef); Line.Running = true; RefreshCrew(); Line.Recheck();
        }

        public StationDef StationDef(string id) { foreach (var d in Factory.stations) if (d.id == id) return d; return null; }

        /// <summary>Real seconds times game speed. All results come from whole fixed steps.</summary>
        public void Advance(float seconds) { if (!S.bankrupt) Line.Advance(seconds); }

        void Ticked() { TickLines(); TickShop(); if (++S.tick >= Data.ticksPerDay) { S.tick = 0; NewDay(); } }

        public int Month => S.day / MonthDays;
        public int CalendarMonth => (Data.startMonth - 1 + Month) % 12;
        public int Year => Data.startYear + (Data.startMonth - 1 + Month) / 12;
        static readonly string[] MonthNames = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        public string DateText(int day) { int m = Data.startMonth - 1 + day / MonthDays; return $"{day % MonthDays + 1} {MonthNames[m % 12]} {Data.startYear + m / 12}"; }
        public string MonthText(int month) { int m = Data.startMonth - 1 + month; return $"{MonthNames[m % 12]} {Data.startYear + m / 12}"; }
        public string Today => DateText(S.day);

        float Rnd() { ulong x = S.rng; x ^= x << 13; x ^= x >> 7; x ^= x << 17; S.rng = x; return (x >> 40) / 16777216f; }
        int Rnd(int n) => Math.Min(n - 1, (int)(Rnd() * n));

        void NewDay()
        {
            S.day++; RefreshEra(); if (S.day % MonthDays == 0) EraNews();
            for (int i = S.orders.Count - 1; i >= 0; i--) if (S.orders[i].due <= S.day) { var p = Stock(S.orders[i].key, true); p.count += S.orders[i].count; p.value += S.orders[i].value; S.orders.RemoveAt(i); }
            Develop(); ResearchDay(); EngineDay(); InquiryDay(); AutoOrder(); TickRivals(); ContractDay(); TradingDay(); FieldDay();
            if (S.cash < 0) { ++S.overdraftDays; if (S.overdraftDays > Overtime) { S.bankrupt = true; Publish("closure", $"{S.company} closes its doors", $"Creditors of {S.company} have called in their debts. The works will be sold.", null, true); } }
            else S.overdraftDays = 0;
            if (S.day % MonthDays == 0) CloseMonth(); WatchDay();
        }

        // ================================================================ money

        public MonthBook Book => S.books[S.books.Count - 1];
        public double PartsValue { get { double v = 0; foreach (var p in S.parts) v += p.value; foreach (var o in S.orders) v += o.value; return v; } }
        public double WorkValue { get { double v = 0; foreach (var s in Line.Stations) { if (s.Unit != null) v += s.Unit.Cost; foreach (var u in s.Store) v += u.Cost; } foreach (var u in S.shopUnits) v += u.cost; foreach (var r in Line.Routes) foreach (var u in r.Units) v += u.Cost; return v; } }
        public double CarsValue { get { double v = 0; foreach (var c in S.yard) v += c.cost; return v; } }
        public double FixedValue { get { double v = S.premises; foreach (var k in S.shop) v += k.value; foreach (var s in Line.Stations) v += s.Value; return v; } }
        public double Equity => S.cash + PartsValue + WorkValue + CarsValue + FixedValue - S.loan;
        public double LoanLimit => Math.Floor(Math.Max(1000, Equity * 0.6) / 500) * 500;
        public const double LoanRate = 0.008;
        public int WageBill { get { int w = 0; foreach (var p in S.workers) w += Pay(p); return w; } }
        public HallDef Hall => Data.halls[S.hall]; public int Rent => (int)Math.Round(Hall.rent * Home.rent * priceNow);
        /// <summary>Power, oil and repairs for the machines, each month.</summary>
        public int MachineCost { get { float u = 0; foreach (var s in Line.Stations) u += s.Def.upkeep; foreach (var k in S.shop) u += 9 + 7 * k.level; return (int)Math.Round(u * priceNow); } }
        public int HallCost(int hall) => (int)Math.Round(Data.halls[hall].cost * priceNow / 50) * 50; public int PriceOf(StationDef d) => (int)Math.Round(d.cost * priceNow / 10) * 10; public int TestCost(int test) => (int)Math.Round(Data.tests[test].cost * developNow / 5) * 5;

        public string Borrow(int amount)
        {
            if (S.loan + amount > LoanLimit) return $"The bank will lend this company no more than ${LoanLimit:N0} in total";
            S.loan += amount; S.cash += amount; Book.cashLoan += amount; return null;
        }
        public string Repay(int amount)
        {
            double a = Math.Min(amount, S.loan); if (a <= 0) return "There is no loan to repay"; if (S.cash < a) return "Not enough cash";
            S.loan -= a; S.cash -= a; Book.cashLoan -= a; return null;
        }

        void Snapshot(MonthBook b) { b.endCash = S.cash; b.endParts = PartsValue; b.endWork = WorkValue; b.endCars = CarsValue; b.endFixed = FixedValue; b.endLoan = S.loan; }
        /// <summary>Brings the open month's closing figures up to date for display.</summary>
        public MonthBook CurrentBook() { Snapshot(Book); return Book; }

        void CloseMonth()
        {
            double wages = WageBill, interest = S.loan * LoanRate;
            S.cash -= wages + Rent + interest; Book.cashWages -= wages; Book.cashRent -= Rent; PayOutlets(); Book.cashInterest -= interest; double run = MachineCost + Math.Round(Book.cashSales * PaperLoss); S.cash -= run; Book.cashUpkeep -= run;
            foreach (var s in Line.Stations) { double d = s.Value * 0.012; s.Value -= (float)d; Book.depreciation += d; }
            foreach (var k in S.shop) { double d = k.value * 0.012; k.value -= (float)d; Book.depreciation += d; } foreach (var e in S.engines) { e.madeLast = e.madeMonth; e.madeMonth = 0; }
            { double d = S.premises * 0.006; S.premises -= d; Book.depreciation += d; }
            Snapshot(Book); Book.closed = true;
            foreach (var m in S.models) { m.soldLast = m.soldMonth; m.missedLast = m.missedMonth; m.builtLast = m.builtMonth; m.soldMonth = m.missedMonth = m.builtMonth = 0; m.recentClaims = (int)(m.recentClaims * 0.75f); }
            foreach (var w in S.workers) if (!w.founder) w.skill = Math.Min(1, w.skill + (1 - w.skill) * 0.06f);
            S.supplier = Math.Max(0.88f, Math.Min(1.18f, S.supplier + (Rnd() - 0.5f) * 0.06f + (1 - S.supplier) * 0.1f));
            MonthlyLeader(); MonthlyRivals(); MonthlyMarkets(); MonthlyContracts(); foreach (var l in Line.Lines) { l.BuiltLast = l.BuiltMonth; l.BuiltMonth = 0; l.DownLast = l.DownMonth; l.DownMonth = 0; } RefreshApplicants();
            S.books.Add(new MonthBook { month = Month, startEquity = Book.Equity }); if (S.books.Count > 420) S.books.RemoveAt(0);
            RefreshCrew(); MonthClosed?.Invoke();
        }

        // ================================================================ designs

        public ComponentDef Component(string module) => components[module];
        /// <summary>0 running gear, 1 engine, 2 coachwork.</summary>
        public static int GradeGroup(Slot s) => s == Slot.Chassis || s == Slot.Wheels ? 0 : s == Slot.Engine ? 1 : 2;
        public static readonly string[] GroupNames = { "Running gear", "Engine", "Coachwork" };

        /// <summary>The engineering values of a design, which never change once it is built.</summary>
        public Ratings Raw(VehicleDefinition v, int[] grades, int test)
        {
            var r = new Ratings(); float rel = 0, comfort = 0, finish = Catalog.Paint(v.paint).finish, room = 0, cargo = 0, extra = 0, thrift = 1, weight = 0, rated = 1, hp = 1, drive = 1;
            bool ownEngine = v.engine != 0; for (int i = 0; i < Catalog.SlotCount; i++) { var c = components[PartId(v, i)]; rel += c.reliability; comfort += c.comfort; finish += c.finish; room += c.room; cargo += c.cargo; extra += c.performance; thrift *= c.thrift; weight += c.weight; if (c.rated > 0) rated = c.rated; if (c.hp > 0) hp = c.hp; }
            for (int i = 0; i < FitKinds.Length; i++) { var c = components[Fitting(v, i)]; rel += c.reliability; comfort += c.comfort; finish += c.finish; weight += c.weight; extra += c.performance; thrift *= c.thrift; drive *= c.gear; }
            var gear = Data.grades[grades[0]]; var eng = Data.grades[grades[1]]; var body = Data.grades[grades[2]];
            r.Weight = weight; r.Power = hp; r.Stress = hp / rated; float ratio = hp / (weight / 1000);
            r.Performance = Math.Max(0, (ratio * drive - 9) / 27 + extra); r.Cargo = Math.Max(0, cargo * (ratio < 14 ? 0.6f + 0.4f * ratio / 14 : 1)); r.Economy = Math.Max(0, 1.15f - (weight * 0.009f + hp * 0.10f) / thrift / 16); r.Mph = (int)Math.Round(13 + 8.2 * Math.Sqrt(hp * drive) * Math.Pow(600 / weight, 0.18));
            rel += gear.reliability * 0.6f + eng.reliability * (ownEngine ? 0.3f : 0.8f) + body.reliability * 0.25f + Data.tests[test].reliability;
            rel -= Math.Max(0, r.Stress - 1) * 0.45f; rel -= Math.Max(0, 14 - ratio) * 0.022f; // overstressed frame, overloaded engine
            if (rel > 0.85f) rel = 0.85f + (rel - 0.85f) * 0.35f; // the last faults are the hardest to find
            r.Reliability = Clamp(rel, 0.05f, 0.96f);
            r.Comfort = Math.Max(0, comfort + body.comfort + gear.comfort * 0.6f);
            r.Finish = Math.Max(0, finish + 0.10f + body.finish + eng.finish * 0.2f + gear.finish * 0.3f);
            r.Room = room;
            return r;
        }
        /// <summary>A design as the buyers of today see it.</summary>
        public Ratings Rate(VehicleDefinition v, int[] grades, int test) => Judge(Raw(v, grades, test));
        public Ratings Rate(CarModel m) { if (!m.Rated) { m.Raw = Raw(m.design, m.grades, m.test); m.Rated = true; } return Judge(m.Raw); }
        static float Clamp(float v, float lo = 0, float hi = 1) => v < lo ? lo : v > hi ? hi : v;

        public float PartPrice(string key) { var made = EngineOf(key); if (made != null) return EnginePrice(made, made.source == 1); int i = key.IndexOf(':'); string id = key.Substring(0, i); return components[id].cost * Data.grades[key[i + 1] - '0'].cost * S.supplier * Home.parts * partsAt[Index(home)] * Maturity(id); }
        public static string PartKey(VehicleDefinition v, int[] grades, int slot) => slot == (int)Slot.Engine && v.engine != 0 ? EngineKey(v.engine) : v.modules[slot] + ":" + grades[GradeGroup((Slot)slot)];
        public string Fitting(VehicleDefinition v, int kind) { if (v.fittings != null && kind < v.fittings.Length && !string.IsNullOrEmpty(v.fittings[kind])) return v.fittings[kind]; foreach (var c in Data.components) if (c.fit == FitKinds[kind]) return c.id; throw new FormatException("No parts for " + FitKinds[kind]); }
        public List<ComponentDef> Fittings(int kind) { var l = new List<ComponentDef>(); foreach (var c in Data.components) if (c.fit == FitKinds[kind]) l.Add(c); return l; }
        /// <summary>Every part a car needs, as stock keys: the nine visible groups, then springs, brakes and gearbox.</summary>
        public List<string> Keys(VehicleDefinition v, int[] grades) { var l = new List<string>(); for (int i = 0; i < Catalog.SlotCount; i++) l.Add(PartKey(v, grades, i)); for (int i = 0; i < FitKinds.Length; i++) l.Add(Fitting(v, i) + ":" + grades[FitGrade[i]]); return l; }
        List<string> OpKeys(CarModel m, int op) { var l = new List<string>(); foreach (var s in OpSlots[op]) l.Add(PartKey(m.design, m.grades, (int)s)); for (int i = 0; i < FitKinds.Length; i++) if (FitOp[i] == op) l.Add(Fitting(m.design, i) + ":" + m.grades[FitGrade[i]]); return l; }
        public string PartName(string key) { string id = key.IndexOf(':') < 0 ? key : key.Substring(0, key.IndexOf(':')); return Catalog.Get(id)?.name ?? components[id].name; }
        public float PartsCost(VehicleDefinition v, int[] grades) { float c = 0; foreach (var k in Keys(v, grades)) c += PartPrice(k); return c; }
        /// <summary>Every maker buys at the prices of its own city.</summary>
        public float PartsCost(CarModel m) => PartsCost(m.design, m.grades) / (Home.parts * partsAt[Index(home)]) * HomeOf(m.maker).parts * partsAt[Index(HomeOf(m.maker))];

        /// <summary>Relative amount of work each operation needs for this design.</summary>
        public float WorkFactor(VehicleDefinition v, int[] grades, string op)
        {
            int k = Array.IndexOf(Ops, op); if (k < 0 || OpSlots[k].Length == 0) return 1;
            float w = 0, g = 0; foreach (var s in OpSlots[k]) { w += components[PartId(v, (int)s)].work; g += Data.grades[grades[GradeGroup(s)]].work; }
            w /= OpSlots[k].Length; g /= OpSlots[k].Length;
            if (op == "body") w = 0.4f * w + 0.6f * components[v.modules[(int)Slot.Cabin]].work;
            if (op == "finish") w = (0.4f * w + 0.6f * components[v.modules[(int)Slot.Cabin]].work) * Catalog.Paint(v.paint).work;
            return w * g;
        }
        /// <summary>Working seconds for one skilled person in the craft bay, a fair comparison between designs.</summary>
        public float WorkContent(VehicleDefinition v, int[] grades) => StationSeconds(StationDef("craft"), v, grades);
        public float StationSeconds(StationDef d, VehicleDefinition v, int[] grades) { float t = 0; for (int i = 0; i < d.work.Length; i++) t += d.workSeconds[i] * WorkFactor(v, grades, d.work[i]); return t; }
        public float DaySeconds => Data.ticksPerDay * FactorySim.Step;
        /// <summary>Wages for the work in one car at the average current rate; the founder draws no wage.</summary>
        public float LabourEstimate(VehicleDefinition v, int[] grades) { if (S == null) return 0; int n = 0; float w = 0; foreach (var p in S.workers) if (p.station != 0) { n++; w += Pay(p); } return n == 0 ? 0 : WorkContent(v, grades) * 0.8f * (w / n) / (MonthDays * DaySeconds); }

        public CarModel Model(int id) { foreach (var m in S.models) if (m.id == id) return m; return null; }
        public List<CarModel> Own { get { var l = new List<CarModel>(); foreach (var m in S.models) if (m.maker == 0 && m.status != ModelStatus.Retired) l.Add(m); return l; } }
        public string Maker(CarModel m) => m.maker == 0 ? S.company : Data.rivals[m.maker - 1].name;

        public const int MaxModels = 8;
        /// <summary>Starts development. Null on success, otherwise the reason.</summary>
        public string Release(VehicleDefinition v, int[] grades, int test, int price, out CarModel model, CarModel parent = null, bool next = false)
        {
            model = null; var bad = Catalog.Validate(v); if (bad.Count > 0) return bad[0];
            if (string.IsNullOrWhiteSpace(v.name)) return "Give the model a name first";
            foreach (var m in S.models) if (m.maker == 0 && m.status != ModelStatus.Retired && string.Equals(m.name, v.name, StringComparison.OrdinalIgnoreCase)) return $"There is already a model called {v.name}";
            if (Own.Count >= MaxModels) return $"{MaxModels} models is all this company can look after. Retire one first";
            var locked = Locked(v); if (locked.Count > 0) return $"{PartName(locked[0])} must be developed first: {TechFor(locked[0]).name}"; if (!PaintKnown(v.paint) || !PaintKnown(v.paint2)) return "This colour must be developed first";
            var own = Engine(v.engine); if (v.engine != 0 && (own == null || own.status != EngineStatus.Ready || own.shape != v.modules[(int)Slot.Engine])) return "This engine is not in production"; int cost = DevCost(v, grades, test); float days = DevDays(v, grades, test); if (S.cash < cost) return $"Development costs ${cost:N0}";
            S.cash -= cost; Book.cashDevelopment -= cost;
            model = new CarModel { id = S.nextModel++, name = v.name.Trim(), design = v.Clone(), grades = (int[])grades.Clone(), test = test, status = ModelStatus.Developing, devLeft = days, price = price }; if (parent != null) { model.parent = parent.id; model.generation = parent.generation + (next ? 1 : 0); }
            S.models.Add(model); return null;
        }
        public string Retire(CarModel m)
        {
            int n = InWork(m); if (n > 0) return $"{n} car{(n > 1 ? "s are" : " is")} still in work. Pause the line's orders with a stock target of 0 and let them be finished first";
            foreach (var l in Line.Lines) { if (l.Next == m.id) CancelChange(l); if (l.Model == m.id) l.Model = 0; }
            m.build = false; m.keepParts = 0; m.status = ModelStatus.Retired; Farewell(m); foreach (var c in S.contracts) if (c.state == 1 && c.model == m.id) c.due = Math.Min(c.due, S.day + 1); return null;
        }
        public Worker Founder => S.workers[0];
        public bool FounderInOffice => Founder.station == 0 && !S.founderResearch;
        /// <summary>Days of design work done per day: the works itself, the founder when away from the shop floor, and the engineers.</summary>
        public float DesignSpeed { get { float v = Founder.station == 0 ? 2 : 1; foreach (var w in S.workers) if (w.engineer) v += 0.4f + 0.2f * w.skill; return v; } }

        void Develop()
        {
            foreach (var m in S.models)
                if (m.maker == 0 && m.status == ModelStatus.Developing && (m.devLeft -= DesignSpeed) <= 0)
                {
                    m.status = ModelStatus.Ready; m.devLeft = 0; m.build = true; m.record = 0.5f * S.reputation / 100 + 0.5f * Rate(m).Reliability; if (Model(m.parent) is CarModel before && before.sold > 10) m.record = 0.5f * m.record + 0.5f * before.record; HideFlaws(m);
                    Line.Lines.ForEach(l => { if (l.Model == 0 && l.Next == 0) AssignModel(l, m); });
                    var at = Line.Lines.Find(l => l.Model == m.id); Send("ready", "", "The drawing office", $"The {m.name} is ready", $"The drawings of the {m.name} are approved. " + (at != null ? $"{at.Name} will build it as soon as its parts are in the stores." : "No line builds it yet: choose one in the factory. A line that now builds something else must be retooled."), at != null ? "Supplies" : "Factory", false, true);
                }
        }

        // ================================================================ supplies

        public PartStock Stock(string key, bool create = false) { foreach (var p in S.parts) if (p.key == key) return p; if (!create) return null; var n = new PartStock { key = key }; S.parts.Add(n); return n; }
        public int InStock(string key) => Stock(key)?.count ?? 0;
        public int OnOrder(string key) { int n = 0; foreach (var o in S.orders) if (o.key == key) n += o.count; return n; }
        public static float Discount(int sets) => sets >= 25 ? 0.12f : sets >= 10 ? 0.06f : 0;
        public float PurchaseFactor(int sets) => (1 - Discount(sets)) * (1 - BuyerDiscount) * (FounderInOffice ? 0.96f : 1);
        public float SetPrice(CarModel m, int sets) => (PartsCost(m) - (MadeHere(m) ? PartPrice(EngineKey(m.design.engine)) : 0)) * PurchaseFactor(sets) * sets;
        /// <summary>Whether the engine of a model comes only from the company's own works.</summary>
        public bool MadeHere(CarModel m) => Engine(m.design.engine) is OwnEngine e && e.source == 0;

        public string BuySets(CarModel m, int sets)
        {
            float cost = SetPrice(m, sets); if (S.cash < cost) return $"{sets} set{(sets > 1 ? "s" : "")} of parts cost ${cost:N0}";
            foreach (var k in Keys(m.design, m.grades)) if (!(EngineOf(k) is OwnEngine e && e.source == 0)) Order(k, sets, PurchaseFactor(sets));
            return null;
        }
        void Order(string key, int count, float factor)
        {
            double cost = (EngineOf(key) is OwnEngine e ? EnginePrice(e, true) : PartPrice(key)) * factor * count; S.cash -= cost; Book.cashParts -= cost;
            S.orders.Add(new PartOrder { key = key, count = count, value = cost, due = S.day + DeliveryDays });
        }
        /// <summary>Cars that can still be completed from the parts in store.</summary>
        public int SetsInStore(CarModel m, bool withOrders = false) { int n = int.MaxValue; foreach (var k in Keys(m.design, m.grades)) { n = Math.Min(n, InStock(k) + (withOrders ? OnOrder(k) : 0)); } return n; }
        /// <summary>Sells parts back to the trade at 60 % of what they cost.</summary>
        public double SellSpare(string key) { var p = Stock(key); if (p == null || p.count == 0) return 0; double got = p.value * 0.6; S.cash += got; Book.cashParts += got; Book.losses += p.value - got; S.parts.Remove(p); return got; }

        /// <summary>Tops stores up to the level set for each model. Parts already waiting in cars are not counted again.</summary>
        void AutoOrder()
        {
            var want = new Dictionary<string, int>();
            foreach (var m in S.models) if (m.maker == 0 && Builds(m) && m.status == ModelStatus.Ready && m.keepParts > 0) foreach (var k in Keys(m.design, m.grades)) { want.TryGetValue(k, out int n); want[k] = n + m.keepParts; }
            if (want.Count == 0) return;
            double total = 0; var list = new List<(string key, int n)>();
            foreach (var w in want) { int n = w.Value - InStock(w.Key) - OnOrder(w.Key); if (EngineOf(w.Key) is OwnEngine e) { if (e.source == 0) continue; if (e.source == 2) { n -= InShop(e.id); if (InStock(w.Key) + OnOrder(w.Key) + InShop(e.id) > w.Value * 0.6f) continue; n = Math.Max(1, n / 2); } } if (n > 0) { list.Add((w.Key, n)); total += PartPrice(w.Key) * PurchaseFactor(1) * n; } }
            if (list.Count == 0) return;
            if (total <= S.cash) { foreach (var l in list) Order(l.key, l.n, PurchaseFactor(l.n)); return; }
            foreach (var l in list) if (PartPrice(l.key) * 2.2f <= S.cash || PartPrice(l.key) <= S.cash - WageBill * 0.5) Order(l.key, 1, PurchaseFactor(1)); // short of money: one at a time
        }

        // ================================================================ premises, equipment and people

        /// <summary>Builds a station on the route place nearest to a cell, or a doorway in the nearest outer wall.</summary>
        public string BuyStation(StationDef d, int x, int z, out Station station)
        {
            station = null; bool door = d.Out < 0; ProductionLine line = null; int at = 0; string why; if (door) why = Line.DoorSpot(x, z, out _, out _, out _); else Line.Snap(d, x, z, null, out line, out at, out why); if (why != null) return why;
            if (d.tech != "" && !Knows(d.tech)) return $"Must be developed first: {Tech(d.tech).name}"; int cost = PriceOf(d); if (S.cash < cost) return $"{d.name} costs ${cost:N0}";
            station = door ? Line.PlaceDoor(d, x, z) : Line.PlaceOn(d, line, at); if (!door) FitOut(station); station.Value = cost; S.cash -= cost; Book.cashEquipment -= cost; if (d.tech != "") station.Install = InstallDays(d) * 0.5f; RefreshCrew(); return null;
        }
        public float ResaleValue(Station s) => (float)Math.Floor(s.Value * 0.6f);
        public void SellStation(Station s)
        {
            float got = ResaleValue(s); S.cash += got; Book.cashEquipment += got; Book.losses += s.Value - got;
            foreach (var w in S.workers) if (w.station == s.Id) w.station = 0;
            Line.TakeOut(s); RefreshCrew();
        }
        /// <summary>Days a new machine needs until it runs. The old one stands still meanwhile.</summary>
        public static float InstallDays(StationDef d) => d.cost < 700 ? 1.5f : 3 + Math.Min(9, d.cost / 700f);
        static bool SameJob(StationDef a, StationDef b) { if (a == b || a.work.Length == 0 || a.In != b.In || a.Out != b.Out || a.work.Length != b.work.Length) return false; for (int i = 0; i < a.work.Length; i++) if (a.work[i] != b.work[i]) return false; return true; }
        /// <summary>Other equipment that does the same job on the same spot.</summary>
        public List<StationDef> Alternatives(StationDef d) { var l = new List<StationDef>(); foreach (var x in Factory.stations) if (SameJob(d, x)) l.Add(x); return l; }
        public double UpgradeCost(Station s, StationDef d) => PriceOf(d) - ResaleValue(s);
        public string Upgrade(Station s, StationDef d)
        {
            if (!SameJob(s.Def, d)) return "This does a different job"; if (d.tech != "" && !Knows(d.tech)) return $"Must be developed first: {Tech(d.tech).name}"; if (s.Install > 0) return "Still being installed"; double cost = UpgradeCost(s, d); if (S.cash < cost) return $"{d.name} costs ${cost:N0} after selling the old equipment";
            S.cash -= cost; Book.cashEquipment -= cost; Book.losses += s.Value - ResaleValue(s); s.Value = PriceOf(d); s.Def = d; s.Install = InstallDays(d); s.Seconds = 0; s.Setup = s.SetupTotal = 0; s.Busy = s.Blocked = s.Starved = 0; s.Slack = 0.6f; RefreshCrew(); Line.Recheck(); return null;
        }

        public string Expand()
        {
            if (S.hall + 1 >= Data.halls.Length) return "These are the largest premises available";
            var h = Data.halls[S.hall + 1]; int cost = HallCost(S.hall + 1); if (S.cash < cost) return $"Moving to the {h.name.ToLowerInvariant()} costs ${cost:N0}";
            S.cash -= cost; Book.cashPremises -= cost; S.premises += cost; S.hall++; S.guideExpanded = 1; Line.Grow(h.width, h.depth);
            Publish("company", $"{S.company} takes larger premises", $"The firm has moved from a {Data.halls[S.hall - 1].name.ToLowerInvariant()} to a {h.name.ToLowerInvariant()}. Neighbours report that the hammering now starts earlier.", null, false);
            return null;
        }

        public Station Station(int id) { foreach (var s in Line.Stations) if (s.Id == id) return s; return null; }
        public List<Worker> CrewOf(Station s) { var l = new List<Worker>(); foreach (var w in S.workers) if (w.station == s.Id) l.Add(w); return l; }
        public static bool NeedsCrew(StationDef d) => d.work.Length > 0;
        public string Assign(Worker w, Station s)
        {
            if (InOffice(w) && s != null) return "Office staff do not work on the shop floor";
            if (s != null) { if (!NeedsCrew(s.Def)) return $"{s.Def.name} need no staff"; if (w.station != s.Id && CrewOf(s).Count >= FactorySim.MaxCrew) return "Three people is all that fit around one car"; }
            w.station = s?.Id ?? 0; RefreshCrew(); return null;
        }
        public string Hire(Worker applicant)
        {
            if (!S.applicants.Remove(applicant)) return "No longer available";
            applicant.id = S.nextId++; applicant.hired = S.day; S.workers.Add(applicant); S.guideHired = 1;
            Station best = null; foreach (var s in Line.Stations) if (NeedsCrew(s.Def) && CrewOf(s).Count == 0) { best = s; break; }
            if (best == null) foreach (var s in Line.Stations) if (NeedsCrew(s.Def) && CrewOf(s).Count < FactorySim.MaxCrew && (best == null || CrewOf(s).Count < CrewOf(best).Count)) best = s;
            applicant.station = best?.Id ?? 0; RefreshCrew(); return null;
        }
        /// <summary>Two weeks' wages are due on dismissal.</summary>
        public string Dismiss(Worker w)
        {
            if (w.founder) return "The founder stays"; double pay = Pay(w) * 0.5; S.cash -= pay; Book.cashWages -= pay; S.workers.Remove(w); RefreshCrew(); return null;
        }
        void RefreshApplicants()
        {
            S.applicants.Clear(); RefreshCandidates();
            for (int i = 0; i < Home.applicants + S.hall; i++)
            {
                string name; int guard = 0; do name = Data.people[Rnd(Data.people.Length)]; while (++guard < 40 && (S.workers.Exists(w => w.name == name) || S.applicants.Exists(w => w.name == name)));
                float skill = Clamp(0.35f + Home.skill + 0.5f * Rnd(), 0.2f, 0.95f); S.applicants.Add(new Worker { name = name, skill = skill, wage = (int)Math.Round((34 + skill * 34 + Rnd() * 6) * Home.wages / 2) * 2 });
            }
        }
        public PaceDef PaceOf(Station s) => Data.paces[s.Line?.Pace ?? S.pace];
        public static float SkillSpeed(float skill) => 0.7f + 0.3f * skill;
        public float CrewRate(List<Worker> crew, Station s) { if (crew.Count == 0) return 0; float k = 0; foreach (var w in crew) k += SkillSpeed(w.skill); return k / crew.Count * (1 + 0.6f * (crew.Count - 1)) * PaceOf(s).speed * MethodSpeed(s.Def) * PlannerSpeed; }
        /// <summary>Sets the pace of one line, or of the whole works.</summary>
        public void SetPace(int p, ProductionLine line = null) { if (line != null) line.Pace = p; else { S.pace = p; foreach (var l in Line.Lines) l.Pace = p; } RefreshCrew(); }
        public void RefreshCrew() { Line.Speed = Data.moveSpeed * Method(t => t.conveyor); foreach (var s in Line.Stations) { var c = CrewOf(s); s.Crew = c.Count; s.Rate = NeedsCrew(s.Def) ? CrewRate(c, s) : 1; } RefreshShop(); }

        // ================================================================ production

        public int OwnStock(CarModel m) { int n = 0; foreach (var c in S.yard) if (c.model == m.id) n++; return n; }
        public int InWork(CarModel m) { int n = 0; foreach (var s in Line.Stations) { if (s.Unit?.Model == m.id) n++; foreach (var u in s.Store) if (u.Model == m.id) n++; } foreach (var r in Line.Routes) foreach (var u in r.Units) if (u.Model == m.id) n++; return n; }

        public string CurrentOp(Station s) => s.Def.work.Length == 0 ? null : s.Def.work[OpIndex(s.Def, s.Progress, out _)];
        /// <summary>Operation at a point of the cycle, and how far that operation itself has come.</summary>
        public static int OpIndex(StationDef d, float progress, out float part)
        {
            float total = 0, at = 0; foreach (float w in d.workSeconds) total += w;
            for (int i = 0; i < d.work.Length; i++) { float len = d.workSeconds[i] / total; if (progress < at + len || i == d.work.Length - 1) { part = Math.Max(0, Math.Min(1, (progress - at) / len)); return i; } at += len; }
            part = 0; return 0;
        }

        /// <summary>Whether a station may work now, without changing anything.</summary>
        StationStatus Peek(Station s)
        {
            if (!NeedsCrew(s.Def)) return StationStatus.Working; var line = s.Line; if (line == null) return StationStatus.NotConnected; if (s.Install > 0) return StationStatus.Installing;
            if (s.Setup > 0) return s.Crew == 0 ? StationStatus.NoWorker : StationStatus.Retooling; if (line.Paused) return StationStatus.Paused; if (s.Crew == 0) return StationStatus.NoWorker;
            if (s.Unit == null) return s.Def.In >= 0 || !s.Free ? StationStatus.Working : MayStart(line); if (s.Progress >= 1) return StationStatus.Working;
            int op = Array.IndexOf(Ops, CurrentOp(s)); if ((s.Unit.Fitted & 1 << op) != 0) return StationStatus.Working;
            foreach (var k in OpKeys(Model(s.Unit.Model), op)) if (InStock(k) == 0) return StationStatus.NoParts; return StationStatus.Working;
        }

        /// <summary>Whether a line may start another car of its model.</summary>
        public bool Sound(ProductionLine line) => line.Into == 0 && line.From == 0 && !Line.Lines.Exists(o => o.Into == line.Id || o.From == line.Id) ? line.Sound : Line.Group(line).TrueForAll(l => l.Sound);
        StationStatus MayStart(ProductionLine line)
        {
            if (!Sound(line)) return StationStatus.NotConnected; if (line.Next != 0 || line.Retooling) return StationStatus.Retooling; var m = Model(line.Model); if (m == null || m.held || m.status != ModelStatus.Ready || OwnStock(m) + InWork(m) >= m.stockLimit) return StationStatus.NoOrder;
            foreach (var k in OpKeys(m, 0)) if (InStock(k) == 0) return StationStatus.NoParts; return StationStatus.Working;
        }

        StationStatus Gate(Station s)
        {
            var st = Peek(s); if (st != StationStatus.Working || s.Unit == null || !NeedsCrew(s.Def) || s.Progress >= 1) return st;
            if (s.Progress <= 0 || s.Seconds <= 0) { var car = Model(s.Unit.Model); s.Seconds = StationSeconds(s.Def, car.design, car.grades); }
            int op = Array.IndexOf(Ops, CurrentOp(s)); if ((s.Unit.Fitted & 1 << op) == 0) Fit(s.Unit, op); return st;
        }

        /// <summary>Takes the parts for one operation from the stores into the car.</summary>
        void Fit(Unit u, int op)
        {
            foreach (var k in OpKeys(Model(u.Model), op)) { TakeEngine(k, u); var p = Stock(k); double each = p.value / p.count; p.value -= each; p.count--; if (p.count == 0) S.parts.Remove(p); u.Cost += (float)each; }
            u.Fitted |= 1 << op;
        }

        /// <summary>A car that lost its place is taken apart: its parts return to the stores, the wages spent on it are gone.</summary>
        void Dismantle(Unit u)
        {
            var m = Model(u.Model); if (m == null || u.Cost <= 0) return; var keys = new List<string>(); for (int op = 0; op < OpSlots.Length; op++) if ((u.Fitted & 1 << op) != 0) keys.AddRange(OpKeys(m, op));
            double list = 0; foreach (var k in keys) list += PartPrice(k); foreach (var k in keys) { var p = Stock(k, true); p.count++; p.value += u.Cost * PartPrice(k) / list; }
        }

        /// <summary>Parts the station is waiting for, empty when none.</summary>
        public List<string> Missing(Station s)
        {
            var l = new List<string>(); if (s.Status != StationStatus.NoParts) return l; var m = s.Unit != null ? Model(s.Unit.Model) : s.Line == null ? null : Model(s.Line.Model); if (m == null) return l;
            foreach (var k in OpKeys(m, s.Unit == null ? 0 : Array.IndexOf(Ops, CurrentOp(s)))) if (InStock(k) == 0) l.Add(k); return l;
        }

        Unit NewUnit(Station s) { var m = Model(s.Line.Model); s.Line.Started++; return new Unit { Model = m.id, Line = s.Line.Id, Design = m.design }; }

        void Worked(Station s)
        {
            if (s.Unit == null || !NeedsCrew(s.Def)) return;
            float wage = 0; foreach (var w in S.workers) if (w.station == s.Id) wage += Pay(w);
            s.Unit.Labour += wage * FactorySim.Step / (MonthDays * DaySeconds);
        }

        void Completed(Station s)
        {
            var u = s.Unit; if (!NeedsCrew(s.Def)) return;
            var m = Model(u.Model); var crew = CrewOf(s); float skill = 0; foreach (var w in crew) skill += w.skill / crew.Count;
            foreach (var op in s.Def.work)
            {
                if (op == "inspect")
                {
                    if (u.Checked) continue; u.Checked = true; int found = 0;
                    for (int i = u.Defects - 1; i >= 0; i--) if (Rnd() < 0.72f + 0.23f * skill) { found++; u.Faults.RemoveAt(i); }
                    if (found > 0) { s.Progress = Math.Max(0.2f, 1 - 0.35f * found); } // put right on the spot
                    continue;
                }
                float faults = 0; foreach (var slot in OpSlots[Array.IndexOf(Ops, op)]) faults += Data.grades[m.grades[GradeGroup(slot)]].faults / OpSlots[Array.IndexOf(Ops, op)].Length;
                if (Rnd() < FaultChance(s, skill) * faults) u.Faults.Add(Array.IndexOf(Ops, op) + (s.Id << 4));
            }
        }
        /// <summary>Chance that one operation leaves a fault behind.</summary>
        public float FaultChance(Station s, float skill) => 0.085f * (1.9f - 1.35f * skill) * s.Def.care * PaceOf(s).faults * MethodFaults * CareOf(s.Id);

        void Delivered(Unit u)
        {
            var m = Model(u.Model); S.yard.Add(new StockCar { model = u.Model, day = S.day, defects = u.Defects, faults = new List<int>(u.Faults), inspected = u.Checked, cost = u.Cost, labour = u.Labour });
            m.built++; m.builtMonth++; S.totalBuilt++; if (m.firstBuilt < 0) m.firstBuilt = S.day; m.lastBuilt = S.day; if (m.log.Count == 0 || m.log[m.log.Count - 1].month != Month) m.log.Add(new MonthCount { month = Month }); m.log[m.log.Count - 1].count++; Book.built++; var line = Line.LineById(u.Line); if (line != null) { line.Built++; line.BuiltMonth++; }
            if (m.launched < 0) Launch(m);
        }

        void Launch(CarModel m)
        {
            m.launched = S.day; if (Model(m.parent) is CarModel old && m.generation > old.generation && S.totalBuilt > 1) { Publish("launch", $"A new {old.name}: the {m.name}", $"{S.company} has renewed its {old.name} after {old.sold:N0} cars. {Praise(Rate(m))} The price is ${m.price:N0}, against ${old.price:N0} for its forerunner.", m, true); return; } bool first = S.totalBuilt == 1; var r = Rate(m);
            foreach (var o in S.outlets) if (o.maker == 0) Know(o.city, 0, first ? 0.10f : 0.03f);
            if (first) Publish("launch", $"New motor car from {S.company}", $"{S.founder} has driven the first {m.name} out of a rented garage. The makers claim {r.Mph} miles an hour and ask ${m.price:N0}. This newspaper wishes them dry roads.", m, true);
            else Publish("launch", $"{S.company} shows the {m.name}", $"{Praise(r)} The price is ${m.price:N0}.", m, S.day - S.lastMajorNews > 25);
        }

        // ================================================================ news

        public void Publish(string kind, string headline, string body, CarModel m, bool major)
        {
            var n = new NewsItem { day = S.day, kind = kind, headline = headline, body = body, major = major, hasCar = m != null, car = m?.design.Clone() ?? new VehicleDefinition(), caption = m == null ? "" : $"The {m.name}, by {Maker(m)}" };
            if (major) S.lastMajorNews = S.day;
            var offers = Offers(); offers.Sort((a, b) => a.price.CompareTo(b.price)); foreach (var o in offers) if (n.extra.Length < 260) n.extra += $"{o.name}, {Maker(o)}\t${o.price:N0}\n";
            S.news.Add(n); if (S.news.Count > 400) S.news.RemoveAt(0);
            Published?.Invoke(n);
        }
        static string Praise(Ratings r)
        {
            float best = Math.Max(Math.Max(r.Performance, r.Reliability - 0.1f), Math.Max(r.Comfort, Math.Max(r.Finish + 0.1f, r.Room - 0.1f)));
            string good = best == r.Performance ? "It is quick" : best == r.Comfort ? "It rides like a drawing room" : best == r.Room - 0.1f ? "It carries the whole family" : best == r.Reliability - 0.1f ? "It is soundly engineered" : "The finish is splendid";
            string bad = r.Reliability < 0.55f ? "our correspondent carried spare parts" : r.Comfort < 0.25f ? "a thick coat is advised" : r.Performance < 0.2f ? "hills call for patience" : r.Finish < 0.2f ? "nobody will call it handsome" : r.Room < 0.35f ? "there is room for two and no more" : "we found little to complain of";
            return $"{good}, though {bad}.".Replace("though we found", "and we found");
        }
    }
}
