using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    // ================================================================ world map

    /// <summary>Where the company sells, who else sells there and what it would take to go further.</summary>
    public class WorldPage : PageView
    {
        public WorldPage(GameApp app) : base(app, "World") { }
        string pick = ""; Outlet closing; float until;
        public void Show(string city) { pick = city; Refresh(); }
        protected override string Key() { string k = pick + S.home + "|" + S.books.Count + "|"; foreach (var o in S.outlets) k += $"{o.maker}{o.city}{o.level}{o.marketing}{(o.opens <= S.day ? 1 : 0)},"; foreach (var m in Sim.Own) k += $"{m.id}{m.status}{m.price}"; return k + S.day / 10; }

        protected override void Build()
        {
            if (Sim.City(pick) == null) pick = S.home; var here = Sim.City(pick);
            foreach (var plate in new[] { (p: Atlas.America, x: 0f, y: 0f), (p: Atlas.Europe, x: 532f, y: 0f), (p: Atlas.World, x: 0f, y: 482f) })
            {
                var map = App.Atlas.Place(Body, plate.p, plate.x, plate.y); var from = plate.p.At(Sim.Home.lat, Sim.Home.lon);
                foreach (var c in Sim.Data.cities)
                {
                    var o = Sim.OutletOf(0, c, true); if (o == null || o.home || !plate.p.Has(c) && plate.p != Atlas.World) continue; if (plate.p != Atlas.World && !plate.p.Has(Sim.Home)) continue;
                    Atlas.Route(map, from, plate.p.At(c.lat, c.lon), o.opens > S.day ? new Color(0.45f, 0.36f, 0.28f, 0.6f) : Gui.Maker[0], 3 + Mathf.Min(4, o.soldLast * 0.4f));
                }
                foreach (var c in Sim.Data.cities) if (plate.p.Has(c)) City(map, plate.p, c, c == here);
            }
            Overview(); Panel(here);
        }

        void City(RectTransform map, Atlas.Plate p, CityDef c, bool chosen)
        {
            var o = Sim.OutletOf(0, c, true); bool small = p == Atlas.World; string icon = o == null ? "plus" : o.home ? "home" : o.opens > S.day ? "clock" : "flag";
            string text = small ? "" : c.name + (o == null ? "" : o.opens > S.day ? "\nopening" : $"\n{o.soldLast} sold");
            var b = Atlas.Pin(map, p, c, icon, text, () => Tip(c), () => { pick = c.id; Refresh(); }, chosen ? Ui.Accent : o == null ? (Color)new Color32(116, 98, 74, 255) : null); if (small) { b.Root.transform.localScale = Vector3.one * 0.7f; return; }
            // who sold here last month: one bar per maker, in the maker's colour
            float all = 0; foreach (var x in S.outlets) if (x.city == c.id) all += x.soldLast; var at = p.At(c.lat, c.lon); float bx = at.x - 30; Gui.Fill(map, bx - 1, at.y - 20, 62, 8, new Color32(74, 58, 44, 255)); if (all > 0) for (int i = 0; i <= S.rivals.Count; i++) { var r = S.outlets.Find(x => x.city == c.id && x.maker == i); if (r == null || r.soldLast == 0) continue; float w = 60 * r.soldLast / all; Gui.Fill(map, bx, at.y - 21, Mathf.Max(1, w), 6, Gui.Maker[i]); bx += w; }
        }

        public static string Where(CityDef c) => c.region == c.country ? c.country : $"{c.region}, {c.country}";
        string Tip(CityDef c)
        {
            var o = Sim.OutletOf(0, c, true); string t = $"<b>{c.name}</b>, {c.country}\n{(o == null ? $"An agency would cost {Gui.Money(Sim.OutletCost(0, c, 1))}" : o.home ? "Headquarters and works" : o.opens > S.day ? $"Opens in {o.opens - S.day} days" : $"{o.soldMonth} sold this month, {o.soldLast} last month")}"; foreach (var x in S.outlets) if (x.maker > 0 && x.city == c.id) t += $"\n<color=#9ea4b2>{Sim.Data.rivals[x.maker - 1].name}{(x.home ? " (home)" : "")}: {x.soldLast} sold</color>"; return t;
        }

        void Overview()
        {
            var c = Card(592, 482, 580, 376, "Sales regions"); string[] h = { "Buyers", "Sold", "Share", "Known", "Earned" }; float[] x = { 190, 260, 325, 400, 480 }; for (int i = 0; i < 5; i++) Text(c, x[i], 40, 76, 24, h[i], 14, TextAnchor.MiddleRight, Ui.Dim); float y = 66;
            foreach (var d in Sim.Data.cities)
            {
                var o = Sim.OutletOf(0, d, true); var city = d; float all = 0, buyers = 0; foreach (var s in S.outlets) if (s.city == d.id) all += s.soldLast; for (int i = 0; i < Sim.Data.segments.Length; i++) buyers += Sim.Buyers(d, i); var b = Icon(c, 14, y + 2, o == null ? "plus" : o.home ? "home" : o.opens > S.day ? "clock" : "flag", () => Tip(city), () => { pick = city.id; Refresh(); }, 32); b.On = pick == d.id; Text(c, 54, y, 140, 36, d.name, 16, TextAnchor.MiddleLeft, o == null ? Ui.Dim : Ui.Ink);
                Text(c, x[0], y, 76, 36, $"{buyers:0}", 16, TextAnchor.MiddleRight); if (o != null) { Text(c, x[1], y, 76, 36, $"{o.soldLast}", 16, TextAnchor.MiddleRight); Text(c, x[2], y, 76, 36, all > 0 ? $"{o.soldLast / all * 100:0} %" : "-", 16, TextAnchor.MiddleRight); Text(c, x[3], y, 76, 36, $"{Sim.Aware(d, 0) * 100:0} %", 16, TextAnchor.MiddleRight); Text(c, x[4], y, 84, 36, o.home ? Gui.Money(o.revenueLast - o.costLast) : Gui.Signed(o.revenueLast - o.costLast), 16, TextAnchor.MiddleRight); } y += 41;
            }
            var hint = Text(c, 300, 8, 266, 26, "Last month", 14, TextAnchor.MiddleRight, Ui.Dim); Hover(hint, () => "Buyers: people looking for a car this month\nEarned: sales less carriage, parts in the cars, agency and advertising. Wages and rent of the works are not included");
        }

        void Panel(CityDef c)
        {
            var p = Card(1184, 0, 376, 858); var o = Sim.OutletOf(0, c, true); var t = Text(p, 16, 10, 340, 32, c.name, 25); t.font = Gui.Serif; Text(p, 16, 42, 340, 22, Where(c), 14, TextAnchor.MiddleLeft, Ui.Dim); float y = 70;
            void Para(string s, Color col) { var l = Text(p, 16, y, 344, 20, s, 14, TextAnchor.UpperLeft, col); l.rectTransform.sizeDelta = new Vector2(344, l.preferredHeight); y += l.preferredHeight + 8; } Para(c.facts, Ui.Dim); foreach (var e in Sim.Happening(c)) if (e.months < 200) { var ev = e; Ui.Picture(p, Icons.Get("news")).Pin(0, 1, 16, -y, 20, 20); var l = Text(p, 44, y, 320, 22, e.name, 14, TextAnchor.MiddleLeft, new Color32(240, 180, 60, 255)); Hover(l, () => $"<b>{ev.name}</b>\n{ev.tip}"); y += 24; }
            for (int i = 0; i < Sim.Data.segments.Length; i++) { int k = i; var s = Sim.Local(c, i); Ui.Picture(p, Icons.Get(s.icon)).Pin(0, 1, 16, -y, 20, 20); var l = Text(p, 44, y, 320, 22, $"{Sim.Buyers(c, i):0.#} buyers, about {Gui.Money(s.budget)}  <color=#9ea4b2>{s.name.ToLowerInvariant()}</color>", 13); Hover(l, () => $"<b>{s.name}</b>\n{s.tip}"); y += 22; }
            y += 4; Text(p, 16, y, 340, 24, "Makers selling here", 16); y += 26; var list = S.outlets.FindAll(x => x.city == c.id); list.Sort((a, b) => b.soldLast.CompareTo(a.soldLast));
            foreach (var x in list) { Gui.Fill(p, 16, -y - 6, 12, 12, Gui.Maker[x.maker]); Text(p, 36, y, 240, 24, (x.maker == 0 ? S.company : Sim.Data.rivals[x.maker - 1].name) + (x.home ? "  <color=#9ea4b2>at home</color>" : ""), 14); Text(p, 270, y, 90, 24, x.opens > S.day ? "opening" : $"{x.soldLast} sold", 14, TextAnchor.MiddleRight); y += 24; }
            y += 8; if (o == null || !o.home) { string way = $"Carriage {Gui.Money(Sim.Freight(0, c))} a car, paid by you" + (Sim.Abroad(0, c) ? Sim.DutyOf(c) > 0 ? $"\nImport duty {Sim.DutyOf(c) * 100:0} %, paid by the buyer" : "\nNo import duty" : ""); var w = Text(p, 16, y, 344, 40, way, 14, TextAnchor.UpperLeft, Ui.Dim); y += 42; }
            if (o == null || !o.home)
            {
                int level = o == null ? 1 : o.level + 1; if (o != null) { Live(p, 16, y, 344, 24, () => o.opens > S.day ? $"{Sim.Data.outlets[0].name} opens in {o.opens - S.day} days" : $"{Sim.Data.outlets[o.level - 1].name}: {o.soldMonth} of {Sim.Capacity(o)} cars this month", 16); y += 28; }
                if (level <= Sim.Data.outlets.Length) { var d = Sim.Data.outlets[level - 1]; double cost = Sim.OutletCost(0, c, level); var b = Do(p, 16, y, 344, o == null ? "flag" : "plus", $"{d.name}  {Gui.Money(cost)}", () => $"<b>{d.name}</b>\n{d.tip}\nHandles {d.capacity} cars a month\nUpkeep {Gui.Money(d.upkeep * c.agency * Sim.PriceLevel)} a month" + (o == null ? $"\nReady in {Sim.OpeningDays(0, c)} days" : ""), () => Try(Sim.Invest(c), o == null ? $"An agent in {c.name} is preparing to open" : $"The agency in {c.name} has been enlarged"), 46); b.Enabled = o == null || o.opens <= S.day; b.Label.color = S.cash >= cost ? Ui.Ink : Ui.Bad; y += 52; }
            }
            if (o != null)
            {
                Ui.Picture(p, Icons.Get("megaphone")).Pin(0, 1, 16, -y - 5, 28, 28); for (int i = 0; i < Sim.Data.advertising.Length; i++) { int k = i; var b = Do(p, 52 + i * 78, y, 74, null, i == 0 ? "None" : Gui.Money(Sim.Advertising(c, i)), () => k == 0 ? "No advertising. Only cars on the road make the company known" : $"Newspaper notices and a stand at the motor show, {Gui.Money(Sim.Advertising(c, k))} a month.\nMakes the company known to more buyers here", () => { o.marketing = k; Refresh(); }, 38); b.Label.fontSize = 14; b.On = o.marketing == i; } y += 46;
                Live(p, 16, y, 344, 22, () => $"Known to {Sim.Aware(c, 0) * 100:0} % of the buyers here", 14, TextAnchor.MiddleLeft, Ui.Dim); y += 28;
                foreach (var m in Sim.Own) { if (y > 700) break; if (m.status != ModelStatus.Ready || m.launched < 0) continue; Text(p, 16, y, 340, 22, m.name, 15); y += 22; string e = ""; foreach (var line in Sim.Explain(c, m)) if (e.Length < 330) e += (e == "" ? "" : "\n") + line; Para(e, Ui.Dim); }
                if (!o.home) { var x = Icon(p, 328, 8, "trash", () => "Close the agency. The money put into it is gone", () => { if (closing != o || Time.unscaledTime > until) { closing = o; until = Time.unscaledTime + 5; App.Toast($"Close the agency in {c.name}? Click again to confirm"); } else Try(Sim.CloseOutlet(o), "The agency is closed"); }, 34); }
            }
            else Para(c.market + ".", Ui.Dim);
        }
    }

    // ================================================================ founding a company

    /// <summary>Choosing a home on the map. Shows researched background and what the place means for the game.</summary>
    public class FoundingPlan
    {
        readonly GameApp app; readonly RectTransform box; RectTransform side; string city = "detroit", company = "Hartwell Motor Co.", founder = "Alex Hartwell"; readonly List<(string id, IconButton b)> pins = new List<(string, IconButton)>();
        public FoundingPlan(GameApp app, GameData data)
        {
            this.app = app; box = app.Dialog("Where shall the garage stand?", 1640, 930); foreach (var plate in new[] { (p: Atlas.America, x: 24f), (p: Atlas.Europe, x: 556f) })
            {
                var map = app.Atlas.Place(box, plate.p, plate.x, 66); foreach (var d in data.cities) { if (!plate.p.Has(d)) continue; var c = d; var b = Atlas.Pin(map, plate.p, c, c.start ? "home" : "market", c.name, () => c.start ? c.tip : $"{c.name}: a market for later. {c.tip}", () => { if (c.start) { city = c.id; Side(data); } }); b.Enabled = c.start; pins.Add((c.id, b)); }
            }
            Side(data);
        }
        /// <summary>For the self-check: shows another city.</summary>
        public void Pick(string id, GameData data) { city = id; Side(data); }

        void Side(GameData data)
        {
            foreach (var p in pins) p.b.On = p.id == city; if (side != null) { side.gameObject.SetActive(false); UnityEngine.Object.Destroy(side.gameObject); } side = Ui.Node(box, "Side").Pin(0, 1, 0, 0, 1640, 930); var c = Array.Find(data.cities, x => x.id == city);
            UnityEngine.UI.Text T(float x, float y, float w, float h, string s, int size, Color? col = null, TextAnchor a = TextAnchor.UpperLeft) => Ui.Label(side, s, size, a, col).Pin(0, 1, x, -y, w, h);
            var name = T(1216, 66, 400, 44, c.name, 34); name.font = Gui.Serif; T(1216, 110, 400, 24, WorldPage.Where(c), 16, Ui.Dim); T(1216, 142, 400, 30, c.tip, 17, Ui.Accent); T(1216, 198, 400, 120, c.facts, 16); var m = T(1216, 320, 400, 24, "Buyers", 16, Ui.Dim); T(1216, 342, 400, 60, c.market, 16); T(1216, 404, 400, 24, "Industry", 16, Ui.Dim); T(1216, 426, 400, 60, c.industry, 16); T(1216, 490, 400, 48, "Facts are researched; the bars below are simplified for the game", 13, Ui.Dim);
            float y = 552; int n = 0; void Bar(string icon, string label, string tip, float v, string text) { float bx = 24 + n % 3 * 392, by = y + n / 3 * 44; n++; var row = Ui.Node(side, label).Pin(0, 1, bx, -by, 380, 38); row.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; Ui.Tooltip(row, () => tip); Ui.Picture(row, Icons.Get(icon)).Pin(0, 0.5f, 0, 0, 28, 28); Ui.Label(row, label, 15).Pin(0, 0.5f, 38, 0, 120, 30); Gui.Fill(row, 160, -14, 130, 10, Gui.Dark); Gui.Fill(row, 160, -14, 130 * Mathf.Clamp01(v), 10, new Color32(176, 178, 186, 255)); Ui.Label(row, text, 15, TextAnchor.MiddleRight).Pin(1, 0.5f, 0, 0, 84, 30); }
            float buyers = 0, purse = 0; for (int i = 0; i < data.segments.Length; i++) { buyers += c.buyers[i] * data.segments[i].buyers; purse += c.budgets[i] / data.segments.Length; } double reach = 0; foreach (var o in data.cities) if (o != c) reach += 1 / (1 + CompanySim.Distance(c, o) / 1500); int near = 0; foreach (var r in data.rivals) if (r.home == c.id || Array.IndexOf(r.territories, c.id) >= 0) near++;
            Bar("market", "Local buyers", "People looking for a car in an average month of 1908", buyers / 44, $"{buyers:0} a month"); Bar("purse", "Their purses", "What buyers can spend, against Detroit", purse / 1.3f, $"{purse * 100:0} %"); Bar("people", "Rival makers", "Makers already selling here", near / 4f, near.ToString());
            Bar("worker", "Wages", "What people ask, against Detroit", c.wages, $"{c.wages * 100:0} %"); Bar("wrench", "Skilled hands", "Skill of the people who look for work", 0.45f + c.skill * 4, $"{(c.skill >= 0.07f ? "many" : c.skill >= 0.04f ? "enough" : "few")}"); Bar("home", "Rent", "Garage, workshop and works, against Detroit", c.rent / 1.6f, $"{c.rent * 100:0} %");
            Bar("crate", "Parts prices", "What suppliers ask, against Detroit", c.parts - 0.3f, $"{c.parts * 100:0} %"); Bar("clock", "Delivery", "Days until ordered parts arrive", c.delivery / 5f, $"{c.delivery} day{(c.delivery > 1 ? "s" : "")}"); Bar("ship", "Near other markets", "How close the other regions are. Shorter ways mean cheaper agencies and carriage", (float)reach / 3.2f, reach > 2.2 ? "close" : reach > 1.2 ? "fair" : "far");
            T(24, 700, 300, 24, "Company name", 16, Ui.Dim); Gui.Input(side, company, "Company name", v => company = v, 28).Pin(0, 1, 24, -726, 420, 48); T(464, 700, 300, 24, "Founder", 16, Ui.Dim); Gui.Input(side, founder, "Your name", v => founder = v, 28).Pin(0, 1, 464, -726, 420, 48);
            T(24, 800, 860, 60, $"March 1908. You have {Gui.Money(data.cash)}, a rented garage, a used craft bay and your own two hands.\nThe city cannot be changed later, but the company can sell in all seven regions.", 17, Ui.Dim);
            var go = Gui.Action(side, "check", $"Open the garage in {c.name}", () => "Start", () => { if (company.Trim() == "" || founder.Trim() == "") { app.Toast("Both names are needed"); return; } app.StartNew(company.Trim(), founder.Trim(), (ulong)DateTime.Now.Ticks, city); }, 400, 60); go.Root.transform.Pin(0, 1, 1216, -824, 400, 60); go.On = true; go.Label.fontSize = 19;
        }
    }

    // ================================================================ research

    /// <summary>What can be found out, field by field and in the order it became possible. Mastered and distant projects can be left out.</summary>
    public class ResearchPage : PageView
    {
        public ResearchPage(GameApp app) : base(app, "Research") { }
        bool all; protected override string Key() => $"{all}|{S.project}|{S.techs.Count}|{S.founderResearch}|{Sim.Founder.station}|{S.workers.Count}|{S.books.Count}|{S.progress.Count}|{(int)(S.cash / 500)}";
        static string FieldIcon(string f) => f.StartsWith("Frame") ? "home" : f.StartsWith("Engine") ? "engine" : f.StartsWith("Wheels") ? "wheel" : f.StartsWith("Manu") ? "factory" : f.StartsWith("Paint") ? "paint" : "electrics";

        protected override void Build()
        {
            var top = Card(0, 0, 900, 150, "On the drawing board"); var now = Sim.Tech(S.project);
            if (now == null) { Text(top, 20, 50, 850, 60, "Nothing. Choose something below: research is paid for as it is done and can be put aside at any time.", 17, TextAnchor.UpperLeft, Ui.Dim); }
            else
            {
                Ui.Picture(top, Icons.Get("research")).Pin(0, 1, 20, -44, 42, 42); Text(top, 78, 40, 600, 28, now.name, 20); Text(top, 78, 66, 780, 24, now.benefit, 15, TextAnchor.MiddleLeft, Ui.Dim); Gui.Fill(top, 20, -98, 860, 12, Gui.Dark); var bar = Gui.Fill(top, 20, -98, 1, 12, Ui.Accent);
                Live(top, 20, 113, 860, 28, () => { float d = Sim.DoneDays(now), v = Sim.ResearchSpeed; bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(1, 860 * d / now.days), 12); return $"{d / now.days * 100:0} % done, {(v <= 0 ? "<color=#f0b43c>but nobody is working on it</color>" : $"{(now.days - d) / v:0} days left at {Gui.Money(now.cost / (double)now.days * v)} a day")}" + (S.cash < now.cost / (double)now.days ? "  <color=#ec6858>No money</color>" : ""); }, 16); Icon(top, 842, 40, "quit", () => "Put it aside. What has been done is kept", () => { Sim.StopResearch(); Refresh(); }, 38);
            }
            var who = Card(914, 0, 646, 150, "Who does the work"); bool on = S.founderResearch && Sim.Founder.station == 0; Ui.Picture(who, Icons.Get("star")).Pin(0, 1, 18, -46, 30, 30); Text(who, 56, 42, 240, 38, $"{S.founder}{(on ? "\n<color=#9ea4b2>at the drawing board</color>" : "\n<color=#9ea4b2>" + (Sim.Founder.station == 0 ? "in the office" : "building cars") + "</color>")}", 15);
            var fb = Do(who, 18, 92, 270, on ? "desk" : "research", on ? "Back to the office" : "To the drawing board", () => on ? "Buys parts more cheaply and sees customers" : "Does one day of research a day. Nobody then bargains with suppliers", () => { Sim.FounderTo(!on); Refresh(); }, 42); fb.On = on;
            Text(who, 310, 42, 320, 44, $"{Sim.Engineers} engineer{(Sim.Engineers == 1 ? "" : "s")}\n<color=#9ea4b2>{Sim.ResearchSpeed:0.0} days of research a day</color>", 16); Do(who, 310, 92, 318, "desk", "Engineering office", () => "Engage engineers and enlarge the offices", () => App.Go(Page.Offices), 42);

            var fields = new List<string>(); foreach (var t in Sim.Data.techs) if (!fields.Contains(t.field)) fields.Add(t.field); float right = 0; const float cw = 292, ch = 104, rowH = 118; var place = new List<(TechDef t, float x, int row)>(); int far = 0, row = -1, known = 0; float used = 0;
            for (int f = 0; f < fields.Count; f++)
            {
                if (fields[f] != "Electrics") { row++; used = 0; } var list = new List<TechDef>(); foreach (var t in Sim.Data.techs) if (t.field == fields[f]) { bool done = Sim.Knows(t.id); if (done) known++; if (!all && done) continue; if (!all && t.year > Sim.Year + 4) { far++; continue; } list.Add(t); } list.Sort((a, b) => a.year.CompareTo(b.year));
                foreach (var t in list) { place.Add((t, used, row)); used += cw + 8; } right = Mathf.Max(right, used);
            }
            var bars = Do(Body, 1290, 160, 270, all ? "eye" : "plan", all ? "Hide mastered and distant" : "Show everything", () => $"{known} projects are mastered, {far} belong to a later time", () => { all = !all; Refresh(); }, 36); bars.Label.fontSize = 15; Text(Body, 4, 160, 900, 36, $"{Sim.Year}. New possibilities appear with the years; finding them out is up to you", 15, TextAnchor.MiddleLeft, Ui.Dim);
            var view = Gui.Scroll(Body, "research", 170, 204, 1390, 5 * rowH + 40, new Vector2(Mathf.Max(1380, right), 5 * rowH), true); int seen = 0; for (int f = 0; f < fields.Count; f++) { if (fields[f] == "Electrics") continue; float y = 204 + seen * rowH; seen++; var c = Card(0, y, 160, ch); Ui.Picture(c, Icons.Get(FieldIcon(fields[f]))).Pin(0.5f, 1, 0, -14, 40, 40); Text(c, 6, 56, 148, 44, fields[f].StartsWith("Paint") ? "Paint, materials and electrics" : fields[f], 14, TextAnchor.UpperCenter); if (!place.Exists(p => p.row == seen - 1)) Text(view, 12, (seen - 1) * rowH, 700, ch, "All that is possible today is mastered", 16, TextAnchor.MiddleLeft, Ui.Dim); }
            foreach (var p in place) TechCard(view, p.t, p.x, p.row * rowH, cw, ch);
        }

        void TechCard(Transform view, TechDef t, float x, float y, float cw, float ch)
        {
            string stop = Sim.ResearchProblem(t); bool known = Sim.Knows(t.id), active = S.project == t.id, future = t.year > Sim.Year; float done = Sim.DoneDays(t); var faint = known || stop == null ? Color.white : new Color(1, 1, 1, 0.45f);
            var b = Ui.Button(view, null, () => Facts(t, stop), () => { if (known) return; Try(Sim.StartResearch(t), $"Work on {t.name.ToLowerInvariant()} begins"); }, 80); b.Root.transform.Pin(0, 1, x, -y, cw, ch); b.Enabled = stop == null; b.Picture.enabled = false; b.Frame.color = known ? new Color32(44, 74, 56, 255) : active ? Ui.Accent * 0.75f : stop == null ? Ui.Raised : new Color32(44, 46, 58, 255); if (stop == null && done > 0 && !active) b.SetBadge("pause"); var r = b.Root.transform;
            if (t.parts.Length > 0)
            {
                string part = Array.Find(t.parts, q => App.Content.Catalog.Get(q) != null); if (part != null) { var pic = App.PartPicture(part, 66); float k = Mathf.Min(1, 66f / Mathf.Max(pic.Width, pic.Height)); Ui.Picture(r, pic.Color).Pin(0, 0.5f, 6 + (70 - pic.Width * k) / 2, 4, pic.Width * k, pic.Height * k).color = faint; } else Ui.Picture(r, Icons.Get(Sim.Component(t.parts[0]).fit)).Pin(0, 0.5f, 18, 4, 46, 46).color = faint;
            }
            else if (t.stations.Length > 0) { var pic = App.StationPicture(t.stations[0], 66); Ui.Picture(r, pic.Color).Pin(0, 0.5f, 6 + (70 - pic.Width) / 2f, 4, pic.Width, pic.Height).color = faint; }
            else Ui.Picture(r, Icons.Get(t.paints ? "paint" : t.id == "gauges" || t.id == "statistics" ? "check" : t.id == "inter" ? "swap" : "tools")).Pin(0, 0.5f, 18, 4, 46, 46).color = faint;
            Ui.Label(r, t.name, t.name.Length > 21 ? 13 : 16, TextAnchor.UpperLeft).Pin(0, 1, 84, -8, cw - 134, 24); Ui.Label(r, t.year < 1908 ? "" : t.year.ToString(), 14, TextAnchor.UpperRight, future ? new Color32(240, 180, 60, 255) : Ui.Dim).Pin(1, 1, -9, -9, 50, 20); var l = Ui.Label(r, t.benefit, 13, TextAnchor.UpperLeft, Ui.Dim).Pin(0, 1, 84, -30, cw - 92, 44); l.verticalOverflow = VerticalWrapMode.Truncate;
            string line = known ? "<color=#78cd82>Mastered</color>" : stop != null ? $"<color=#f0b43c>{stop}</color>" : active ? "In progress" : $"{Gui.Money(t.cost * (1 - done / t.days))}   <color=#9ea4b2>{t.days - done:0} days of work</color>"; Ui.Label(r, line, 13, TextAnchor.LowerLeft).Pin(0, 0, 84, 9, cw - 90, 20);
            if (done > 0) { Gui.Fill(r, 6, -ch + 8, cw - 12, 4, Gui.Dark); Gui.Fill(r, 6, -ch + 8, (cw - 12) * done / t.days, 4, Ui.Accent); }
        }
        string Facts(TechDef t, string stop)
        {
            string s = $"<b>{t.name}</b>\n{t.tip}\n{t.benefit}", got = Sim.Yields(t); if (got != "") s += "\nBrings: " + got; foreach (var n in t.needs) s += $"\nBuilds on: {Sim.Tech(n).name}"; s += $"\n{Gui.Money(t.cost)} in all, {t.days} days of work" + (Sim.ResearchSpeed > 0 ? $", {t.days / Sim.ResearchSpeed:0} days at the present pace" : ""); return s + (Sim.Knows(t.id) ? "" : stop == null ? "\nClick to begin" : $"\n<color=#f0b43c>{stop}</color>");
        }
    }

    // ================================================================ internal messages

    /// <summary>Memos on paper: a slip slides in when something needs attention, and an inbox can be opened from anywhere.</summary>
    public class Memos
    {
        readonly GameApp app; readonly RectTransform slip; readonly Queue<Memo> queue = new Queue<Memo>(); Memo shown; float t, pick = -1; int from; CompanySim Sim => app.Sim; static Font hand, type;
        static Font Os(string fallbackStyle, params string[] names) { var have = new HashSet<string>(Font.GetOSInstalledFontNames()); foreach (var n in names) if (have.Contains(n)) return Font.CreateDynamicFontFromOSFont(n, 24); return Gui.Serif; }
        static Font Hand => hand != null ? hand : hand = Os("hand", "Segoe Print", "Ink Free", "Bradley Hand ITC", "Bradley Hand", "Comic Sans MS"); static Font Type_ => type != null ? type : type = Os("type", "Courier New", "Consolas", "Liberation Mono", "Courier");
        static readonly Color Ink = new Color32(38, 40, 66, 255), Black = new Color32(44, 38, 34, 255);

        public Memos(GameApp app, Transform canvas) { this.app = app; slip = Ui.Node(canvas, "Memo").Pin(1, 0, 420, 16, 400, 190); slip.gameObject.SetActive(false); }
        public void Queue(Memo m) { if (queue.Count < 6) queue.Enqueue(m); }
        public void Clear() { queue.Clear(); shown = null; slip.gameObject.SetActive(false); }

        static void Sheet(RectTransform r, bool typed, float w, float h)
        {
            var i = r.gameObject.GetComponent<UnityEngine.UI.Image>() ?? r.gameObject.AddComponent<UnityEngine.UI.Image>(); i.color = typed ? new Color32(238, 232, 214, 255) : new Color32(244, 234, 196, 255); Gui.Fill(r, 0, 0, w, 3, new Color32(196, 180, 140, 255)); Gui.Fill(r, 0, -h + 3, w, 3, new Color32(150, 134, 100, 255));
            if (!typed) for (float y = 44; y < h - 12; y += 27) Gui.Fill(r, 14, -y, w - 28, 1, new Color32(196, 206, 206, 255)); else { Gui.Fill(r, 26, -7, 9, 9, new Color32(90, 80, 66, 255)); Gui.Fill(r, w - 35, -7, 9, 9, new Color32(90, 80, 66, 255)); }
        }

        /// <summary>Shows waiting memos one after another. They never stop the clock.</summary>
        public void Tick(bool visible)
        {
            if (shown == null && queue.Count > 0 && visible)
            {
                shown = queue.Dequeue(); while (shown.read && queue.Count > 0) shown = queue.Dequeue(); if (shown.read) { shown = null; return; } t = 0; Sound.Say(shown.urgent ? "bell" : "page", shown.urgent ? 0.6f : 0.8f); Ui.Clear(slip); Sheet(slip, shown.typed, 400, 190); var m = shown; var f = m.typed ? Type_ : Hand; var c = m.typed ? Black : Ink;
                var a = Ui.Label(slip, m.subject, 19, TextAnchor.UpperLeft, c); a.font = f; a.fontStyle = FontStyle.Bold; a.Pin(0, 1, 18, -15, 340, 27); a.verticalOverflow = VerticalWrapMode.Truncate; a.resizeTextForBestFit = true; a.resizeTextMinSize = 11; a.resizeTextMaxSize = 19; var b = Ui.Label(slip, m.body, 15, TextAnchor.UpperLeft, c); b.font = f; b.verticalOverflow = VerticalWrapMode.Truncate; b.Pin(0, 1, 18, -46, 364, 92); var who = Ui.Label(slip, m.from, 14, TextAnchor.LowerRight, c); who.font = f; who.Pin(0, 0, 18, 12, 230, 24);
                Ui.Button(slip, "quit", () => "Put aside. It stays in the inbox", () => shown = null, 26).Root.transform.Pin(1, 1, -6, -6, 26, 26); Ui.Button(slip, "mail", () => "Read it in the inbox", () => { shown = null; app.OpenInbox(m); }, 36).Root.transform.Pin(1, 0, -56, 10, 36, 36); Ui.Button(slip, "right", () => "Go there", () => { m.read = true; shown = null; app.Follow(m); }, 36).Root.transform.Pin(1, 0, -14, 10, 36, 36);
            }
            bool on = shown != null && visible; if (slip.gameObject.activeSelf != on) slip.gameObject.SetActive(on); if (!on) return; t += Time.unscaledDeltaTime; float e = Mathf.Clamp01(t / 0.35f); e = 1 - (1 - e) * (1 - e); slip.anchoredPosition = new Vector2(Mathf.Lerp(420, -14, e), 16); slip.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-8, -1.2f, e)); if (t > (shown.urgent ? 14 : 8)) shown = null;
        }

        /// <summary>The inbox: all messages on the left, the chosen one as a sheet of paper on the right.</summary>
        public void Open(Memo m)
        {
            var d = app.Dialog("Messages", 1180, 760); var all = Sim.S.memos; const int per = 9; if (m == null) m = all.FindLast(x => !x.read) ?? (all.Count > 0 ? all[all.Count - 1] : null); if (m == null) { Ui.Label(d, "No messages yet", 19, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 0.5f, 0, 0, 500, 40); return; } m.read = true; int at = all.Count - 1 - all.IndexOf(m); from = at / per * per;
            for (int i = 0; i < per; i++)
            {
                int k = all.Count - 1 - from - i; if (k < 0) break; var x = all[k]; bool closed = x.ongoing && x.solved >= 0; var b = Gui.Action(d, Icon(x.kind), $"{(x.read ? "" : "<b>")}{x.subject}{(x.read ? "" : "</b>")}\n<size=13><color=#9ea4b2>{Sim.DateText(x.day)}, {x.from}{(closed ? ", settled" : "")}</color></size>", () => closed ? "Settled on " + Sim.DateText(x.solved) : x.ongoing ? "Still open" : "Read", () => Open(x), 500, 60); b.Label.fontSize = 16; b.Root.transform.Pin(0, 1, 24, -68 - i * 66, 500, 60); b.On = x == m; if (x.ongoing) b.SetBadge(closed ? "check" : "alert");
            }
            if (from > 0) { var x = all[all.Count - from]; Ui.Button(d, "left", () => "Newer", () => Open(x), 40).Root.transform.Pin(0, 0, 220, 20, 40, 40); } if (all.Count - 1 - from - per >= 0) { var x = all[all.Count - 1 - from - per]; Ui.Button(d, "right", () => "Older", () => Open(x), 40).Root.transform.Pin(0, 0, 280, 20, 40, 40); }
            var p = Ui.Node(d, "Sheet").Pin(0, 1, 556, -76, 590, 560); Sheet(p, m.typed, 590, 560); p.localRotation = Quaternion.Euler(0, 0, m.typed ? 0.4f : -1.1f); var f = m.typed ? Type_ : Hand; var c = m.typed ? Black : Ink;
            float y = 26; UnityEngine.UI.Text T(string s, int size, float h, TextAnchor a, FontStyle st = FontStyle.Normal) { var l = Ui.Label(p, s, size, a, c); l.font = f; l.fontStyle = st; l.supportRichText = false; l.Pin(0, 1, 36, -y, 518, h); return l; } if (m.typed) { T(Sim.S.company.ToUpperInvariant(), 18, 26, TextAnchor.MiddleLeft, FontStyle.Bold); T("MEMORANDUM", 16, 26, TextAnchor.MiddleRight); y += 34; }
            T(Sim.DateText(m.day), 17, 26, TextAnchor.MiddleRight); y += 40; var head = T(m.subject, 23, 60, TextAnchor.UpperLeft, FontStyle.Bold); y += head.preferredHeight + 20; var body = T(m.body, 19, 260, TextAnchor.UpperLeft); body.lineSpacing = 1.1f; y += body.preferredHeight + 34; T(m.from, 19, 30, TextAnchor.MiddleRight); if (m.ongoing && m.solved >= 0) { y += 36; T("Settled on " + Sim.DateText(m.solved), 16, 26, TextAnchor.MiddleLeft); }
            var go = Gui.Action(d, "right", "Go there", () => "Opens the place this message is about", () => app.Follow(m), 220, 52); go.Root.transform.Pin(1, 0, -34, 26, 220, 52); go.On = true; bool unread = Sim.UnreadMemos > 0; var r = Gui.Action(d, "check", "Mark all as read", () => "Clears the counter", () => { foreach (var x in all) x.read = true; Open(m); }, 220, 52); r.Root.transform.Pin(1, 0, -270, 26, 220, 52); r.Enabled = unread;
        }
        static string Icon(string kind) => kind == "route" ? "unplug" : kind == "crew" ? "worker" : kind == "parts" ? "crate" : kind == "money" ? "money" : kind == "tools" ? "tools" : kind == "research" ? "research" : kind == "ready" ? "design" : kind == "sales" ? "market" : kind == "office" ? "desk" : kind == "world" ? "world" : kind == "engine" ? "engine" : kind == "quality" ? "wrench" : kind == "contract" ? "doc" : "mail";
    }
}
