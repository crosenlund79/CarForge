using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>What owners bring back, from which months and stations it comes, and what can be done about it.</summary>
    public class QualityPage : PageView
    {
        public QualityPage(GameApp app) : base(app, "Quality") { }
        int pick; public void Pick(CarModel m) { pick = m.id; Refresh(); }
        static readonly Color[] CauseColor = { new Color32(120, 128, 146, 255), new Color32(214, 160, 60, 255), new Color32(214, 92, 76, 255), new Color32(76, 148, 214, 255), new Color32(150, 116, 220, 255) }; static readonly string[] AreaIcon = { "springs", "seat", "engine", "wheel", "shine" };

        List<CarModel> Listed() { var l = S.models.FindAll(m => m.maker == 0 && m.sold > 0 && (m.status == ModelStatus.Ready || S.day - m.ended < 1800)); l.Sort((a, b) => a.status != b.status ? a.status.CompareTo(b.status) : b.id.CompareTo(a.id)); return l; }
        protected override string Key() { string k = pick + "|" + S.day / 3 + "|" + S.incidents.Count; foreach (var m in Listed()) { k += $"|{m.id}{m.held}{m.studied}"; foreach (var f in m.flaws) k += $"{f.known}{f.cured}{f.recall}{f.cured > S.day}"; } foreach (var q in S.inquiries) k += "q" + q.model; return k + S.care.Count; }

        protected override void Build()
        {
            var list = Listed(); if (list.Count == 0) { var e = Card(380, 200, 800, 170, "No car on the road yet"); Text(e, 20, 56, 760, 90, "Once owners drive your cars, this page collects what breaks, when those cars were built and which station worked on them.", 17, TextAnchor.UpperLeft, Ui.Dim); return; }
            var m = list.Find(x => x.id == pick) ?? list[0]; pick = m.id; var left = Card(0, 0, 330, 860, "Our cars on the road"); var area = Gui.Scroll(left, "quality", 0, 48, 328, 806, new Vector2(324, list.Count * 98)); float y = 0;
            foreach (var item in list)
            {
                var o = item; var b = Ui.Button(area, null, () => $"{o.sold:N0} sold, {o.claims:N0} repairs so far", () => { pick = o.id; Refresh(); }, 80); b.Picture.enabled = false; b.Root.transform.Pin(0, 1, 8, -y, 308, 92); b.On = o == m; Car(b.Root.transform, 4, 6, 116, 80, o.design, 16); bool bad = o.flaws.Exists(f => f.known && f.recall < 0 && (f.cured < 0 || f.cars > 0));
                Ui.Label(b.Root.transform, $"{o.name}\n<color=#9ea4b2>{Recent(o) * 100:0} repairs per 100 cars{(o.status == ModelStatus.Retired ? "\nno longer built" : o.held ? "\n</color><color=#f0b43c>held back" : "")}</color>", 14).Pin(0, 0.5f, 126, 0, 150, 84); if (bad) Ui.Picture(b.Root.transform, Icons.Get("alert")).Pin(1, 1, -6, -6, 28, 28); y += 98;
            }
            Months(m); Reasons(m); Remedies(m); Accidents(m);
        }
        float Recent(CarModel m) => CompanySim.ClaimRate(m);

        /// <summary>Repairs per hundred cars by the month those cars were built in: a bad batch stands out, a weak design does not go away.</summary>
        void Months(CarModel m)
        {
            var c = Card(344, 0, 700, 316, $"{m.name}: repairs by month of building"); const int n = 24; int last = m.log.Count > 0 ? m.log[m.log.Count - 1].month : Sim.Month, first = last - n + 1; float top = 40, high = 186; var rate = new float[n]; var built = new int[n]; for (int i = 0; i < n; i++) { rate[i] = Sim.FaultRate(m, first + i, out built[i]); top = Mathf.Max(top, rate[i]); } top = Mathf.Ceil(top / 20) * 20; const float x0 = 56, y0 = 254, bw = 25.5f; var faults = Sim.FaultsOf(m);
            for (int g = 0; g <= 2; g++) { float gy = y0 - high * g / 2; Gui.Fill(c, x0, -gy, n * bw, 1, new Color(1, 1, 1, 0.09f)); Text(c, 8, gy - 10, 42, 20, $"{top * g / 2:0}", 13, TextAnchor.MiddleRight, Ui.Dim); }
            for (int i = 0; i < n; i++)
            {
                int month = first + i; if (built[i] == 0) continue; float at = y0; for (int k = 0; k < 5; k++) { int count = 0; foreach (var t in faults) if (t.month == month && t.cause == k) count += m.studied >= 0 ? t.studied : 0; float h = high * 100f * count / built[i] / top; if (h < 0.5f) continue; Gui.Fill(c, x0 + i * bw + 3, -(at - h), bw - 6, h, CauseColor[k]); at -= h + 1; }
                float rest = high * rate[i] / top - (y0 - at); if (rest > 1) Gui.Fill(c, x0 + i * bw + 3, -(at - rest), bw - 6, rest, new Color32(68, 74, 92, 255)); int ii = i; var hit = Gui.Fill(c, x0 + i * bw, -(y0 - high), bw, high, Color.clear); Hover(hit, () => $"<b>{Sim.MonthText(month)}</b>\n{built[ii]} built, {rate[ii]:0} repairs per 100 cars so far");
            }
            if (Array.TrueForAll(built, v => v == 0)) Text(c, 80, 120, 580, 50, "None built in these months, or before the records by month began", 15, TextAnchor.MiddleCenter, Ui.Dim);
            for (int i = 0; i < n; i += 6) Text(c, x0 + i * bw - 4, y0 + 2, 150, 20, Sim.MonthText(first + i), 12, TextAnchor.MiddleLeft, Ui.Dim); Text(c, 56, 284, 620, 24, "Repairs per 100 cars. Cars built lately have had little time to break down", 13, TextAnchor.MiddleLeft, Ui.Dim);
        }

        void Reasons(CarModel m)
        {
            var c = Card(344, 330, 700, 530, "What breaks, and why"); var faults = Sim.FaultsOf(m); var area = new int[5]; var cause = new int[5]; int all = 0, known = 0; foreach (var t in faults) { area[t.area] += t.count; all += t.count; cause[t.cause] += t.studied; known += t.studied; }
            if (all == 0) { Text(c, 20, 56, 640, 40, "No repairs so far", 17, TextAnchor.MiddleLeft, Ui.Dim); } float y = 50; int most = 1; foreach (int v in area) most = Mathf.Max(most, v);
            for (int i = 0; i < 5; i++) { Ui.Picture(c, Icons.Get(AreaIcon[i])).Pin(0, 1, 18, -y, 26, 26); Text(c, 54, y, 220, 28, CompanySim.Areas[i], 15); Gui.Fill(c, 280, -y - 7, 330, 14, Gui.Dark); if (area[i] > 0) Gui.Fill(c, 280, -y - 7, 330f * area[i] / most, 14, new Color32(150, 158, 178, 255)); Text(c, 620, y, 60, 28, $"{area[i]}", 15, TextAnchor.MiddleRight); y += 33; }
            y += 12; var q = Sim.InquiryOf(m); Text(c, 18, y, 420, 34, known == 0 ? "Owners tell us what broke, not why" : $"Reasons, for the {known} of {all} repairs looked into", 16, TextAnchor.MiddleLeft, Ui.Dim);
            if (q != null) Live(c, 430, y, 252, 38, () => Sim.InquiryOf(m) is Inquiry now ? $"Being investigated, {Mathf.Ceil(now.left / Sim.InquirySpeed):0} days" : "Report on its way", 15, TextAnchor.MiddleRight, Ui.Accent); else { var b = Do(c, 440, y, 242, "eye", $"Investigate  {Gui.Money(Sim.InquiryCost(m))}", () => $"Engineers take worn cars apart. Finds hidden weaknesses and the stations that worked carelessly\nAbout {14 / Sim.InquirySpeed:0} days", () => Try(Sim.Investigate(m), "The investigation has begun"), 38); b.Label.fontSize = 15; b.On = all > 5 && known < all * 0.6f; }
            y += 50; if (known > 0) { most = 1; foreach (int v in cause) most = Mathf.Max(most, v); for (int i = 0; i < 5; i++) { Gui.Fill(c, 22, -y - 5, 18, 18, CauseColor[i]); Text(c, 54, y, 300, 28, CompanySim.CauseNames[i], 15); Gui.Fill(c, 360, -y - 7, 250, 14, Gui.Dark); if (cause[i] > 0) Gui.Fill(c, 360, -y - 7, 250f * cause[i] / most, 14, CauseColor[i]); Text(c, 620, y, 60, 28, $"{cause[i]}", 15, TextAnchor.MiddleRight); y += 31; } }
            y = 452; var line = Sim.WorstStation(m, out int bad); if (line != null)
            {
                int id = 0, best = 0; var n = new Dictionary<int, int>(); foreach (var t in faults) if (t.cause >= 3 && t.studied > 0 && t.month > Sim.Month - 14 && t.station != 0) { n.TryGetValue(t.station, out int k); n[t.station] = k + t.studied; if (n[t.station] > best) { best = n[t.station]; id = t.station; } } int left = Sim.CareLeft(id); Text(c, 18, y, 410, 60, $"Most careless work: the {line}, {bad} repair{(bad == 1 ? "" : "s")} in a year", 15);
                if (left > 0) Text(c, 440, y, 242, 40, $"Improved, holds {left / 30} more months", 14, TextAnchor.MiddleRight, Ui.Good); else { var b = Do(c, 440, y + 6, 242, "tools", $"Improve work  {Gui.Money(Sim.CareCost)}", () => "New jigs, gauges and instruction: half the faults for a year. The station stands still for two days", () => Try(Sim.CorrectProcess(id), "The station is being set right"), 40); b.Label.fontSize = 15; }
            }
            else Text(c, 18, y, 640, 50, "An inspection station finds most faults before a car leaves. Skill, a careful pace and gauges prevent them", 14, TextAnchor.MiddleLeft, Ui.Dim);
        }

        void Remedies(CarModel m)
        {
            var c = Card(1058, 0, 502, 560, "What we can do"); float y = 50; var flaws = Sim.KnownFlaws(m); if (flaws.Count == 0) { Text(c, 18, y, 466, 48, m.studied < 0 ? "No weakness of the design is known. Only an investigation can tell" : Sim.FaultsOf(m).Exists(t => t.cause == 2 && t.studied > 0) ? "No single part is to blame: engine and frame strain each other. The next generation needs parts that suit better" : "No weakness of the design is known", 15, TextAnchor.UpperLeft, Ui.Dim); y += 54; }
            foreach (var item in flaws)
            {
                var f = item; bool ready = f.cured >= 0 && f.cured <= S.day; Ui.Picture(c, Icons.Get("alert")).Pin(0, 1, 18, -y, 28, 28); Text(c, 54, y - 2, 430, 48, $"The {CompanySim.FlawName(f.slot)} can fail\n<color=#9ea4b2>{f.claims} cases so far, {f.cars:N0} cars sold with it</color>", 15);
                if (f.cured < 0) { var b = Do(c, 18, y + 50, 228, "design", $"Change part  {Gui.Money(Sim.CureCost(m, f))}", () => $"New drawings and tools. Cars built {CompanySim.CureDays} days from now are free of it, in every model with this part", () => Try(Sim.Cure(m, f), "The part is being changed"), 38); b.Label.fontSize = 14; b.On = true; } else Text(c, 18, y + 50, 228, 38, ready ? "New cars are free of it" : $"New part in {f.cured - S.day} days", 14, TextAnchor.MiddleLeft, Ui.Good);
                if (f.recall >= 0) Text(c, 256, y + 50, 230, 38, $"Cars called back in {Sim.MonthText(f.recall / 30)}", 14, TextAnchor.MiddleLeft, Ui.Good); else { var b = Do(c, 256, y + 50, 228, "wrench", $"Call back  {Gui.Money(Sim.RecallCost(m, f))}", () => $"Every owner gets the new part for nothing. Costs {Gui.Money(Sim.RecallCost(m, f))} for {f.cars:N0} cars, prevents most cases still to come and is well thought of" + (ready ? "" : "\n<color=#f0b43c>The part has to be changed for new cars first</color>"), () => Try(Sim.Recall(m, f), "The owners are being written to"), 38); b.Label.fontSize = 14; b.Enabled = ready; }
                y += 104; if (y > 330) break;
            }
            y = Mathf.Max(y, 150); void Act(string icon, string label, string tip, Action act, bool on = false) { var b = Do(c, 18, y, 466, icon, label, () => tip, act, 42); b.Label.fontSize = 15; b.On = on; y += 48; }
            if (m.status == ModelStatus.Ready) Act(m.held ? "play" : "pause", m.held ? "Build and sell it again" : "Hold the model back", m.held ? "Lines and dealers go on where they stopped" : "No new car is started or sold until further notice. Wages and rent go on", () => { Sim.Hold(m, !m.held); Refresh(); }, m.held);
            Act("wrench", $"General repair campaign  {Gui.Money(Sim.CampaignCost(m))}", "Every owner has the car put right for nothing, whatever is wrong with it. Expensive, but restores trust without knowing the reason", () => Try(Sim.RepairCampaign(m), "The campaign has begun")); Act("star", "Design the next generation", "Keeps what is good, replaces what is not. Parts that stay the same cost little to develop, but bring their weaknesses along", () => { App.Go(Page.Design); App.Design.Follow(m, true); });
            if (m.status == ModelStatus.Ready) Act("factory", "Inspection and lines", "Put an inspection station on the line, or set a careful pace", () => App.Go(Page.Factory)); int warranty = (int)(m.sold == 0 ? 0 : m.warranty / m.sold); Text(c, 18, 520, 466, 30, $"Free repairs have cost {Gui.Money(m.warranty)}, {Gui.Money(warranty)} for each car sold", 14, TextAnchor.MiddleLeft, Ui.Dim);
        }

        void Accidents(CarModel m)
        {
            var c = Card(1058, 574, 502, 286, "Accidents"); var l = S.incidents.FindAll(i => i.model == m.id); l.Reverse(); if (l.Count == 0) { Text(c, 18, 50, 466, 40, "None reported with this model", 15, TextAnchor.MiddleLeft, Ui.Dim); return; } float y = 46;
            foreach (var i in l) { if (y > 240) { Text(c, 18, y, 460, 24, $"and {l.Count - (int)((y - 46) / 48)} earlier", 14, TextAnchor.MiddleLeft, Ui.Dim); break; } var t = Text(c, 18, y, 466, 44, $"{Sim.DateText(i.day)}, {Sim.City(i.city).name}: {i.part} failed\n<color=#9ea4b2>{(i.harm == 0 ? "Nobody seriously hurt" : i.harm == 1 ? "People injured" : "One person lost their life")}, {Gui.Money(i.cost)} paid{(i.warned ? ". The weakness was known" : "")}</color>", 14); y += 48; }
        }
    }
}
