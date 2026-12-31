using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// What goes wrong with cars after they are sold, and why. Every fault has a source: a weakness of the design, a poor
    /// part, or something left undone at a station. Customers only report what broke; an investigation finds the reason.
    /// </summary>
    public partial class CompanySim
    {
        public enum Cause { Wear, Parts, Design, Work, Missed }
        public static readonly string[] Areas = { "Frame, springs and brakes", "Coachwork", "Engine and gearbox", "Wheels and tyres", "Paint, lamps and radiator" };
        public static readonly string[] CauseNames = { "Ordinary wear", "Cheap parts", "Weak design", "Careless work, not inspected", "Careless work, missed by the inspector" };
        /// <summary>Danger of a failure by part: 0 a nuisance, 1 can strand or frighten people, 2 can hurt them. Nine visible groups, then springs, brakes, gearbox, electrics.</summary>
        static readonly int[] Danger = { 2, 0, 0, 0, 1, 0, 0, 0, 2, 2, 2, 1, 1 }, AreaOf = { 0, 1, 1, 1, 2, 4, 4, 4, 3, 0, 0, 2, 2 }, FlawSlots = { 0, 2, 4, 8, 9, 10, 11, 12 };

        public static string FlawName(int slot) => slot < 9 ? SlotName((Slot)slot) : slot == 9 ? "springs" : slot == 10 ? "brakes" : slot == 11 ? "gearbox" : "electrical system";
        public string FlawKey(CarModel m, int slot) => slot < 9 ? PartKey(m.design, m.grades, slot) : Fitting(m.design, slot - 9) + ":" + m.grades[FitGrade[slot - 9]];
        public static bool Cured(Flaw f, int made) => f.cured >= 0 && made >= f.cured;
        /// <summary>Weaknesses that still go into every new car, as far as the company knows them.</summary>
        public List<Flaw> KnownFlaws(CarModel m) => m.flaws.FindAll(f => f.known);

        /// <summary>How likely a design is to hide a weakness in one part: new ideas, hard use, cheap parts and short trials make it likelier; a part proved in an earlier car makes it unlikely.</summary>
        float FlawRisk(CarModel m, int slot, Ratings raw)
        {
            string key = FlawKey(m, slot); float year = EngineOf(key) is OwnEngine own ? own.version == 1 ? YearNow : YearNow - 5 : TechFor(key.Substring(0, key.IndexOf(':')))?.year ?? 1900, p = 0.085f * (m.test == 0 ? 2.1f : m.test == 1 ? 1 : 0.4f) * (0.55f + 1.25f * (float)Math.Exp(-Math.Max(0, YearNow - year) / 3.5)); char g = key[key.Length - 1]; p *= g == '0' ? 1.5f : g == '2' ? 0.8f : 1;
            if (slot == 0 || slot == 4) p *= 1 + 2.5f * Math.Max(0, raw.Stress - 0.9f); if (slot == 10) p *= Math.Max(0.7f, raw.Mph / 45f); foreach (var o in S.models) if (o != m && o.maker == m.maker && o.sold >= 25 && FlawKey(o, slot) == key && !o.flaws.Exists(f => f.slot == slot && f.cured < 0)) return p * 0.2f; return p;
        }
        /// <summary>Chance that a design under consideration hides at least one weakness, for the design office.</summary>
        public float FlawChance(VehicleDefinition v, int[] grades, int test) { var m = new CarModel { design = v, grades = grades, test = test }; var raw = Raw(v, grades, test); float none = 1; foreach (int s in FlawSlots) none *= 1 - Math.Min(0.8f, FlawRisk(m, s, raw)); return 1 - none; }
        void HideFlaws(CarModel m)
        {
            var raw = Raw(m.design, m.grades, m.test); foreach (int slot in FlawSlots)
            {
                string key = FlawKey(m, slot); Flaw old = null; foreach (var o in S.models) if (o != m && o.maker == m.maker && FlawKey(o, slot) == key) { var f = o.flaws.Find(x => x.slot == slot); if (f != null && f.cured < 0) old = f; }
                if (old != null) { m.flaws.Add(new Flaw { slot = slot, chance = old.chance, known = old.known }); continue; } // the same part brings the same trouble
                if (Rnd() < FlawRisk(m, slot, raw)) m.flaws.Add(new Flaw { slot = slot, chance = 0.07f + 0.27f * Rnd() });
            }
        }

        // ================================================================ after the sale

        /// <summary>Settles at the time of sale what will go wrong later. The owner feels it in weeks or years.</summary>
        int Fate(CarModel m, StockCar car, Ratings r)
        {
            int made = car?.day ?? S.day, claims = 0; float trouble = (1 - r.Reliability) * 0.88f;
            while (claims < 3 && Rnd() < trouble) { trouble -= 0.45f; claims++; CauseOf(m, r, out var cause, out int area); S.field.Add(new FieldEvent { day = S.day + 20 + Rnd(260), model = m.id, claim = true, cause = (int)cause, area = area, made = made }); }
            for (int i = 0; i < m.flaws.Count; i++) { var f = m.flaws[i]; if (Cured(f, made)) continue; f.cars++; if (Rnd() < f.chance) { claims++; S.field.Add(new FieldEvent { day = S.day + 25 + Rnd(400), model = m.id, claim = true, cause = (int)Cause.Design, area = AreaOf[f.slot], flaw = i + 1, made = made }); } }
            if (car == null) { if (Rnd() < 0.28f) { claims++; S.field.Add(new FieldEvent { day = S.day + 6 + Rnd(110), model = m.id, claim = true, fault = true, cause = (int)Cause.Work, area = Rnd(5), made = made }); } }
            else { while (car.faults.Count < car.defects) car.faults.Add(0); foreach (int code in car.faults) if (Rnd() < 0.8f) { claims++; int op = code & 15; S.field.Add(new FieldEvent { day = S.day + 6 + Rnd(110), model = m.id, claim = true, fault = true, cause = (int)(car.inspected ? Cause.Missed : Cause.Work), area = op == 6 ? 2 : Math.Min(4, op), station = op == 6 ? -(code >> 4) : code >> 4, made = made }); } }
            return claims;
        }
        void CauseOf(CarModel m, Ratings r, out Cause cause, out int area)
        {
            float parts = 0, strain = Math.Max(0, r.Stress - 1) * 3; int low = -1; for (int g = 0; g < 3; g++) if (m.grades[g] == 0) { parts += 0.7f; if (low < 0 || Rnd() < 0.5f) low = g; } float x = Rnd() * (1 + parts + strain);
            if (x < parts) { cause = Cause.Parts; area = low == 0 ? Rnd() < 0.5f ? 0 : 3 : low == 1 ? 2 : Rnd() < 0.6f ? 1 : 4; } else if (x < parts + strain) { cause = Cause.Design; area = Rnd() < 0.5f ? 0 : 2; } else { cause = Cause.Wear; float a = Rnd(); area = a < 0.38f ? 2 : a < 0.62f ? 0 : a < 0.82f ? 3 : a < 0.92f ? 4 : 1; }
        }

        void Tally(CarModel m, FieldEvent e)
        {
            int month = e.made / MonthDays; var t = S.faults.Find(x => x.model == m.id && x.month == month && x.area == e.area && x.cause == e.cause && x.station == e.station && x.flaw == e.flaw); if (t == null) S.faults.Add(t = new FaultTally { model = m.id, month = month, area = e.area, cause = e.cause, station = e.station, flaw = e.flaw }); t.count++; if (m.studied >= S.day - 60) t.studied = t.count;
            if (S.faults.Count > 900) S.faults.RemoveAll(x => x.month < Month - 60);
        }
        /// <summary>Reported faults of a model, by production month, area and, as far as investigated, reason and station.</summary>
        public List<FaultTally> FaultsOf(CarModel m) => S.faults.FindAll(t => t.model == m.id);
        /// <summary>Faults per hundred cars built in one month, and how many cars that were.</summary>
        public float FaultRate(CarModel m, int month, out int built) { var b = m.log.Find(x => x.month == month); built = b?.count ?? 0; int n = 0; foreach (var t in S.faults) if (t.model == m.id && t.month == month) n += t.count; return built == 0 ? 0 : 100f * n / built; }

        /// <summary>A fault on the road can end in an accident. Dangerous parts, speed and the number of cars decide, not chance alone.</summary>
        void MayHurt(CarModel m, FieldEvent e)
        {
            var f = e.flaw > 0 && e.flaw <= m.flaws.Count ? m.flaws[e.flaw - 1] : null; if (f != null) f.claims++; int danger = f != null ? Danger[f.slot] : e.cause >= (int)Cause.Work && (e.area == 0 || e.area == 3) ? 1 : 0; if (danger == 0) return; int before = 0; foreach (var i in S.incidents) if (i.model == m.id) before++;
            float p = (danger == 2 ? 0.055f : 0.012f) * Math.Max(0.6f, Rate(m).Mph / 42f) / (1 + before * 0.6f + (f?.claims ?? 0) / 10f); if (Rnd() >= p) return; float x = Rnd(); int harm = x < 0.55f ? 0 : x < 0.92f ? 1 : 2; Accident(m, e, f, harm);
        }
        static readonly string[] Roads = { "on a hill outside {0}", "at a crossing near {0}", "on the country road to {0}", "in a street of {0}" };
        void Accident(CarModel m, FieldEvent e, Flaw f, int harm)
        {
            bool own = m.maker == 0, warned = own && f != null && f.known && f.recall < 0; var city = own ? City(S.outlets[0].city) : HomeOf(m.maker); var places = S.outlets.FindAll(o => o.maker == m.maker); if (places.Count > 0) city = City(places[Rnd(places.Count)].city);
            string what = f != null ? FlawName(f.slot) : e.area == 0 ? "steering or brakes" : "wheel", where = string.Format(Roads[Rnd(Roads.Length)], city.name); var i = new Incident { day = S.day, model = m.id, area = e.area, flaw = e.flaw, harm = harm, warned = warned, city = city.id, part = what }; S.incidents.Add(i); while (S.incidents.Count > 200) S.incidents.RemoveAt(0);
            double cost = Math.Round((harm == 0 ? 90 : harm == 1 ? 520 : 1900) * priceNow * (Year >= 1916 ? 1.5 : 1) * (warned ? 2 : 1)); i.cost = cost; float hit = (harm == 0 ? 0.8f : harm == 1 ? 2.6f : 5.5f) * (warned ? 1.8f : 1) / (1 + Math.Max(0, m.sold - 300) / 1500f); m.record = Math.Max(0.05f, m.record - 0.012f * hit);
            string outcome = harm == 0 ? "Nobody was seriously hurt." : harm == 1 ? "People were injured and taken to hospital." : "One person lost their life.", blame = warned ? $" It has become known that the makers were aware of a weakness in the {what}." : " The cause is being looked into.";
            if (!own) { var c = S.rivals[m.maker - 1]; c.cash -= cost; c.profitMonth -= cost; c.reputation = Math.Max(0, c.reputation - hit); if (harm > 0 && !S.news.Exists(x => x.kind == "accident" && S.day - x.day < 150)) Publish("accident", $"Accident with a {m.name}", $"A {m.name} left the road {where}. Witnesses speak of a failure of the {what}. {outcome}{blame}", m, false); return; }
            S.cash -= cost; Book.cashWarranty -= cost; m.warranty += cost; S.reputation = Math.Max(0, S.reputation - hit); Publish("accident", harm == 2 ? $"Fatal accident with a {m.name}" : $"Accident with a {m.name}", $"A {m.name} left the road {where}. Witnesses speak of a failure of the {what}. {outcome}{blame}", m, harm > 0);
            Send("accident", "", "The bookkeeper", $"An accident with a {m.name}", $"{outcome} It happened {where}; the {what} is said to have failed. We have paid ${cost:N0} to those concerned. " + (f != null && f.known ? "We knew about this weakness. The cars on the road should be called back." : "We should find out whether other cars are affected."), "Quality", true, true);
        }

        // ================================================================ finding out and putting right

        public Inquiry InquiryOf(CarModel m) => S.inquiries.Find(q => q.model == m.id);
        public double InquiryCost(CarModel m) => Math.Round((45 + PartsCost(m) / priceNow * 0.35) * priceNow / 5) * 5;
        public float InquirySpeed { get { float v = FounderInOffice ? 1.2f : 0.5f; foreach (var w in S.workers) if (w.engineer) v += 0.4f + 0.3f * w.skill; return v / Math.Max(1, S.inquiries.Count); } }
        public string Investigate(CarModel m) { if (InquiryOf(m) != null) return "Already being investigated"; if (m.sold == 0) return "No car of this model is on the road yet"; double cost = InquiryCost(m); if (S.cash < cost) return $"An investigation costs ${cost:N0}"; S.cash -= cost; Book.cashDevelopment -= cost; S.inquiries.Add(new Inquiry { model = m.id, left = 14 }); return null; }
        void InquiryDay()
        {
            float speed = InquirySpeed; for (int i = S.inquiries.Count - 1; i >= 0; i--)
            {
                var q = S.inquiries[i]; if ((q.left -= speed) > 0) continue; S.inquiries.RemoveAt(i); var m = Model(q.model); if (m == null) continue; m.studied = S.day; int n = 0; var by = new int[5]; foreach (var t in FaultsOf(m)) { t.studied = t.count; n += t.count; by[t.cause] += t.count; } var found = new List<string>();
                foreach (var f in m.flaws) if (!f.known && f.cured < 0 && (f.claims > 0 || Rnd() < 0.45f + 0.1f * Engineers)) { f.known = true; found.Add(FlawName(f.slot)); }
                int top = 0; for (int k = 1; k < 5; k++) if (by[k] > by[top]) top = k; var station = WorstStation(m, out int bad);
                string body = found.Count > 0 ? $"We found a weakness in the design: the {string.Join(" and the ", found)}. Every car built so far may be affected. The part can be changed for new cars, and cars on the road can be called back." : m.flaws.Exists(f => f.known && f.cured < 0) ? "The known weakness is still there. We found no other." : "We found no weakness in the design."; if (n > 0) body += $" Most repairs so far: {CauseNames[top].ToLowerInvariant()} ({by[top]} of {n})."; if (station != null && bad > 2) body += $" Most careless work comes from the {station}.";
                Send("inquiry", "", "The drawing office", $"Report on the {m.name}", body, "Quality", found.Count > 0, true);
            }
        }
        /// <summary>The station whose work has caused most repairs of a model during the last year, as far as investigated.</summary>
        public string WorstStation(CarModel m, out int count)
        {
            var n = new Dictionary<int, int>(); foreach (var t in S.faults) if (t.model == m.id && t.cause >= (int)Cause.Work && t.studied > 0 && t.month > Month - 14 && t.station != 0) { n.TryGetValue(t.station, out int k); n[t.station] = k + t.studied; } int best = 0; count = 0; foreach (var k in n) if (k.Value > count) { count = k.Value; best = k.Key; } return best == 0 ? null : StationName(best);
        }
        public string StationName(int id) { if (id < 0) return StageNames[Math.Min(3, -1 - id)].ToLowerInvariant(); foreach (var s in Line.Stations) if (s.Id == id) return s.Def.name.ToLowerInvariant() + (s.Line != null && Line.Lines.Count > 1 ? $" of {s.Line.Name}" : ""); return "a station that no longer exists"; }

        /// <summary>Changing a weak part for all cars from now on. Other models with the same part gain as well.</summary>
        public double CureCost(CarModel m, Flaw f) => Math.Round((40 + PartPrice(FlawKey(m, f.slot)) / priceNow * 1.1) * Math.Sqrt(developNow) * priceNow / 5) * 5; public const int CureDays = 12;
        public string Cure(CarModel m, Flaw f)
        {
            if (f.cured >= 0) return "Already changed"; double cost = CureCost(m, f); if (S.cash < cost) return $"The new drawings and tools cost ${cost:N0}"; S.cash -= cost; Book.cashDevelopment -= cost; string key = FlawKey(m, f.slot);
            foreach (var o in S.models) if (o.maker == 0 && FlawKey(o, f.slot) == key) foreach (var x in o.flaws) if (x.slot == f.slot && x.cured < 0) { x.cured = S.day + CureDays; x.known = true; } return null;
        }
        /// <summary>Cars on the road that still have the weak part.</summary>
        public double RecallCost(CarModel m, Flaw f) => Math.Round(f.cars * (4 * priceNow + PartPrice(FlawKey(m, f.slot)) * 0.5));
        public string Recall(CarModel m, Flaw f)
        {
            if (f.recall >= 0) return "These cars have already been called back"; if (f.cured < 0) return "The part has to be changed for new cars first"; if (S.day < f.cured) return $"The new part is ready in {f.cured - S.day} days"; double cost = RecallCost(m, f); if (S.cash < cost) return $"Repairing {f.cars} cars costs ${cost:N0}";
            S.cash -= cost; Book.cashWarranty -= cost; m.warranty += cost; f.recall = S.day; m.scandal = false; m.recentClaims /= 2; int at = m.flaws.IndexOf(f) + 1; for (int i = S.field.Count - 1; i >= 0; i--) if (S.field[i].model == m.id && S.field[i].flaw == at && Rnd() < 0.92f) S.field.RemoveAt(i); m.record = Math.Min(0.92f, m.record + 0.09f); S.reputation = Math.Min(100, S.reputation + 3);
            Publish("recall", $"{S.company} calls back the {m.name}", $"{f.cars} owners are asked to bring their cars to the nearest agent, where the {FlawName(f.slot)} will be replaced without charge. {(S.incidents.Exists(x => x.model == m.id) ? "The step follows recent accidents." : "The makers say they prefer to act before harm is done.")}", m, f.cars > 60); return null;
        }
        /// <summary>Stops building and selling a model until further notice.</summary>
        public void Hold(CarModel m, bool on) { m.held = on; Line.Recheck(); }

        // ---------------------------------------------------------------- better work at one station

        public float CareOf(int station) { foreach (var c in S.care) if (c.station == station && c.until > S.day) return 0.5f; return 1; }
        public int CareLeft(int station) { foreach (var c in S.care) if (c.station == station) return Math.Max(0, c.until - S.day); return 0; }
        public double CareCost => Math.Round(70 * priceNow * Math.Sqrt(developNow) / 5) * 5;
        /// <summary>New jigs, gauges and instruction for one station: half the faults for a year, after two days of standing still.</summary>
        public string CorrectProcess(int station) { double cost = CareCost; if (CareLeft(station) > 0) return "This was done less than a year ago"; if (S.cash < cost) return $"Gauges and instruction cost ${cost:N0}"; S.cash -= cost; Book.cashDevelopment -= cost; S.care.RemoveAll(c => c.station == station); S.care.Add(new CareState { station = station, until = S.day + 360 }); foreach (var s in Line.Stations) if (s.Id == station) s.Install = Math.Max(s.Install, 2); foreach (var w in S.workers) if (w.station == station && !w.founder) w.skill += (1 - w.skill) * 0.15f; RefreshCrew(); Line.Recheck(); return null; }

        /// <summary>Rivals find and mend their own weaknesses, sooner when they build with care.</summary>
        void RivalQuality(int i) { foreach (var m in S.models) if (m.maker == i + 1) foreach (var f in m.flaws) if (f.cured < 0 && f.claims >= 5 && Rnd() < (Data.rivals[S.rivals[i].def].lean == 0 ? 0.12f : 0.25f)) { f.cured = S.day; f.known = true; double cost = f.cars * 4 * priceNow; S.rivals[i].cash -= cost; S.rivals[i].profitMonth -= cost; if (f.cars > 80 && Danger[f.slot] == 2) { f.recall = S.day; Publish("recall", $"{Maker(m)} calls back the {m.name}", $"Owners are asked to have the {FlawName(f.slot)} of their cars examined. The makers bear the cost.", m, false); } } }
    }
}
