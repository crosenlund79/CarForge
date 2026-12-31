using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>Orders for many cars at once: what is asked, whether a model fits, and how far a signed order has come.</summary>
    public class ContractsPage : PageView
    {
        public ContractsPage(GameApp app) : base(app, "Contracts") { }
        protected override string Key() { string k = S.day / 5 + ""; foreach (var c in S.contracts) k += $"|{c.id}{c.state}{c.delivered}{c.first}"; foreach (var m in Sim.Own) k += $",{m.id}{m.status}"; return k; }

        protected override void Build()
        {
            var back = Do(Body, 1370, 0, 190, "market", "Buyers and cars", () => "Back to the market", () => App.Go(Page.Market), 38); back.Label.fontSize = 15; Text(Body, 0, 0, 1200, 38, "Orders for many cars at once. A fixed price and a date: finished cars go to signed orders first", 18, TextAnchor.MiddleLeft, Ui.Dim); var open = S.contracts.FindAll(c => c.state <= 1); open.Sort((a, b) => a.state != b.state ? b.state.CompareTo(a.state) : a.id.CompareTo(b.id));
            if (open.Count == 0) { var e = Card(0, 60, 1560, 150, "Nobody is asking at present"); Text(e, 20, 52, 1500, 70, "Post offices, cab owners, hotels and town councils look at the reputation of a maker, at its salesmen, and at whether a car suits their work. Offers arrive by letter.", 16, TextAnchor.UpperLeft, Ui.Dim); }
            for (int i = 0; i < open.Count && i < 6; i++) Offer(open[i], i % 3 * 524, 56 + i / 3 * 306); var old = S.contracts.FindAll(c => c.state > 1); old.Reverse(); float y = open.Count == 0 ? 230 : open.Count > 3 ? 674 : 370; var h = Card(0, y, 1560, 860 - y, "Earlier orders"); float ry = 46; int most = (int)((860 - y - 50) / 34); if (old.Count == 0) Text(h, 20, ry, 800, 30, "None yet", 15, TextAnchor.MiddleLeft, Ui.Dim);
            for (int i = 0; i < old.Count && i < most * 2; i++) { var c = old[i]; float x = 20 + i / most * 770, yy = ry + i % most * 34; var kind = Sim.ContractKind(c.kind); Ui.Picture(h, Icons.Get(c.state == 2 ? "check" : c.state == 3 ? "alert" : "wait")).Pin(0, 1, x, -yy, 26, 26); Text(h, x + 36, yy, 720, 28, $"{kind.name}, {Sim.City(c.city).name}: " + (c.state == 2 ? $"{c.quantity} {Sim.Model(c.model)?.name} delivered at {Gui.Money(c.price)}" : c.state == 3 ? $"{c.delivered} of {c.quantity} delivered, {Gui.Money(c.penalty)} paid for the rest" : $"{c.quantity} cars, not taken up"), 15, TextAnchor.MiddleLeft, c.state == 4 ? Ui.Dim : Ui.Ink); }
        }

        /// <summary>Whether the lines that build a model can keep the date, said before signing.</summary>
        string Pace(CarModel m, Contract o) { float cap = 0; foreach (var l in Sim.Line.Lines) if (l.Model == m.id && l.Into == 0) cap += Sim.LineCapacity(l, out _); float all = cap * o.days / 30; return cap <= 0 ? "<color=#f0b43c>No line builds it at present</color>" : all < o.quantity ? $"<color=#f0b43c>Our lines manage only about {all:0} in that time</color>" : $"Our lines can build about {all:0} in that time"; }
        void Offer(Contract o, float x, float y)
        {
            var c = Card(x, y, 512, 292); var kind = Sim.ContractKind(o.kind); Ui.Picture(c, Icons.Get(kind.icon)).Pin(0, 1, 16, -12, 34, 34); Text(c, 60, 8, 330, 42, $"{kind.name}\n<color=#9ea4b2><size=14>{Sim.City(o.city).name}</size></color>", 18); Text(c, 350, 8, 146, 42, $"{o.quantity} cars\n{Gui.Money(o.price)} each", 16, TextAnchor.MiddleRight); Text(c, 18, 54, 478, 40, kind.text, 13, TextAnchor.UpperLeft, Ui.Dim); float y0 = 98, px = 18; var m = Sim.Model(o.model);
            if (o.state == 1)
            {
                Car(c, 16, 100, 190, 110, m.design, 24); Live(c, 220, 104, 276, 60, () => $"{o.delivered} of {o.quantity} {m.name} delivered\n<color={(o.due - S.day < 40 ? "#f0b43c" : "#9ea4b2")}>{Mathf.Max(0, o.due - S.day)} days left, until {Sim.DateText(o.due)}</color>", 15, TextAnchor.UpperLeft); Gui.Fill(c, 220, -170, 270, 16, Gui.Dark); if (o.delivered > 0) Gui.Fill(c, 220, -170, 270f * o.delivered / o.quantity, 16, Ui.Accent);
                float cap = 0; foreach (var l in Sim.Line.Lines) if (l.Model == m.id && l.Into == 0) cap += Sim.LineCapacity(l, out _); Text(c, 18, 216, 478, 24, $"The lines can build about {cap:0} a month. If the date passes, {Gui.Money(Sim.Penalty(o))} is due", 13, TextAnchor.MiddleLeft, Ui.Dim); var f = Do(c, 18, 246, 230, "flag", "Every car goes here", () => "On: the showroom gets nothing until the order is filled. Off: one car always stays for other buyers", () => { o.first = !o.first; Refresh(); }, 36); f.Label.fontSize = 14; f.On = o.first; var s = Do(c, 260, 246, 234, "crate", "Parts and stock", () => "The stock target must leave room for these cars", () => App.Go(Page.Supplies), 36); s.Label.fontSize = 14; return;
            }
            foreach (var (v, icon, name) in new[] { (kind.reliability, "wrench", "Reliability"), (kind.cargo, "crate", "Load"), (kind.room, "room", "Room"), (kind.comfort, "seat", "Comfort"), (kind.finish, "shine", "Finish"), (kind.performance, "dial", "Speed"), (kind.economy, "purse", "Economy") }) if (v > 0) { Ui.Picture(c, Icons.Get(icon)).Pin(0, 1, px, -y0, 26, 26); var t = Text(c, px + 32, y0, 70, 26, $"{v * 100:0}", 17); Hover(t, () => $"{name}: at least {v * 100:0} of 100, by the standards of {Sim.Year}"); px += 100; }
            Text(c, 18, 130, 478, 24, $"Within {o.days / 30} months of signing. The offer stands {Mathf.Max(0, o.expires - S.day)} more days", 14, TextAnchor.MiddleLeft, Ui.Dim); int shown = 0; var own = Sim.Own.FindAll(q => q.status == ModelStatus.Ready); own.Sort((a, b) => (Sim.Unsuited(o, a) == null ? 0 : 1).CompareTo(Sim.Unsuited(o, b) == null ? 0 : 1));
            foreach (var item in own) { if (shown > 3) break; var q = item; string why = Sim.Unsuited(o, q); double cost = Sim.PartsCost(q) + Sim.LabourEstimate(q.design, q.grades); var b = Ui.Button(c, null, () => $"<b>{q.name}</b>\n" + (why ?? $"Suits them. Parts and wages {Gui.Money(cost)}, leaves {Gui.Money(o.price - cost)} a car\n{Pace(q, o)}\nClick to sign"), () => { if (why != null) App.Toast(why); else Try(Sim.Accept(o, q), $"Signed: {o.quantity} {q.name}"); }, 100); b.Picture.enabled = false; b.Root.transform.Pin(0, 1, 16 + shown * 122, -160, 118, 86); Car(b.Root.transform, 4, 4, 110, 62, q.design, 16); Ui.Label(b.Root.transform, q.name, 12, TextAnchor.LowerCenter).Pin(0.5f, 0, 0, 3, 112, 18); b.SetBadge(why == null ? "check" : "lock"); shown++; }
            if (shown == 0) Text(c, 18, 170, 470, 40, "No model is in production", 15, TextAnchor.MiddleLeft, Ui.Dim); var no = Do(c, 366, 252, 130, "trash", "Decline", () => "Another maker may take it", () => { Sim.Decline(o); App.Toast("Declined with thanks"); Refresh(); }, 32); no.Label.fontSize = 14; Text(c, 18, 254, 340, 28, "Choose the model that is to be delivered", 13, TextAnchor.MiddleLeft, Ui.Dim);
        }
    }

    /// <summary>The showroom of everything ever built: families, generations, dates and what became of them.</summary>
    public class HistoryPage : PageView
    {
        public HistoryPage(GameApp app) : base(app, "History") { }
        int maker, pick;
        protected override string Key() { int n = 0; foreach (var m in S.models) n += (int)m.status; return $"{maker}|{pick}|{S.models.Count}|{n}|{S.news.Count}|{S.books.Count}"; }

        protected override void Build()
        {
            float x = 0; for (int i = 0; i <= S.rivals.Count; i++) { int k = i; string name = i == 0 ? S.company : Sim.Data.rivals[i - 1].name; var b = Do(Body, x, 0, 214, null, name.Length > 24 ? name.Substring(0, 23) + "." : name, () => "Everything this maker has built", () => { maker = k; pick = 0; Refresh(); }, 38); b.Label.fontSize = 14; b.On = maker == i; x += 220; } var back = Do(Body, 1370, 0, 190, "news", "Newspapers", () => "The clippings", () => App.Go(Page.News), 38); back.Label.fontSize = 15;
            var all = S.models.FindAll(m => m.maker == maker && (m.launched >= 0 || m.built > 0)); if (all.Count == 0) { var e = Card(380, 260, 800, 140, "An empty showroom"); Text(e, 20, 52, 760, 60, "Every model the company builds will keep its place here, long after the last one has left the works.", 17, TextAnchor.UpperLeft, Ui.Dim); return; }
            var roots = new List<CarModel>(); foreach (var m in all) { var r = Sim.Root(m); if (!roots.Contains(r)) roots.Add(r); } roots.Sort((a, b) => a.id.CompareTo(b.id)); var c = Card(0, 52, 1016, 808, null); const float cw = 176, ch = 190; var area = Gui.Scroll(c, "history" + maker, 4, 8, 1008, 792, new Vector2(1000, roots.Count == 0 ? 10 : Rows(roots, all) * ch)); float y = 0; int col = 0; var chosen = all.Find(m => m.id == pick) ?? all[all.Count - 1]; pick = chosen.id;
            foreach (var r in roots)
            {
                var fam = Sim.Family(r).FindAll(all.Contains); if (col > 0 && col + fam.Count > 5) { col = 0; y += ch; } for (int i = 0; i < fam.Count; i++)
                {
                    if (col == 5) { col = 0; y += ch; } var m = fam[i]; float at = 10 + col * (cw + 20); var b = Ui.Button(area, null, () => $"<b>{m.name}</b>\n{Sim.Lineage(m)}", () => { pick = m.id; Refresh(); }, 100); b.Picture.enabled = false; b.Root.transform.Pin(0, 1, at, -y, cw, ch - 10); b.On = m == chosen; Car(b.Root.transform, 6, 4, cw - 12, 116, m.design, 24); if (m.status == ModelStatus.Retired) b.SetBadge("clock");
                    Ui.Label(b.Root.transform, $"{m.name}\n<color=#9ea4b2>{Years(m)}, {m.sold:N0} sold</color>", 13, TextAnchor.MiddleCenter).Pin(0.5f, 0, 0, 6, cw - 8, 48); if (i > 0 && col > 0) Ui.Label(area, m.generation > fam[i - 1].generation ? ">" : "+", 22, TextAnchor.MiddleCenter, Ui.Accent).Pin(0, 1, at - 20, -y - 70, 20, 30); col++;
                }
            }
            Plaque(chosen);
        }
        int Rows(List<CarModel> roots, List<CarModel> all) { int n = 1, col = 0; foreach (var r in roots) { int k = Sim.Family(r).FindAll(all.Contains).Count; if (col > 0 && col + k > 5) { n++; col = 0; } for (; k > 0; k--) { if (col == 5) { n++; col = 0; } col++; } } return n; }
        string Years(CarModel m) { int a = YearOf(m.firstBuilt >= 0 ? m.firstBuilt : m.launched), b = m.status == ModelStatus.Retired ? YearOf(m.ended >= 0 ? m.ended : m.lastBuilt) : 0; return b == 0 ? $"since {a}" : a == b ? $"{a}" : $"{a}-{b}"; }
        int YearOf(int day) => Sim.Data.startYear + (Sim.Data.startMonth - 1 + Mathf.Max(0, day) / 30) / 12;

        void Plaque(CarModel m)
        {
            var c = Card(1030, 52, 530, 808); Car(c, 15, 12, 500, 280, m.design, 64); Text(c, 20, 296, 490, 36, m.name, 26, TextAnchor.MiddleCenter); Text(c, 20, 330, 490, 26, Sim.Lineage(m), 15, TextAnchor.MiddleCenter, Ui.Dim); float y = 368; var r = Sim.Raw(m.design, m.grades, m.test); void L(string a, string b) { Text(c, 24, y, 200, 26, a, 15, TextAnchor.MiddleLeft, Ui.Dim); Text(c, 200, y, 306, 26, b, 15, TextAnchor.MiddleRight); y += 28; }
            if (m.firstBuilt >= 0) L("First built", Sim.DateText(m.firstBuilt)); else L("First shown", Sim.DateText(Mathf.Max(0, m.launched))); L("Last built", m.status != ModelStatus.Retired ? "still in production" : Sim.DateText(m.ended >= 0 ? m.ended : m.lastBuilt)); L("Built and sold", $"{m.built:N0} built, {m.sold:N0} sold"); L("Last price", Gui.Money(m.price)); L("Engine", (Sim.Engine(m.design.engine)?.Title ?? Sim.PartName(m.design.modules[(int)Slot.Engine])) + $", {r.Mph} mph"); string word = m.record > 0.8f ? "beloved" : m.record > 0.65f ? "trusted" : m.record > 0.48f ? "ordinary" : m.record > 0.3f ? "doubtful" : "notorious"; L("Its name on the road", $"{word}, {CompanySim.ClaimRate(m) * 100:0} repairs per 100 cars"); int hurt = S.incidents.FindAll(i => i.model == m.id).Count; if (hurt > 0) L("Accidents", $"{hurt}"); if (m.maker == 0) L("Earned over its life", Gui.Signed(m.revenue - m.partsSold - m.labourSold - m.warranty));
            y += 8; var news = S.news.FindAll(n => n.hasCar && n.caption.Contains($"The {m.name},")); news.Reverse(); foreach (var n in news) { if (y > 690) break; var item = n; var b = Gui.Action(c, "news", $"{n.headline}\n<color=#9ea4b2>{Sim.DateText(n.day)}</color>", () => "Read it", () => ((NewsPage)App.PageOf(Page.News)).Open(item), 490, 44); b.Label.fontSize = 13; b.Root.transform.Pin(0, 1, 20, -y, 490, 44); y += 48; }
            if (m.maker == 0) { var a = Do(c, 20, 752, 238, "design", "New variant", () => "The same car for other buyers: change what you like. Shared parts cost little to develop", () => { App.Go(Page.Design); App.Design.Follow(m, false); }, 42); a.Label.fontSize = 15; var b2 = Do(c, 272, 752, 238, "star", "Next generation", () => "A successor that carries the good name on", () => { App.Go(Page.Design); App.Design.Follow(m, true); }, 42); b2.Label.fontSize = 15; }
        }
    }
}
