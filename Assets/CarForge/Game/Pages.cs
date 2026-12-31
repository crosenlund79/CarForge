using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    // ================================================================ company overview

    public class CompanyPage : PageView
    {
        public CompanyPage(GameApp app) : base(app, "Company") { }

        List<(string icon, string text, Page page, bool bad)> Attention()
        {
            var l = new List<(string, string, Page, bool)>(); var own = Sim.Own; int due = Sim.WageBill + Sim.Rent;
            if (S.cash < 0) l.Add(("money", $"Overdrawn for {S.overdraftDays} days. The bank closes the company after {CompanySim.Overtime}. Borrow, sell stock or cut costs", Page.Finance, true));
            else if (S.cash < due) l.Add(("money", $"Wages and rent of {Gui.Money(due)} are due at the end of the month", Page.Finance, false));
            var seen = new HashSet<string>();
            foreach (var n in Sim.Line.Lines) { if (n.Paused) continue; if (!n.Sound) l.Add(("unplug", $"{n.Name}: {n.Issues[0].Text}", Page.Factory, true)); else if (n.Model == 0 && own.Exists(m => m.status == ModelStatus.Ready)) l.Add(("factory", $"{n.Name} has no model to build", Page.Factory, true)); }
            foreach (var s in Sim.Line.Stations)
            {
                if (s.Line != null && s.Line.Paused) continue; if (s.Status == StationStatus.NoWorker) l.Add(("worker", $"Nobody works in the {s.Def.name.ToLowerInvariant()}", Page.People, true));
                if (s.Status == StationStatus.NoParts && seen.Add("parts")) l.Add(("crate", App.Floor.Explain(s), Page.Supplies, true));
            }
            foreach (var m in own)
            {
                int stock = Sim.OwnStock(m); if (m.status == ModelStatus.Ready && !Sim.Builds(m) && stock == 0) l.Add(("factory", $"No line builds the {m.name}", Page.Factory, false));
                if (m.scandal) l.Add(("alert", $"The newspapers write about breakdowns of the {m.name}. A repair campaign would restore trust", Page.Market, true));
                if (m.missedMonth > 0 && stock == 0) l.Add(("wait", $"{m.missedMonth} buyers wanted a {m.name} this month and found none", Page.Supplies, false));
                if (m.launched >= 0 && stock >= 3 && m.soldLast + m.soldMonth == 0 && S.day - m.launched > 30) l.Add(("tag", $"The {m.name} is not selling: {stock} cars tie up {Gui.Money(stock * Sim.PartsCost(m))}", Page.Market, false));
            }
            if (own.Count == 0) l.Add(("design", "No model is released", Page.Design, false));
            return l;
        }

        protected override string Key()
        {
            string k = S.books.Count + "|" + S.workers.Count + "|" + Sim.Founder.station + "|" + S.hall; foreach (var m in Sim.Own) k += $"|{m.id}{m.status}{m.price}"; foreach (var a in Attention()) k += "|" + a.icon + a.text; return k;
        }

        protected override void Build()
        {
            var c = Card(0, 0, 500, 330, S.company); float y = 48;
            void Row(string icon, string label, Func<string> v, string tip) { Ui.Picture(c, Icons.Get(icon)).Pin(0, 1, 18, -y, 28, 28); Text(c, 56, y, 250, 28, label, 17, TextAnchor.MiddleLeft, Ui.Dim); var t = Live(c, 280, y, 200, 28, v, 19, TextAnchor.MiddleRight); Hover(t, () => tip); y += 38; }
            Row("money", "Cash", () => Gui.Money(S.cash), "Money available for parts, people and equipment"); Row("market", "Profit this month", () => Gui.Signed(Sim.CurrentBook().Profit), "Sales less the parts in the cars sold, wages, rent, repairs and wear. Money put into stock or equipment is not lost, so profit and cash differ");
            Row("bank", "Worth of the company", () => Gui.Money(Sim.Equity), "Cash, stock, equipment and premises, less loans"); Row("flag", "Cars sold", () => $"{S.totalSold}", "Since the founding"); Row("star", "Reputation", () => $"{S.reputation:0} of 100", "What owners say after living with your cars. Grows slowly, suffers with every repair"); Row("people", "Known to", () => $"{Sim.Aware(Sim.Home, 0) * 100:0} % in {Sim.Home.name}", "Every car on the road advertises the company. The founder can help from the office"); Row("home", "Premises", () => $"{Sim.Hall.name}", $"In {Sim.Home.name}. Rent {Gui.Money(Sim.Rent)} a month. Larger premises are bought in factory planning");

            var f = Card(0, 344, 500, 206, S.founder); bool board = S.founderResearch && Sim.Founder.station == 0, office = Sim.FounderInOffice || board; var bay = Sim.Station(Sim.Founder.station);
            Ui.Picture(f, Icons.Get(office ? "desk" : "worker")).Pin(0, 1, 18, -48, 48, 48); Text(f, 80, 46, 400, 54, board ? "At the drawing board: does a day of research every day. Nobody bargains with suppliers" : office ? "In the office: models develop twice as fast, parts cost 4 % less and the company becomes known sooner" : $"Working in the {bay.Def.name.ToLowerInvariant()} without a wage. The office stands empty", 16);
            if (office) Do(f, 18, 130, 300, "worker", "Back to the shop floor", () => "Works at the first station that has room", () => { Station best = null; foreach (var s in Sim.Line.Stations) if (CompanySim.NeedsCrew(s.Def) && Sim.CrewOf(s).Count < FactorySim.MaxCrew && (best == null || Sim.CrewOf(s).Count < Sim.CrewOf(best).Count)) best = s; if (best != null) Try(Sim.Assign(Sim.Founder, best)); }, 54);
            else Do(f, 18, 130, 300, "desk", "Move to the office", () => "Somebody else must then build the cars", () => { S.founderResearch = false; Try(Sim.Assign(Sim.Founder, null)); }, 54);

            var h = Card(0, 564, 500, 296, "Monthly profit"); FinancePage.ProfitChart(h, 18, 50, 464, 226, Sim, Hover);

            var a = Card(514, 0, 1046, 250, "Needs attention"); var list = Attention(); y = 46;
            if (list.Count == 0) { Ui.Picture(a, Icons.Get("check")).Pin(0, 1, 18, -y, 30, 30); Text(a, 58, y, 900, 30, "Everything is running", 17, TextAnchor.MiddleLeft, Ui.Dim); }
            for (int i = 0; i < list.Count && i < 5; i++) { var n = list[i]; Ui.Picture(a, Icons.Get(n.icon)).Pin(0, 1, 18, -y, 30, 30); Text(a, 58, y, 890, 32, n.text, 16, TextAnchor.MiddleLeft, n.bad ? new Color32(240, 180, 60, 255) : Ui.Ink); Icon(a, 994, y - 2, GameApp.IconOf(n.page), () => "Go there", () => App.Go(n.page), 34); y += 40; }

            var own = Sim.Own; for (int i = 0; i < 6; i++)
            {
                float x = 514 + i % 3 * 353, cy = 264 + i / 3 * 305; if (i >= own.Count) { if (i == own.Count) { var e = Card(x, cy, 340, 291); Do(e, 60, 115, 220, "design", "New model", () => "Open the drawing office", () => App.Go(Page.Design), 60); } continue; }
                var m = own[i]; var k = Card(x, cy, 340, 291); Text(k, 16, 8, 230, 30, m.name, 19); Text(k, 210, 8, 114, 30, Gui.Money(m.price), 19, TextAnchor.MiddleRight); Car(k, 20, 40, 300, 150, m.design, 40);
                if (m.status == ModelStatus.Developing) { Live(k, 16, 200, 308, 28, () => $"In development, {Math.Ceiling(m.devLeft)} days left", 16, TextAnchor.MiddleLeft, Ui.Dim); continue; }
                Live(k, 16, 196, 308, 24, () => $"{Sim.OwnStock(m)} for sale, {Sim.InWork(m)} in work", 16); Live(k, 16, 220, 308, 24, () => $"{m.soldMonth} sold this month, {m.soldLast} last month", 16, TextAnchor.MiddleLeft, Ui.Dim);
                Live(k, 16, 246, 230, 30, () => m.sold == 0 ? "No sales yet" : $"{Gui.Signed((m.revenue - m.partsSold - m.labourSold - m.warranty) / m.sold)} per car", 17); Icon(k, 288, 244, "market", () => "Market and price", () => App.Go(Page.Market), 38); Icon(k, 246, 244, "crate", () => "Supplies and production", () => App.Go(Page.Supplies), 38);
            }
        }
    }

    // ================================================================ supplies and production orders

    public class SuppliesPage : PageView
    {
        public SuppliesPage(GameApp app) : base(app, "Supplies") { }
        int buy = 1; string Lines(CarModel m) { var l = new List<string>(); foreach (var x in Sim.Line.Lines) if (x.Model == m.id || x.Next == m.id) l.Add(x.Name); return l.Count == 0 ? "No line" : string.Join(", ", l); }
        protected override string Key() { string k = buy + "|" + S.pace; foreach (var m in Sim.Own) k += $"|{m.id}{m.status}{Lines(m)}{m.stockLimit},{m.keepParts}"; k += "#"; foreach (var p in S.parts) k += p.key + p.count; return k + S.orders.Count; }

        protected override void Build()
        {
            var top = Card(0, 0, 1560, 76); Text(top, 20, 8, 190, 60, "Pace, all lines", 18);
            for (int i = 0; i < 3; i++) { int k = i; var p = Sim.Data.paces[i]; var b = Do(top, 170 + i * 142, 14, 134, null, p.name, () => $"<b>{p.name}</b>\n{p.tip}\nSpeed {p.speed * 100:0} %, faults {p.faults * 100:0} %", () => { Sim.SetPace(k); Refresh(); }, 48); b.On = i == S.pace; }
            Text(top, 640, 8, 120, 60, "Buy sets of", 18); int[] n = { 1, 2, 5, 10, 25 }; for (int i = 0; i < 5; i++) { int k = n[i]; var b = Do(top, 760 + i * 66, 14, 60, null, k.ToString(), () => $"{k} set{(k > 1 ? "s" : "")} at a time" + (CompanySim.Discount(k) > 0 ? $"\n{CompanySim.Discount(k) * 100:0} % quantity discount" : ""), () => { buy = k; Refresh(); }, 48); b.On = k == buy; }
            var sp = Live(top, 1110, 8, 430, 60, () => $"Parts prices {(S.supplier >= 1 ? "+" : "")}{(S.supplier - 1) * 100:0} % against 1908\n<color=#9ea4b2>{Gui.Money(Sim.PartsValue)} lies in the stores</color>", 16, TextAnchor.MiddleRight); Hover(sp, () => "Suppliers change their prices every month");

            var own = Sim.Own; float y = 90; int rows = 0;
            if (own.Count == 0) { var e = Card(0, y, 1100, 120); Text(e, 24, 20, 700, 80, "Release a model first. Its parts can then be bought here.", 19); Do(e, 800, 32, 250, "design", "Vehicle design", () => "Open the drawing office", () => App.Go(Page.Design), 56); }
            foreach (var m in own)
            {
                if (rows++ > 5) break; var c = Card(0, y, 1100, 122); y += 128; Car(c, 8, 8, 170, 106, m.design, 32); Text(c, 186, 10, 210, 28, m.name, 19);
                if (m.status == ModelStatus.Developing) { Live(c, 186, 42, 400, 28, () => $"In development, {Math.Ceiling(m.devLeft)} days left", 16, TextAnchor.MiddleLeft, Ui.Dim); }
                else Live(c, 186, 40, 230, 72, () => $"{Sim.OwnStock(m)} for sale, {Sim.InWork(m)} in work\n<color=#9ea4b2>{Sim.SetsInStore(m)} set{(Sim.SetsInStore(m) == 1 ? "" : "s")} in store{(Sim.SetsInStore(m, true) > Sim.SetsInStore(m) ? $", {Sim.SetsInStore(m, true) - Sim.SetsInStore(m)} coming" : "")}\n{m.soldLast} sold last month</color>", 16, TextAnchor.UpperLeft);
                bool ready = m.status == ModelStatus.Ready;
                var b = Icon(c, 420, 26, Sim.Builds(m) ? "factory" : "alert", () => Sim.Builds(m) ? $"Built on {Lines(m)}. Click to go there" : "No line builds it. Click to choose one in the factory", () => { App.Go(Page.Factory); var on = Sim.Line.Lines.Find(l => l.Model == m.id) ?? (Sim.Line.Lines.Count > 0 ? Sim.Line.Lines[0] : null); if (on != null) App.Floor.Select(on); }, 50); b.Enabled = ready; Text(c, 396, 78, 98, 36, Lines(m), 13, TextAnchor.UpperCenter, Sim.Builds(m) ? Ui.Dim : new Color32(240, 180, 60, 255));
                void Step(float x, string label, string tip, string value, Action<int> change) { var l = Text(c, x, 10, 170, 26, label, 15, TextAnchor.MiddleCenter, Ui.Dim); Hover(l, () => tip); Icon(c, x, 42, "minus", () => "Less", () => { change(-1); Refresh(); }, 42); Text(c, x + 42, 42, 86, 42, value, 20, TextAnchor.MiddleCenter); Icon(c, x + 128, 42, "plus", () => "More", () => { change(1); Refresh(); }, 42); }
                Step(490, "Build up to", "Work stops when this many cars are built or in work and unsold.\nCars waiting for a buyer tie up money", $"{m.stockLimit} cars", d => m.stockLimit = Mathf.Clamp(m.stockLimit + d, 0, 60));
                Step(680, "Keep in store", "Parts are re-ordered automatically to this level whenever there is money for them.\nDelivery takes " + Sim.Home.delivery + (Sim.Home.delivery == 1 ? " day" : " days"), m.keepParts == 0 ? "off" : $"{m.keepParts} sets", d => m.keepParts = Mathf.Clamp(m.keepParts + d, 0, 30));
                var q = Do(c, 868, 30, 218, "crate", $"{buy} set{(buy > 1 ? "s" : "")}\n{Gui.Money(Sim.SetPrice(m, buy))}", () => $"Buy now, delivered in {Sim.Home.delivery} day{(Sim.Home.delivery > 1 ? "s" : "")}\n{Gui.Money(Sim.SetPrice(m, buy) / buy)} per car" + (Sim.FounderInOffice ? "\nThe founder bargains 4 % off" : ""), () => Try(Sim.BuySets(m, buy), $"{buy} set{(buy > 1 ? "s" : "")} for the {m.name} ordered"), 62); q.Label.fontSize = 16; q.On = ready && Sim.SetsInStore(m, true) == 0 && m.keepParts == 0;
            }

            var st = Card(1114, 90, 446, 770, "In the stores"); float sy = 46; int shown = 0; var parts = new List<PartStock>(S.parts); parts.Sort((a, b) => b.value.CompareTo(a.value));
            if (parts.Count == 0) Text(st, 18, sy, 400, 30, S.orders.Count > 0 ? "Deliveries are on their way" : "Empty", 16, TextAnchor.MiddleLeft, Ui.Dim);
            foreach (var p in parts)
            {
                if (shown++ > 14) { Text(st, 18, sy, 400, 26, $"and {parts.Count - 15} more", 15, TextAnchor.MiddleLeft, Ui.Dim); break; } string id = p.key.Substring(0, p.key.IndexOf(':')); var g = Sim.Data.grades[p.key[p.key.Length - 1] - '0']; if (App.Content.Catalog.Get(id) == null) Ui.Picture(st, Icons.Get(Sim.Component(id).fit)).Pin(0, 1, 18, -sy - 4, 34, 34); else { var pic = App.PartPicture(id, 40); float k = Mathf.Min(1, 40f / Mathf.Max(pic.Width, pic.Height)); Ui.Picture(st, pic.Color).Pin(0, 1, 14 + (42 - pic.Width * k) / 2, -sy - (42 - pic.Height * k) / 2, pic.Width * k, pic.Height * k); }
                bool used = false; foreach (var m in own) used |= Sim.Keys(m.design, m.grades).Contains(p.key); string key = p.key;
                Text(st, 64, sy, 250, 42, $"{Sim.PartName(id)}\n<color=#9ea4b2>{g.name}{(used ? "" : ", not needed by any model")}</color>", 14); Text(st, 300, sy, 80, 42, $"{p.count}", 18, TextAnchor.MiddleRight); Icon(st, 394, sy + 4, "money", () => $"Sell back for {Gui.Money(p.value * 0.6)}, 60 % of the cost", () => { App.Toast($"Sold for {Gui.Money(Sim.SellSpare(key))}"); Refresh(); }, 34); sy += 46;
            }
        }
    }

    // ================================================================ workforce

    public class PeoplePage : PageView
    {
        public PeoplePage(GameApp app) : base(app, "People") { }
        int page; Worker leaving; float leaveUntil;
        protected override string Key() { string k = page + "|"; foreach (var w in S.workers) k += w.id + ":" + w.station + ","; k += "#"; foreach (var w in S.applicants) k += w.name; k += "#" + S.founderResearch; foreach (var s in Sim.Line.Stations) k += s.Id + ","; return k + S.books.Count; }

        void Cycle(Worker w, int dir)
        {
            var places = new List<Station> { null }; foreach (var s in Sim.Line.Stations) if (CompanySim.NeedsCrew(s.Def)) places.Add(s); int i = places.IndexOf(Sim.Station(w.station));
            for (int n = 0; n < places.Count; n++) { i = (i + dir + places.Count) % places.Count; if (Sim.Assign(w, places[i]) == null) break; } Refresh();
        }

        protected override void Build()
        {
            var c = Card(0, 0, 940, 860, $"{S.workers.Count} on the books"); Live(c, 480, 10, 440, 28, () => $"Wages {Gui.Money(Sim.WageBill)} a month", 18, TextAnchor.MiddleRight); const int per = 12; page = Mathf.Clamp(page, 0, (S.workers.Count - 1) / per);
            for (int i = page * per; i < Mathf.Min(S.workers.Count, page * per + per); i++)
            {
                var w = S.workers[i]; float y = 54 + (i % per) * 62; var at = Sim.Station(w.station); Ui.Picture(c, Icons.Get(w.founder ? "star" : w.engineer ? "design" : "worker")).Pin(0, 1, 20, -y - 6, 38, 38);
                Text(c, 72, y, 220, 50, $"{w.name}\n<color=#9ea4b2>{(w.founder ? "Founder, no wage" : Gui.Money(w.wage) + " a month")}</color>", 16); Gui.Meter(c, 290, -y - 12, 220, "wrench", $"<b>Skill {w.skill * 100:0}</b>\nWorks at {CompanySim.SkillSpeed(w.skill) * 100:0} % of a master's speed. Skilled people make fewer mistakes, and everyone learns with time", w.skill);
                if (!w.engineer) Icon(c, 530, y + 4, "left", () => "Previous place", () => Cycle(w, -1), 40); var idle = at == null && !w.founder && !w.engineer; var t = Text(c, 576, y, 220, 50, w.engineer || w.founder && at == null && S.founderResearch ? "Drawing office" : at == null ? "Office" : at.Def.name + (at.Line == null ? "" : $"\n<size=13><color=#9ea4b2>{at.Line.Name}</color></size>"), 17, TextAnchor.MiddleCenter, idle ? new Color32(240, 180, 60, 255) : Ui.Ink); if (idle) Hover(t, () => "Paid, but not building cars"); if (!w.engineer) Icon(c, 802, y + 4, "right", () => "Next place", () => Cycle(w, 1), 40);
                if (!w.founder) Icon(c, 880, y + 4, "trash", () => $"Dismiss {w.name}. Two weeks' wages of {Gui.Money(w.wage * 0.5)} are due", () => { if (leaving != w || Time.unscaledTime > leaveUntil) { leaving = w; leaveUntil = Time.unscaledTime + 5; App.Toast($"Dismiss {w.name} and pay {Gui.Money(w.wage * 0.5)}? Click again to confirm"); } else Try(Sim.Dismiss(w), $"{w.name} has left"); }, 40);
            }
            if (S.workers.Count > per) { Icon(c, 420, 806, "left", () => "Previous", () => { page--; Refresh(); }); Text(c, 466, 806, 60, 40, $"{page + 1}", 17, TextAnchor.MiddleCenter); Icon(c, 532, 806, "right", () => "Next", () => { page++; Refresh(); }); }

            var a = Card(954, 0, 606, 426, "Looking for work"); Text(a, 200, 10, 386, 28, "New faces every month", 15, TextAnchor.MiddleRight, Ui.Dim);
            for (int i = 0; i < S.applicants.Count; i++)
            {
                var w = S.applicants[i]; float y = 52 + i * 72; Text(a, 20, y, 180, 50, $"{w.name}\n<color=#9ea4b2>{Gui.Money(w.wage)} a month</color>", 16); Gui.Meter(a, 200, -y - 12, 220, "wrench", $"<b>Skill {w.skill * 100:0}</b>", w.skill);
                Do(a, 446, y + 2, 140, "plus", "Hire", () => { var l = Open(); return l == null ? "Every station is fully staffed" : $"Starts in the {l.Def.name.ToLowerInvariant()}" + (Sim.CrewOf(l).Count > 0 ? ", which adds about 60 % to its speed" : ", which stands idle now"); }, () => Try(Sim.Hire(w), $"{w.name} starts today"), 46);
            }
            if (S.applicants.Count == 0) Text(a, 20, 60, 500, 40, "Nobody this month", 17, TextAnchor.MiddleLeft, Ui.Dim);

            var s2 = Card(954, 440, 606, 420, "Stations"); float sy = 50; int n = 0; float day = Sim.DaySeconds;
            foreach (var s in Sim.Line.Stations)
            {
                if (!CompanySim.NeedsCrew(s.Def)) continue; if (n++ > 7) { Text(s2, 20, sy, 500, 30, "More stations in the factory view", 15, TextAnchor.MiddleLeft, Ui.Dim); break; } var st = s; int crew = Sim.CrewOf(s).Count;
                Ui.Picture(s2, Icons.Get(crew == 0 ? "alert" : "check")).Pin(0, 1, 18, -sy - 4, 28, 28); Text(s2, 56, sy, 190, 36, s.Def.name, 16); for (int i = 0; i < FactorySim.MaxCrew; i++) Ui.Picture(s2, Icons.Get("worker")).Pin(0, 1, 246 + i * 34, -sy - 3, 30, 30).color = new Color(1, 1, 1, i < crew ? 1 : 0.2f);
                Live(s2, 360, sy, 228, 36, () => { float t = 0; foreach (float x in st.Def.workSeconds) t += x; if (st.Seconds > 0) t = st.Seconds; return st.Rate <= 0 ? "<color=#f0b43c>Nobody works here</color>" : $"{t / st.Rate / day:0.0} days per car"; }, 16, TextAnchor.MiddleRight); sy += 40;
            }
        }
        Station Open() { Station best = null; foreach (var s in Sim.Line.Stations) if (CompanySim.NeedsCrew(s.Def) && Sim.CrewOf(s).Count < FactorySim.MaxCrew && (best == null || Sim.CrewOf(s).Count < Sim.CrewOf(best).Count)) best = s; return best; }
    }

    // ================================================================ market and competitors

    public class MarketPage : PageView
    {
        public MarketPage(GameApp app) : base(app, "Market") { }
        string region = ""; protected override string Key() { string k = region + S.day / 5 + "|"; foreach (var m in Sim.Offers()) k += $"{m.id}:{m.price}{m.scandal},"; foreach (var m in Sim.Own) k += m.id + "" + m.status + m.price; return k + S.books.Count + S.outlets.Count; }
        string Short(int maker) => maker == 0 ? S.company : Sim.Data.rivals[maker - 1].name;

        protected override void Build()
        {
            var c0 = Sim.City(region); if (c0 == null) { region = S.home; c0 = Sim.Home; }
            for (int i = 0; i < Sim.Data.cities.Length; i++) { var d = Sim.Data.cities[i]; bool sells = Sim.SellsIn(0, d); var b = Do(Body, i * 146, 0, 140, d == Sim.Home ? "home" : sells ? "flag" : null, d.name, () => $"Show the buyers of {d.region}" + (sells ? "" : "\nYou do not sell here"), () => { region = d.id; Refresh(); }, 38); b.Label.fontSize = 15; b.On = d == c0; if (!sells) b.Label.color = Ui.Dim; }
            Do(Body, 1400, 0, 160, "world", "World map", () => "Sales offices and expansion", () => App.Go(Page.World), 38);
            // legend: colour belongs to the company everywhere in the game
            float lx = 0; for (int i = 0; i <= S.rivals.Count + 1; i++) { bool none = i > S.rivals.Count; if (!none && !Sim.SellsIn(i, c0)) continue; string t = none ? "Buys no car" : Short(i); Gui.Fill(Body, lx, -52, 14, 14, none ? Gui.Nobody : Gui.Maker[i]); var l = Text(Body, lx + 20, 44, 340, 30, t, 15); lx += 20 + l.preferredWidth + 26; }
            for (int i = 0; i < Sim.Data.segments.Length; i++)
            {
                int seg = i; var s = Sim.Local(c0, i); var c = Card(i * 524, 78, 512, 250); Ui.Picture(c, Icons.Get(s.icon)).Pin(0, 1, 16, -10, 42, 42); var head = Text(c, 70, 6, 420, 50, $"{s.name}\n<color=#9ea4b2>{Sim.Buyers(c0, i):0} buyers a month, spend about {Gui.Money(s.budget)}</color>", 17);
                Hover(head, () => $"<b>{s.name}</b> in {c0.name}\n{s.tip}\nThey value: {Wants(s)}\nBuyers come in spring and stay away in winter");
                var shares = Sim.Shares(c0, i, out float nobody); float x = 16, w = 480; var per = new float[S.rivals.Count + 1]; foreach (var o in shares) per[o.Model.maker] += o.Part;
                for (int k = 0; k <= per.Length; k++)
                {
                    float v = k == per.Length ? nobody : per[k]; float pw = v * w; if (pw < 1) continue; string who = k == per.Length ? "Buys no car" : Short(k); float part = v; var bit = Ui.Node(c, "Share").Pin(0, 1, x, -64, Mathf.Max(1, pw - 2), 28); bit.gameObject.AddComponent<UnityEngine.UI.Image>().color = k == per.Length ? Gui.Nobody : Gui.Maker[k]; Hover(bit, () => $"{who}: {part * 100:0} %");
                    if (pw > 52) Text(c, x, 64, pw - 2, 28, $"{v * 100:0} %", 15, TextAnchor.MiddleCenter, Color.white); x += pw;
                }
                float y = 98; int n = 0; var list = shares.Count > 4 ? shares.GetRange(0, 4) : shares; var mine = shares.Find(o => o.Model.maker == 0); if (mine != null && !list.Contains(mine)) list[3] = mine;
                foreach (var o in list)
                {
                    if (n++ > 3) break; var m = o.Model; Gui.Fill(c, 16, -y - 9, 10, 10, Gui.Maker[m.maker]); Text(c, 34, y, 150, 28, m.name, 16); Text(c, 176, y, 70, 28, $"{o.Part * 100:0} %", 16, TextAnchor.MiddleRight);
                    var r = Sim.Rate(m); var why = Text(c, 256, y, 250, 34, Sim.Reason(c0, seg, r, Sim.Believed(m, r), m.price, m.maker), 13, TextAnchor.MiddleLeft, Ui.Dim); if (m.maker == 0) Hover(why, () => string.Join("\n", Sim.Explain(c0, m))); y += 37;
                }
                if (shares.Count == 0) Text(c, 16, y, 480, 30, "Nobody sells here", 15, TextAnchor.MiddleLeft, Ui.Dim);
            }

            var tb = Card(0, 340, 1560, 330); string[] h = { "Model", "Price", "Speed", "Reliability", "Comfort", "Finish", "Room", "Sold last month", "For sale", "Repairs per car" }; float[] hx = { 150, 400, 590, 690, 800, 900, 990, 1080, 1200, 1300 };
            for (int i = 0; i < h.Length; i++) { var t = Text(tb, hx[i], 8, i == 0 ? 200 : i == 1 ? 170 : 110, 30, h[i], 14, i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, Ui.Dim); if (h[i] == "Reliability") Hover(t, () => "What the public believes: the design, corrected by what really happened on the road"); }
            var offers = Sim.Offers(c0); foreach (var m in Sim.Own) if (!offers.Contains(m)) offers.Insert(0, m); offers.Sort((a, b) => a.maker != b.maker ? a.maker.CompareTo(b.maker) : a.id.CompareTo(b.id));
            float rh = offers.Count > 5 ? 288f / Mathf.Min(8, offers.Count) : 56, ry = 38; int shown = 0;
            foreach (var o in offers)
            {
                if (shown++ >= 8) break; var m = o; var r = Sim.Rate(m); Gui.Fill(tb, 10, -ry - 6, 5, rh - 12, Gui.Maker[m.maker]); Car(tb, 20, ry + 2, 122, rh - 4, m.design, 14); Text(tb, 150, ry, 240, rh, $"{m.name}" + (rh > 40 ? $"\n<color=#9ea4b2>{(m.status == ModelStatus.Developing ? "in development" : m.status == ModelStatus.Retired ? "remaining stock" : Short(m.maker))}</color>" : ""), 16);
                if (m.maker == 0)
                {
                    float by = ry + (rh - 34) / 2; void P(float x, string icon, int d) => Icon(tb, x, by, icon, () => $"{(d > 0 ? "Raise" : "Lower")} the price by {Gui.Money(Math.Abs(d))}\nMaterials and wages come to {Gui.Money(Sim.PartsCost(m) + Sim.LabourEstimate(m.design, m.grades))}", () => { m.price = Mathf.Clamp(m.price + d, 50, 9000); Refresh(); }, 34); P(400, "minus", -20); P(536, "plus", 20); Text(tb, 434, ry, 102, rh, Gui.Money(m.price), 18, TextAnchor.MiddleCenter);
                }
                else { var pt = Text(tb, 400, ry, 170, rh, Gui.Money(Sim.PriceIn(m, c0)), 18, TextAnchor.MiddleCenter); if (Sim.Abroad(m.maker, c0) && c0.duty > 0) Hover(pt, () => $"{Gui.Money(m.price)} and {c0.duty * 100:0} % import duty"); }
                void N(int i, string t) => Text(tb, hx[i], ry, 110, rh, t, 17, TextAnchor.MiddleCenter); N(2, $"{r.Mph} mph"); N(3, $"{Sim.Believed(m, r) * 100:0}"); N(4, $"{r.Comfort * 100:0}"); N(5, $"{r.Finish * 100:0}"); N(6, $"{r.Room * 100:0}"); N(7, $"{m.soldLast}"); N(8, $"{Sim.StockOf(m)}"); N(9, m.sold == 0 ? "-" : $"{CompanySim.ClaimRate(m):0.0}");
                if (m.maker == 0 && m.claims > 0) { var b = Icon(tb, 1420, ry + (rh - 36) / 2, "wrench", () => $"<b>Repair campaign</b>  {Gui.Money(Sim.CampaignCost(m))}\nEvery owner has the car put right free of charge. Prevents most of the repairs still to come and restores trust", () => Try(Sim.RepairCampaign(m), $"Every {m.name} will be put right"), 36); b.On = m.scandal; }
                if (m.maker == 0) Icon(tb, 1470, ry + (rh - 36) / 2, "trash", () => "Withdraw the model. Cars already built are still sold", () => { if (retiring != m) { retiring = m; App.Toast($"Withdraw the {m.name}? Click again to confirm"); } else { retiring = null; Try(Sim.Retire(m), $"The {m.name} is withdrawn"); } }, 36);
                ry += rh;
            }

            for (int i = 0; i < S.rivals.Count; i++)
            {
                int maker = i + 1; var v = S.rivals[i]; var d = Sim.Data.rivals[v.def]; var c = Card(i * 314, 682, 304, 178); Gui.Fill(c, 12, -14, 14, 14, Gui.Maker[maker]); Text(c, 34, 6, 262, 30, d.name, 16);
                var range = Sim.RangeOf(maker); var m = range.Count > 0 ? range[range.Count - 1] : S.models.FindLast(x => x.maker == maker); if (m != null) Car(c, 8, 36, 132, 84, m.design, 24); bool bad = v.closed || v.badMonths >= 3; var towns = new List<string>(); foreach (var o in S.outlets) if (o.maker == maker && !o.home) towns.Add(Sim.City(o.city).name); string home = Sim.City(d.home).name;
                Text(c, 146, 38, 150, 80, $"{home}\n{v.soldLast} sold last month\n<color={(bad ? "#f0b43c" : "#9ea4b2")}>{(v.closed ? "Closed" : v.badMonths >= 3 ? "In difficulties" : v.profitLast < 0 ? "Losing money" : "Doing well")}</color>", 14, TextAnchor.UpperLeft);
                Text(c, 12, 120, 284, 52, v.plan, 14, TextAnchor.UpperLeft); var area = Ui.Node(c, "Facts").Pin(0, 1, 0, 0, 304, 178); Hover(area, () => $"<b>{d.name}</b>, {home}\n{d.motto}\nAlso sells in {(towns.Count > 0 ? string.Join(", ", towns) : "no other region")}\nBuilds: {string.Join(", ", range.ConvertAll(x => $"{x.name} {Gui.Money(x.price)}"))}\nRoom for about {v.capacity:0} cars a month\nReputation {v.reputation:0} of 100");
            }
        }
        CarModel retiring;
        static string Wants(SegmentDef s) { var l = new List<(float, string)> { (s.reliability, "reliability"), (s.performance, "speed"), (s.comfort, "comfort"), (s.finish, "finish"), (s.room, "room") }; l.Sort((a, b) => b.Item1.CompareTo(a.Item1)); return $"{l[0].Item2}, then {l[1].Item2} and {l[2].Item2}"; }
    }

    // ================================================================ financial reports

    public class FinancePage : PageView
    {
        public FinancePage(GameApp app) : base(app, "Finance") { }
        protected override string Key() { string k = S.books.Count + "|" + S.loan; foreach (var m in S.models) if (m.maker == 0) k += "|" + m.id + "," + m.sold; return k; }

        /// <summary>Bars above and below zero for up to 24 months, with a hover figure for each.</summary>
        public static void ProfitChart(RectTransform p, float x, float y, float w, float h, CompanySim sim, Action<Component, Func<string>> hover)
        {
            var b = sim.S.books; int n = Mathf.Min(24, b.Count), first = b.Count - n; double hi = 100, lo = 0; for (int i = first; i < b.Count; i++) { hi = Math.Max(hi, b[i].Profit); lo = Math.Min(lo, b[i].Profit); }
            float slot = w / Mathf.Max(12, n), plot = h - 24, zero = y + (float)(hi / (hi - lo)) * plot; Gui.Fill(p, x, -zero, w, 1, Ui.Dim); int best = first;
            for (int i = first; i < b.Count; i++)
            {
                var m = b[i]; float len = (float)(Math.Abs(m.Profit) / (hi - lo)) * plot, bx = x + (i - first) * slot; bool up = m.Profit >= 0; Gui.Fill(p, bx + 2, -(up ? zero - len : zero + 1), Mathf.Min(24, slot - 4), Mathf.Max(1, len), up ? Ui.Good : Ui.Bad); if (m.Profit > b[best].Profit) best = i;
                var area = Ui.Node(p, "Month").Pin(0, 1, bx, -y, slot, plot); hover(area, () => $"<b>{sim.MonthText(m.month)}</b>\nProfit {Gui.Signed(m.Profit)}\nChange in cash {Gui.Signed(m.CashChange)}\n{m.built} built, {m.sold} sold");
            }
            Ui.Label(p, sim.MonthText(b[first].month), 13, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, x, -y - plot - 2, 160, 22); if (n > 6) Ui.Label(p, sim.MonthText(b[b.Count - 1].month), 13, TextAnchor.MiddleRight, Ui.Dim).Pin(0, 1, x + slot * n - 160, -y - plot - 2, 160, 22);
        }

        protected override void Build()
        {
            var c = Card(0, 0, 900, 860); int n = Mathf.Min(4, S.books.Count), first = S.books.Count - n; Text(c, 20, 10, 300, 28, "Where the money went", 19); float y = 44;
            for (int i = 0; i < n; i++) { var b = S.books[first + i]; Text(c, 330 + i * 138, 10, 130, 28, i == n - 1 ? "This month" : Sim.MonthText(b.month), 14, TextAnchor.MiddleRight, Ui.Dim); }
            void Row(string label, string tip, Func<MonthBook, double> f, bool strong = false, bool signed = true)
            {
                if (strong) { Gui.Fill(c, 20, -y - 1, 862, 1, Ui.Dim); y += 4; } var l = Text(c, 20, y, 310, 26, label, strong ? 17 : 16, TextAnchor.MiddleLeft, strong ? Ui.Ink : Ui.Dim); if (tip != null) Hover(l, () => tip);
                for (int i = 0; i < n; i++) { var b = S.books[first + i]; Live(c, 330 + i * 138, y, 130, 26, () => { double v = f(b); return strong && signed ? Gui.Signed(v) : Gui.Money(v); }, strong ? 17 : 16, TextAnchor.MiddleRight); } y += 24;
            }
            Row("Cars sold", null, b => b.cashSales); Row("Parts bought", "Paid when ordered", b => b.cashParts); Row("Wages", "Paid at the end of the month", b => b.cashWages); Row("Rent", null, b => b.cashRent); Row("Free repairs", "Repairs to cars already sold", b => b.cashWarranty); Row("Development", null, b => b.cashDevelopment); Row("Equipment", "Stations bought, less those sold", b => b.cashEquipment); Row("Premises", null, b => b.cashPremises); Row("Research", "Paid day by day while the drawing office works", b => b.cashResearch); Row("Retooling", "New jigs and patterns when a line changes its model", b => b.cashRetooling); Row("Sales offices, advertising", null, b => b.cashSelling); Row("Carriage", "Paid by the company for cars sold in other regions", b => b.cashFreight); Row("Interest", null, b => b.cashInterest); Row("Loans", "Borrowed less repaid", b => b.cashLoan); Row("Change in cash", null, b => b.CashChange, true);
            y += 16; Text(c, 20, y, 400, 28, "Did the business earn anything?", 19); y += 34;
            Row("Cars sold", null, b => b.cashSales); Row("Parts in the cars sold", "Parts still in the stores are not a cost yet", b => -b.partsUsed); Row("Wages and rent", null, b => b.cashWages + b.cashRent); Row("Repairs, development, interest", null, b => b.cashWarranty + b.cashDevelopment + b.cashInterest); Row("Research, retooling, selling", "Research, new jigs, sales offices, advertising and carriage", b => b.cashResearch + b.cashRetooling + b.cashSelling + b.cashFreight); Row("Wear and losses", "Equipment loses value every month. Scrapped cars and parts sold below cost are losses", b => -b.depreciation - b.losses); Row("Profit", null, b => b.Profit, true);
            y += 16; Text(c, 20, y, 400, 28, "What the company owns", 19); y += 34; Row("Cash", null, b => b.endCash); Row("Parts and cars in work", null, b => b.endParts + b.endWork); Row("Unsold cars", "At the cost of their parts", b => b.endCars); Row("Equipment and premises", null, b => b.endFixed); Row("Loan", null, b => -b.endLoan); Row("Worth of the company", null, b => b.Equity, true, false);

            var l2 = Card(914, 0, 646, 150, "Bank"); Live(l2, 18, 42, 420, 50, () => $"Loan {Gui.Money(S.loan)} of at most {Gui.Money(Sim.LoanLimit)}\n<color=#9ea4b2>Interest {CompanySim.LoanRate * 100:0.0} % a month</color>", 17); Do(l2, 18, 98, 190, "plus", "Borrow $500", () => $"Costs {Gui.Money(500 * CompanySim.LoanRate)} a month", () => Try(Sim.Borrow(500)), 42); Do(l2, 220, 98, 190, "minus", "Repay $500", () => "Pays back the loan or what is left of it", () => Try(Sim.Repay(500)), 42);
            var g = Card(914, 164, 646, 250, "Monthly profit"); ProfitChart(g, 18, 46, 610, 188, Sim, Hover);

            var t = Card(914, 428, 646, 432, "Which car earns money?"); string[] h = { "Price", "Parts", "Wages", "Repairs", "Earned" }; for (int i = 0; i < 5; i++) Text(t, 236 + i * 80, 42, 76, 24, h[i], 14, TextAnchor.MiddleRight, Ui.Dim); float ty = 70; int k = 0;
            var models = S.models.FindAll(m => m.maker == 0 && m.sold > 0); models.Sort((a, b) => b.id.CompareTo(a.id));
            foreach (var o in models) { if (k++ > 5) break; var m = o; Car(t, 10, ty, 74, 50, m.design, 12); Text(t, 90, ty, 150, 50, $"{m.name}\n<color=#9ea4b2>{m.sold} sold</color>", 15); double[] v = { m.revenue, -m.partsSold, -m.labourSold, -m.warranty }; for (int i = 0; i < 4; i++) Text(t, 236 + i * 80, ty, 76, 50, Gui.Money(v[i] / m.sold), 16, TextAnchor.MiddleRight); Text(t, 556, ty, 76, 50, Gui.Signed((v[0] + v[1] + v[2] + v[3]) / m.sold), 17, TextAnchor.MiddleRight); ty += 56; }
            if (models.Count == 0) Text(t, 18, 76, 600, 30, "Nothing sold yet", 16, TextAnchor.MiddleLeft, Ui.Dim); else Text(t, 18, 404, 610, 22, "Average per car sold, before rent. Repairs keep coming for months after a sale", 14, TextAnchor.MiddleLeft, Ui.Dim);
        }
    }

    // ================================================================ news archive

    public class NewsPage : PageView
    {
        public NewsPage(GameApp app) : base(app, "News") { }
        int pick = -1, from; PixelSprite picture;
        protected override string Key() => S.news.Count + "|" + pick + "|" + from;
        public override void Show(bool on) { if (on) { pick = -1; from = 0; Refresh(); } base.Show(on); }
        protected override void Build()
        {
            picture?.Release(); picture = null; var c = Card(0, 0, 780, 860, "Clippings"); const int per = 12; if (S.news.Count == 0) { Text(c, 20, 60, 700, 30, "The newspapers have not mentioned the company yet", 17, TextAnchor.MiddleLeft, Ui.Dim); return; }
            if (pick < 0 || pick >= S.news.Count) pick = S.news.Count - 1; from = Mathf.Clamp(from, 0, Mathf.Max(0, S.news.Count - 1)); S.news[pick].read = true;
            for (int i = 0; i < per; i++)
            {
                int k = S.news.Count - 1 - from - i; if (k < 0) break; var n = S.news[k]; string icon = n.kind == "trouble" ? "alert" : n.kind == "rival" ? "market" : n.kind == "sales" ? "flag" : n.kind == "launch" ? "star" : "home";
                var b = Gui.Action(c, icon, $"{(n.read ? "" : "<b>")}{n.headline}{(n.read ? "" : "</b>")}\n<color=#9ea4b2>{Sim.DateText(n.day)}</color>", () => n.read ? "Read again" : "Read", () => { pick = k; Refresh(); }, 740, 58); b.Label.fontSize = 16; b.Root.transform.Pin(0, 1, 20, -48 - i * 62, 740, 58); b.On = k == pick;
            }
            if (S.news.Count > per) { Icon(c, 320, 806, "left", () => "Newer", () => { from = Mathf.Max(0, from - per); Refresh(); }); Icon(c, 420, 806, "right", () => "Older", () => { if (from + per < S.news.Count) from += per; Refresh(); }); }
            var p = Ui.Node(Body, "Paper").Pin(0, 1, 860, 0, 640, 860); picture = Newspaper.Page(App, p, S.news[pick], 640, 860);
        }
    }
}
