using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// Engines of the company's own: families that are developed, tested and improved, and the engine works that makes
    /// them. A finished engine lies in the stores like any bought part, so a line without engines stops like any other.
    /// </summary>
    public partial class CompanySim
    {
        public const string OwnPrefix = "own"; public const int EngineStages = 4, MaxStageLevel = 5;
        public static readonly string[] StageNames = { "Foundry", "Machine shop", "Engine assembly", "Test bench" };
        public static readonly float[] Sizes = { 0.8f, 0.9f, 1, 1.12f, 1.25f }; public static readonly string[] Tunes = { "Economical", "Balanced", "Powerful" }, Makes = { "Plain", "Sound", "Fine" };
        static readonly float[] StageWork = { 3f, 4.6f, 3.4f, 1.6f }, StageCost = { 1500, 2100, 900, 700 }, TuneHp = { 0.86f, 1, 1.18f }, TuneThrift = { 1.14f, 1, 0.88f }, TuneRel = { 0.03f, 0, -0.05f }, MakeRel = { -0.06f, 0, 0.05f }, MakeCost = { 0.84f, 1, 1.28f }, MakeWork = { 0.9f, 1, 1.25f };

        public OwnEngine Engine(int id) { foreach (var e in S.engines) if (e.id == id) return e; return null; }
        /// <summary>The component a design uses in one of the nine visible groups. An engine of the company's own replaces the bought one of the same shape.</summary>
        public static string PartId(VehicleDefinition v, int slot) => slot == (int)Slot.Engine && v.engine != 0 ? OwnPrefix + v.engine : v.modules[slot];
        public static string EngineKey(int id) => OwnPrefix + id + ":1";
        /// <summary>The own engine behind a stock key, or null.</summary>
        public OwnEngine EngineOf(string key) { if (!key.StartsWith(OwnPrefix)) return null; int i = key.IndexOf(':'); return Engine(int.Parse(i < 0 ? key.Substring(3) : key.Substring(3, i - 3))); }

        /// <summary>Works out what a drawing will become. A first version lags a little behind what the trade offers; later versions overtake it.</summary>
        public void Figure(OwnEngine e)
        {
            var b = components[e.shape]; float year = Math.Max(1906, TechFor(e.shape)?.year ?? 1904), know = 1 + Math.Min(0.34f, 0.013f * Math.Max(0, YearNow - year - 1)), s = e.size; int v = Math.Min(e.version, 6) - 1;
            e.hp = (float)Math.Round(b.hp * Math.Pow(s, 0.95) * TuneHp[e.tune] * know * (0.94f + 0.045f * v)); e.litres = (float)Math.Round(b.hp / (4.5 + 0.55 * Math.Max(0, year - 1906)) * s, 1); e.weight = b.weight * (0.45f + 0.55f * s); e.thrift = b.thrift * TuneThrift[e.tune] * (float)Math.Pow(s, -0.35) * (1 + 0.03f * v) * (float)Math.Sqrt(know);
            e.reliability = Math.Min(0.95f, b.reliability - 0.04f + TuneRel[e.tune] + MakeRel[e.make] + 0.02f * v + Data.tests[e.test].reliability * 0.7f); e.cost = (int)Math.Round(b.cost * 0.5f * (0.5f + 0.5f * s) * MakeCost[e.make] * (e.tune == 2 ? 1.06f : 1) * (1 - 0.03f * v)); e.work = b.work * (0.6f + 0.4f * s) * MakeWork[e.make] * (1 - 0.03f * v); e.comfort = b.comfort + 0.012f * v; e.finish = b.finish;
        }
        /// <summary>Makes the finished engines known as parts.</summary>
        void SyncEngines()
        {
            var old = new List<string>(); foreach (var k in components.Keys) if (k.StartsWith(OwnPrefix)) old.Add(k); foreach (var k in old) components.Remove(k);
            foreach (var e in S.engines) components[OwnPrefix + e.id] = new ComponentDef { id = OwnPrefix + e.id, name = e.Title, tip = "", cost = e.cost, weight = e.weight, work = components[e.shape].work, hp = e.hp, reliability = e.reliability, comfort = e.comfort, finish = e.finish, thrift = e.thrift, gear = 1 };
        }
        /// <summary>Material for one engine made here, or the price a contractor asks for making it to our drawings.</summary>
        public float EnginePrice(OwnEngine e, bool contract) => e.cost * S.supplier * Home.parts * partsAt[Index(home)] * Maturity(e.shape) * (contract ? 2.15f : 1);

        // ---------------------------------------------------------------- development

        public List<ModuleDef> EngineShapes() { var l = new List<ModuleDef>(); foreach (var m in Catalog.InSlot(Slot.Engine)) if (Access(m.id) == PartAccess.Available) l.Add(m); return l; }
        public OwnEngine Draft(string shape, OwnEngine parent = null) { var e = parent == null ? new OwnEngine { shape = shape, test = 1, name = $"{S.company.Split(' ')[0]} {(char)('A' + S.engines.FindAll(x => x.parent == 0).Count % 26)}" } : new OwnEngine { shape = parent.shape, parent = parent.id, version = parent.version + 1, size = parent.size, tune = parent.tune, make = parent.make, test = 1, name = parent.name }; Figure(e); return e; }
        public double EngineCost(OwnEngine e) => Math.Round((240 + components[e.shape].cost * 5) * developNow * (e.parent != 0 ? 0.42 : 1) * (0.8 + 0.25 * e.test) / 10) * 10;
        public float EngineDays(OwnEngine e) => (22 + 22 * components[e.shape].work) * (e.parent != 0 ? 0.55f : 1) * (e.test == 0 ? 0.7f : e.test == 1 ? 1 : 1.5f);
        public OwnEngine Developing => S.engines.Find(e => e.status == EngineStatus.Developing);
        /// <summary>Days of engine development done in a day. Engineers divide their time when research is going on as well.</summary>
        public float EngineSpeed { get { float v = 0; foreach (var w in S.workers) if (w.engineer) v += 0.5f + 0.4f * w.skill; if (v > 0 && FounderInOffice) v += 0.4f; return v * (S.project != "" ? 0.55f : 1); } }

        public string DevelopEngine(OwnEngine e)
        {
            if (string.IsNullOrWhiteSpace(e.name)) return "Give the engine a name first"; if (Developing != null) return $"The {Developing.Title} is still on the drawing board"; if (Engineers == 0) return "An engineer is needed to design an engine"; if (Access(e.shape) != PartAccess.Available) return $"Must be developed first: {TechFor(e.shape).name}"; if (S.engines.Exists(x => x.parent == 0 && e.parent == 0 && string.Equals(x.name, e.name, StringComparison.OrdinalIgnoreCase))) return $"There is already an engine called {e.name}";
            Figure(e); double cost = EngineCost(e); if (S.cash < cost) return $"Development costs ${cost:N0}"; S.cash -= cost; Book.cashDevelopment -= cost; e.id = S.nextId++; e.status = EngineStatus.Developing; e.devTotal = e.devLeft = EngineDays(e); e.source = S.shop.Count > 0 ? 0 : 1; S.engines.Add(e); return null;
        }
        void EngineDay()
        {
            var e = Developing; if (e == null || (e.devLeft -= EngineSpeed) > 0) return; e.devLeft = 0; e.status = EngineStatus.Ready; e.since = S.day; SyncEngines();
            Send("engine", "", "The drawing office", $"The {e.Title} runs", $"It gave {e.hp:0} hp on the test bench. " + (S.shop.Count > 0 ? "Our own works can make it, or a contractor builds it to our drawings." : "A contractor will build it to our drawings. Making it ourselves would cost less for each engine, but needs an engine works.") + " A new model, or a new generation of an old one, can use it.", "Engines", false, true);
            Publish("engine", $"{S.company} builds an engine of its own", $"The {e.Title} has completed its trials with {e.hp:0} horse-power. " + (e.version > 1 ? "Those who know the earlier version speak of a clear step forward." : "Few makers of this size design their own motive power."), null, e.version == 1 && S.day - S.lastMajorNews > 15);
        }
        public string RetireEngine(OwnEngine e) { foreach (var m in Own) if (m.design.engine == e.id) return $"The {m.name} still uses it"; if (InShop(e.id) > 0) return "Some are still being made"; e.status = EngineStatus.Retired; return null; }

        // ---------------------------------------------------------------- the engine works

        public double ShopCost => Math.Round(6400 * priceNow / 50) * 50; public double StagePrice(int k) => Math.Round(StageCost[k] * (0.8 + 0.2 * S.shop[k].level) * priceNow / 10) * 10;
        public string ShopProblem => S.shop.Count > 0 ? "There is already an engine works" : S.hall < 2 ? "The premises are too small. An engine works needs at least a works hall" : S.cash < ShopCost ? $"An engine works costs ${ShopCost:N0}" : null;
        public string BuildShop() { var p = ShopProblem; if (p != null) return p; double cost = ShopCost, sum = 0; foreach (float c in StageCost) sum += c; S.cash -= cost; Book.cashEquipment -= cost; for (int k = 0; k < EngineStages; k++) S.shop.Add(new EngineStage { level = 1, value = (float)(cost * StageCost[k] / sum), install = 12 }); foreach (var e in S.engines) if (e.status == EngineStatus.Ready) e.source = 0; Publish("company", $"{S.company} to cast its own engines", "Moulders and machinists are being engaged for a new engine works beside the main hall. The firm wants to depend less on its suppliers.", null, false); return null; }
        public string EnlargeStage(int k) { var s = S.shop[k]; if (s.level >= MaxStageLevel) return "There is no room for more"; double cost = StagePrice(k); if (S.cash < cost) return $"Another place costs ${cost:N0}"; S.cash -= cost; Book.cashEquipment -= cost; s.value += (float)cost; s.level++; return null; }
        public List<Worker> StageCrew(int k) => S.workers.FindAll(w => w.station == -1 - k);
        public string AssignStage(Worker w, int k) { if (InOffice(w)) return $"{w.name} works in the offices"; if (S.shop.Count == 0) return "There is no engine works"; if (StageCrew(k).Count >= S.shop[k].level * 2) return "No more than two people fit at one place"; w.station = -1 - k; if (w.founder) S.founderResearch = false; RefreshCrew(); return null; }
        /// <summary>Where somebody works, in words.</summary>
        public string PlaceOf(Worker w) { if (InOffice(w)) return Dept(RoleOf(w))?.name ?? "Office"; if (w.station < 0) return StageNames[-1 - w.station]; foreach (var s in Line.Stations) if (s.Id == w.station) return s.Def.name; return w.founder ? S.founderResearch ? "Drawing board" : "Office" : ""; }
        public int InShop(int engine) { int n = 0; foreach (var u in S.shopUnits) if (u.engine == engine) n++; return n; }
        /// <summary>Engines that should lie ready: what the models keep in stock, but at least the number set by hand.</summary>
        public int EngineWant(OwnEngine e) { int n = 0; foreach (var m in S.models) if (m.maker == 0 && m.status == ModelStatus.Ready && m.design.engine == e.id && Builds(m)) n += Math.Max(1, m.keepParts); return Math.Max(n, e.keep); }
        float StageRate(int k) { float r = 0; foreach (var w in StageCrew(k)) r += SkillSpeed(w.skill); return r * PlannerSpeed * Method(t => t.speed < 1.3f && t.ops.Length > 0 && Array.IndexOf(t.ops, "power") >= 0 ? t.speed : 1); }
        /// <summary>Engines the works can make in a month with its present people, and the stage that limits it.</summary>
        public float ShopCapacity(OwnEngine e, out int slowest)
        {
            slowest = 0; if (S.shop.Count == 0) return 0; float best = float.MaxValue; for (int k = 0; k < EngineStages; k++) { float c = Math.Min(StageRate(k), S.shop[k].level * 2.2f) * MonthDays * DaySeconds / (StageWork[k] * (e?.work ?? 1)); if (c < best) { best = c; slowest = k; } } return best;
        }
        /// <summary>Why the works makes nothing now, or null.</summary>
        public string ShopTrouble()
        {
            if (S.shop.Count == 0) return null; for (int k = 0; k < EngineStages; k++) if (S.shop[k].install > 0) return $"The {StageNames[k].ToLowerInvariant()} is still being installed: {S.shop[k].install:0} days"; if (!S.engines.Exists(e => e.status == EngineStatus.Ready && e.source != 1)) return "No engine is ordered from our own works"; for (int k = 0; k < EngineStages; k++) if (StageCrew(k).Count == 0) return $"Nobody works in the {StageNames[k].ToLowerInvariant()}"; if (S.shopUnits.Count == 0 && NextEngine() == null) return "Enough engines lie in the stores"; return S.shopUnits.Count == 0 ? "There is no money for material" : null;
        }
        OwnEngine NextEngine() { OwnEngine best = null; int most = 0; foreach (var e in S.engines) { if (e.status != EngineStatus.Ready || e.source == 1) continue; int need = EngineWant(e) - InStock(EngineKey(e.id)) - InShop(e.id); if (need > most) { most = need; best = e; } } return best; }

        void TickShop()
        {
            if (S.shop.Count == 0) return; float day = 1f / Data.ticksPerDay; for (int k = 0; k < EngineStages; k++) if (S.shop[k].install > 0) S.shop[k].install = Math.Max(0, S.shop[k].install - day);
            for (int k = EngineStages - 1; k >= 0; k--)
            {
                var stage = S.shop[k]; if (stage.install > 0) continue; int busy = 0; foreach (var u in S.shopUnits) if (u.stage == k && !u.done) busy++;
                if (busy < stage.level && shopCrew[k] > 0)
                {
                    if (k == 0) { if (S.tick % 10 == 0) { var e = NextEngine(); if (e != null) { double cost = EnginePrice(e, false) * PurchaseFactor(1); if (S.cash > cost) { S.cash -= cost; Book.cashParts -= cost; S.shopUnits.Add(new EngineUnit { engine = e.id, cost = (float)cost }); busy++; } } } }
                    else { var next = S.shopUnits.Find(u => u.stage == k - 1 && u.done); if (next != null) { next.stage = k; next.done = false; next.progress = 0; busy++; } }
                }
                if (busy == 0) continue; float rate = Math.Min(2.2f, shopRate[k] / busy) * FactorySim.Step;
                for (int i = S.shopUnits.Count - 1; i >= 0; i--)
                {
                    var u = S.shopUnits[i]; if (u.stage != k || u.done) continue; var e = Engine(u.engine); u.progress += rate / (StageWork[k] * e.work); if (u.progress < 1) continue; float skill = shopSkill[k];
                    if (k < 3) { if (Rnd() < 0.09f * (1.8f - 1.3f * skill) * MethodFaults * CareOf(-1 - k) * (e.make == 0 ? 1.3f : 1)) u.fault = k + 1; u.progress = 1; u.done = S.shopUnits.FindAll(x => x.stage == k && x.done).Count < 4; if (!u.done) u.progress = 0.98f; continue; }
                    if (u.fault != 0 && Rnd() < 0.6f + 0.35f * skill) { u.fault = 0; u.stage = 2; u.done = false; u.progress = 0.4f; continue; } // the bench finds it, assembly puts it right
                    var p = Stock(EngineKey(e.id), true); p.count++; p.value += u.cost; e.made++; e.madeMonth++; if (u.fault != 0) e.bad.Add(u.fault); S.shopUnits.RemoveAt(i);
                }
            }
        }
        readonly int[] shopCrew = new int[EngineStages]; readonly float[] shopRate = new float[EngineStages], shopSkill = new float[EngineStages];
        void RefreshShop() { if (S.shop.Count > 0) for (int k = 0; k < EngineStages; k++) { var c = StageCrew(k); shopCrew[k] = c.Count; shopRate[k] = StageRate(k); float s = 0; foreach (var w in c) s += w.skill / c.Count; shopSkill[k] = s; } }
        /// <summary>One engine leaves the stores. It may be one of the faulty ones the test bench let through.</summary>
        void TakeEngine(string key, Unit u) { var e = EngineOf(key); if (e == null || e.bad.Count == 0) return; if (Rnd() * (InStock(key) + 1) < e.bad.Count) { u.Faults.Add(6 + (e.bad[0] << 4)); e.bad.RemoveAt(0); } }
    }
}
