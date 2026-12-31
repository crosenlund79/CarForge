using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>
    /// Engines of the company's own. On the left the engine works with its four stages, the people who are really there and
    /// the engines in hand; on the right the engine families, where they come from and what comes next.
    /// </summary>
    public class EnginesPage : PageView
    {
        public EnginesPage(GameApp app) : base(app, "Engines", false) { labels = Ui.Node(Root, "Stages"); labels.SetAsFirstSibling(); labels.anchorMin = labels.anchorMax = labels.pivot = Vector2.zero; for (int k = 0; k < 4; k++) { var b = Ui.Box(labels, "Stage").Pin(0, 0, 0, 0, 190, 50); b.pivot = new Vector2(0.5f, 0); b.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; tags[k] = b; tagText[k] = Ui.Label(b, "", 14, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 0, 0, 184, 46); } }
        readonly RectTransform labels; readonly RectTransform[] tags = new RectTransform[4]; readonly UnityEngine.UI.Text[] tagText = new UnityEngine.UI.Text[4]; float anim; bool old;
        static readonly string[][] Machines = { new[] { "ew_furnace", "ew_moulds" }, new[] { "ew_lathe", "ew_drill" }, new[] { "ew_stand" }, new[] { "ew_dyno" } };
        static readonly string[] Sources = { "Own works", "Contractor", "Both" }, SourceTips = { "Only our own works makes this engine. Cheapest for each engine, but the car line waits when it falls behind", "A contractor builds it to our drawings, for about the price of a bought engine. No machines or people needed", "Our own works first. When stocks run low, a contractor fills the gap" };

        protected override string Key() { string k = $"{S.shop.Count}|{old}|{S.applicants.Count}|{S.hall}|{Sim.Engineers}|"; foreach (var s in S.shop) k += s.level + (s.install > 0 ? "i" : ""); foreach (var e in S.engines) k += $"|{e.id}{e.status}{e.source}{e.keep}"; foreach (var w in S.workers) if (w.station < 0) k += "," + w.id + w.station; return k; }

        // ------------------------------------------------------------ the engine works

        public void Draw(float dt)
        {
            anim += dt; var c = App.Content; const int cw = 15, cd = 6; float w = cw * 2, d = cd * 2; var stage = App.Stage; stage.Zoom = Mathf.Clamp(Mathf.Floor(Screen.width * 0.60f / ((w + d) * 0.7072f * GameApp.FactoryDensity) * 2) / 2, 1, 5);
            stage.Centre = c.View.Project(new Vector3(w / 2, 0.8f, d / 2)) + new Vector2(Screen.width * 0.178f / stage.Scale, 10 / stage.Scale); stage.Begin(); stage.Draw(c.Hall(cw, cd, "concrete", new List<int>()), Vector3.zero); float k = ((RectTransform)App.UiRoot).rect.width / Screen.width, room = w / 4; bool works = S.shop.Count > 0;
            for (int n = 0; n < 4; n++)
            {
                float x0 = n * room; tags[n].gameObject.SetActive(works); if (n > 0) for (float z = d - 2.1f; z > d * 0.45f; z -= 4) Prop("of_wall", x0, z); if (!works) continue; var s = S.shop[n]; var crew = Sim.StageCrew(n); bool busy = S.shopUnits.Exists(u => u.stage == n && !u.done) && crew.Count > 0 && s.install <= 0; int wait = S.shopUnits.FindAll(u => u.stage == n && u.done).Count, person = 0;
                for (int i = 0; i < s.level; i++)
                {
                    float x = x0 + (i % 2 == 0 ? 2.0f : 5.4f), z = d - 2.1f - i / 2 * 3.3f; if (s.install > 0) { Prop("crates", x, z); continue; } Prop(Machines[n][i % Machines[n].Length], x, z); bool on = busy && i < Mathf.Max(1, (crew.Count + 1) / 2); if (on && n == 3 && c.Style.Density > 0) stage.Draw(c.Mist(0, (int)(anim * 5 + i) & 3), new Vector3(x + 0.9f, 0.9f, z)); if (on && n == 0) stage.Draw(c.Sparks((int)(anim * 12 + i * 3) % 6), new Vector3(x, 0.8f, z - 0.7f));
                    for (int p = 0; p < 2 && person < crew.Count; p++) { if (p == 1 && crew.Count <= s.level) break; stage.Draw(c.Worker(0, on ? (int)(anim * 3 + person * 1.7f) & 3 : 0, crew[person].founder), new Vector3(x - 0.7f + p * 1.4f, 0, z - 1.35f)); person++; }
                }
                if (n == 1) Prop("ew_shaft", x0 + room / 2, d - 0.5f); for (int i = 0; i < Mathf.Min(wait, 4); i++) Prop("ew_block", x0 + room - 0.9f, 1.0f + i * 1.0f);
                var at = stage.WorldToScreen(new Vector3(x0 + room / 2, 4.9f, d)) * k; tags[n].anchoredPosition = at + new Vector2(0, 4); int doing = S.shopUnits.FindAll(u => u.stage == n && !u.done).Count; tagText[n].text = $"{CompanySim.StageNames[n]}\n<color=#9ea4b2>{(s.install > 0 ? $"ready in {s.install:0} days" : crew.Count == 0 ? "nobody here" : $"{crew.Count} at work, {doing} in hand" + (wait > 0 ? $", {wait} waiting" : ""))}</color>";
            }
            if (works) { int stock = 0; foreach (var e in S.engines) stock += Sim.InStock(CompanySim.EngineKey(e.id)); for (int i = 0; i < Mathf.Min(8, Mathf.CeilToInt(stock / 2f)); i++) Prop("ew_rack", w - 1.0f - i % 2 * 2.1f, 1.0f + i / 2 * 1.5f); } else for (int i = 0; i < 3; i++) Prop("crates", 3 + i * 9, d - 2);
            stage.End(new Color(0.045f, 0.045f, 0.055f)); void Prop(string id, float x, float z) { if (c.PropInfo(id) != null) stage.Draw(c.Prop(id, 0), new Vector3(x, 0, z)); }
        }

        // ------------------------------------------------------------ stages and families

        protected override void Build()
        {
            const float x = 1010; if (S.shop.Count == 0)
            {
                var c = Card(x, 0, 550, 196, "An engine works of our own"); Text(c, 18, 40, 514, 66, "Castings, machining, assembly and a test bench beside the main hall. Engines made here cost little more than their material, but need machines, people and care.", 15, TextAnchor.UpperLeft, Ui.Dim); var why = Sim.ShopProblem; var b = Do(c, 18, 112, 300, "factory", $"Build it  {Gui.Money(Sim.ShopCost)}", () => why ?? "Four stages with one place each. Installing takes 12 days", () => Try(Sim.BuildShop(), "The engine works is being fitted out"), 48); b.On = why == null; if (why != null) Text(c, 18, 162, 514, 28, why, 14, TextAnchor.MiddleLeft, new Color32(240, 180, 60, 255));
            }
            else
            {
                var c = Card(x, 0, 550, 270, "The engine works"); var best = Newest(); Live(c, 200, 10, 332, 28, () => { float cap = Sim.ShopCapacity(best, out int slow); return cap <= 0 ? "cannot work yet" : $"up to {cap:0} a month, slowest: {CompanySim.StageNames[slow].ToLowerInvariant()}"; }, 15, TextAnchor.MiddleRight, Ui.Dim);
                for (int i = 0; i < 4; i++)
                {
                    int k = i; float y = 46 + i * 44; var st = S.shop[k]; Text(c, 18, y, 140, 38, CompanySim.StageNames[k], 16); Live(c, 158, y, 150, 38, () => { int n = Sim.StageCrew(k).Count; return n == 0 ? "<color=#f0b43c>nobody here</color>" : $"{n} at {S.shop[k].level} place{(S.shop[k].level > 1 ? "s" : "")}"; }, 15, TextAnchor.MiddleLeft, Ui.Dim);
                    Icon(c, 312, y, "minus", () => "Send one person away from here", () => { var l = Sim.StageCrew(k); if (l.Count > 0) { l[l.Count - 1].station = 0; Sim.RefreshCrew(); } }, 36);
                    var add = Icon(c, 352, y, "plus", () => { var w = Free(out bool hire); return w == null ? "Nobody is free and nobody is looking for work" : hire ? $"Hire {w.name} for {Gui.Money(Sim.Pay(w))} a month, skill {w.skill * 100:0}" : $"{w.name} is free, skill {w.skill * 100:0}"; }, () => { var w = Free(out bool hire); if (w == null) { App.Toast("Nobody is free and nobody is looking for work"); return; } if (Sim.StageCrew(k).Count >= S.shop[k].level * 2) { App.Toast("No more than two people fit at one place"); return; } if (hire) { var p = Sim.Hire(w); if (p != null) { App.Toast(p); return; } } Try(Sim.AssignStage(w, k), $"{w.name} works in the {CompanySim.StageNames[k].ToLowerInvariant()}"); }, 36);
                    var more = Do(c, 394, y, 138, "home", Gui.Money(Sim.StagePrice(k)), () => st.level >= CompanySim.MaxStageLevel ? "There is no room for more" : "One more place in this stage. Useful where it is the slowest", () => Try(Sim.EnlargeStage(k)), 36); more.Label.fontSize = 14; more.Enabled = st.level < CompanySim.MaxStageLevel;
                }
                Live(c, 18, 226, 514, 34, () => { var t = Sim.ShopTrouble(); return t == null ? $"{S.shopUnits.Count} engine{(S.shopUnits.Count == 1 ? "" : "s")} in hand" : $"<color=#f0b43c>{t}</color>"; }, 15);
            }
            float top = S.shop.Count == 0 ? 210 : 284; var box = Card(x, top, 550, 860 - top, "Our engines"); var dev = Sim.Developing; bool can = dev == null && Sim.Engineers > 0; var nw = Do(box, 330, 8, 204, "engine", "New engine", () => Sim.Engineers == 0 ? "An engineer is needed first. Engage one in the offices" : dev != null ? $"The {dev.Title} is still on the drawing board" : "Design an engine of your own", () => { if (can) NewEngine(Sim.Draft(Sim.EngineShapes()[0].id)); else if (Sim.Engineers == 0) App.Go(Page.Offices); else App.Toast($"The {dev.Title} comes first"); }, 38); nw.Label.fontSize = 16; nw.On = can && S.engines.Count == 0;
            var list = S.engines.FindAll(e => old || e.status != EngineStatus.Retired); list.Reverse(); if (S.engines.Count == 0) Text(box, 20, 60, 510, 90, "Every maker can buy the same engines. One of your own can suit your cars better, and gets better with every version. It takes an engineer, money and patience: the first version seldom beats what the trade offers.", 15, TextAnchor.UpperLeft, Ui.Dim);
            var area = Gui.Scroll(box, "engines", 0, 52, 548, 860 - top - 96, new Vector2(544, list.Count * 172)); float ey = 0; foreach (var item in list) { EngineCard(area, item, ey); ey += 172; }
            if (S.engines.Exists(e => e.status == EngineStatus.Retired)) { var t = Do(box, 18, 860 - top - 42, 250, "clock", old ? "Hide former engines" : "Show former engines", () => "Engines no longer made", () => { old = !old; Refresh(); }, 34); t.Label.fontSize = 14; }
        }
        OwnEngine Newest() => S.engines.FindLast(e => e.status == EngineStatus.Ready && e.source != 1);
        Worker Free(out bool hire) { hire = false; var w = S.workers.Find(p => !p.founder && p.station == 0 && !CompanySim.InOffice(p)); if (w != null) return w; hire = true; foreach (var a in S.applicants) if (w == null || a.skill > w.skill) w = a; return w; }

        void EngineCard(Transform on, OwnEngine e, float y)
        {
            var c = Card(8, y, 532, 164, null, on); var pic = App.PartPicture(e.shape, 96); Ui.Picture(c, pic.Color).Pin(0, 1, 12, -34, pic.Width, pic.Height); Text(c, 14, 4, 330, 28, e.Title, 18);
            string f = $"{e.hp:0} hp, {e.litres:0.0} litres, {e.weight:0} kg"; Text(c, 128, 32, 260, 24, f, 15); Gui.Meter(c, 128, -58, 230, "wrench", $"<b>Reliability {e.reliability * 100:0}</b>\nHidden weaknesses show themselves only on the road", e.reliability, $"{e.reliability * 100:0}"); Gui.Meter(c, 128, -80, 230, "purse", "<b>Economy</b>\nMore is better: 100 is an ordinary engine of its kind", Mathf.Clamp01(e.thrift / 1.6f), $"{e.thrift * 100:0}");
            if (e.status == EngineStatus.Developing) { var track = Gui.Fill(c, 128, -112, 384, 14, Gui.Dark); var fill = Gui.Fill(c, 128, -112, 2, 14, Ui.Accent); Live(c, 128, 128, 384, 28, () => { float part = 1 - e.devLeft / Mathf.Max(1, e.devTotal); fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(2, 384 * part), 14); return Sim.EngineSpeed <= 0 ? "<color=#f0b43c>Nobody is working on it. Engage an engineer</color>" : $"{(part < 0.6f ? "On the drawing board" : "On the test bench")}, {Mathf.Ceil(e.devLeft / Sim.EngineSpeed):0} days left"; }, 15); return; }
            if (e.status == EngineStatus.Retired) { Text(c, 128, 110, 384, 28, $"No longer made. {e.made:N0} were built", 15, TextAnchor.MiddleLeft, Ui.Dim); return; }
            var users = Sim.Own.FindAll(m => m.design.engine == e.id); var used = Text(c, 344, 6, 176, 24, users.Count == 0 ? "in no car yet" : $"in {users.Count} model{(users.Count > 1 ? "s" : "")}", 14, TextAnchor.MiddleRight, Ui.Dim); Hover(used, () => users.Count == 0 ? "Choose it as engine in the design office, for a car with an engine of this shape" : string.Join("\n", users.ConvertAll(m => m.name)));
            var stock = Live(c, 344, 34, 176, 66, () => $"{Sim.InStock(CompanySim.EngineKey(e.id))} in store\n{(e.source == 1 ? $"{Sim.OnOrder(CompanySim.EngineKey(e.id))} on order" : $"{e.madeMonth} made, {e.madeLast} last month")}\n{Gui.Money(Sim.EnginePrice(e, e.source == 1))} each", 14, TextAnchor.UpperRight, Ui.Dim); Hover(stock, () => $"Material for one made here: {Gui.Money(Sim.EnginePrice(e, false))}\nFrom a contractor: {Gui.Money(Sim.EnginePrice(e, true))}\nThe works keeps {Sim.EngineWant(e)} ready: as many as the models that use it keep in parts");
            for (int i = 0; i < 3; i++) { int k = i; var b = Do(c, 12 + i * 98, 118, 94, null, Sources[i], () => $"<b>{Sources[k]}</b>\n{SourceTips[k]}", () => { if (k != 1 && S.shop.Count == 0) { App.Toast("There is no engine works yet"); return; } e.source = k; Refresh(); }, 36); b.Label.fontSize = 13; b.On = e.source == k; }
            var up = Do(c, 312, 118, 134, "star", $"Mk {e.version + 1}", () => "Develop the next version: more power, less thirst, fewer repairs, simpler to make. It costs less than half of a new engine", () => { if (Sim.Developing != null) App.Toast($"The {Sim.Developing.Title} comes first"); else NewEngine(Sim.Draft(null, e)); }, 36); up.Label.fontSize = 15; up.Enabled = !S.engines.Exists(q => q.parent == e.id);
            Icon(c, 484, 118, "trash", () => "Stop making this engine", () => Try(Sim.RetireEngine(e), $"The {e.Title} is withdrawn"), 36); Icon(c, 448, 118, "design", () => "Design a car with this engine", () => { App.Go(Page.Design); App.Design.TakeEngine(e); }, 34);
        }

        // ------------------------------------------------------------ the drawing board

        /// <summary>A handful of decisions, with their consequences beside them.</summary>
        public void NewEngine(OwnEngine e)
        {
            var d = App.Dialog(e.parent == 0 ? "A new engine" : $"{e.name}: the next version", 1180, 760); var shapes = Sim.EngineShapes(); if (e.parent == 0) shapes.Sort((a, b) => Sim.Component(a.id).hp.CompareTo(Sim.Component(b.id).hp)); RectTransform right = null; float y = 76;
            Ui.Label(d, "Name", 15, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 28, -y, 120, 42); if (e.parent == 0) Gui.Input(d, e.name, "Name of the engine", v => e.name = v, 18).Pin(0, 1, 150, -y, 430, 42); else Ui.Label(d, e.Title, 20).Pin(0, 1, 150, -y, 430, 42); y += 56; var redo = new List<Action>();
            void Again() { foreach (var a in redo) a(); }
            if (e.parent == 0)
            {
                Ui.Label(d, "Built like", 15, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 28, -y, 120, 30); int rows = (shapes.Count + 4) / 5; for (int i = 0; i < shapes.Count; i++) { var m = shapes[i]; var c = Sim.Component(m.id); var b = Ui.Button(d, null, () => $"<b>{m.name}</b>\nFits cars that can carry an engine of this kind\nThe trade sells it with {c.hp:0} hp for {Gui.Money(Sim.PartPrice(m.id + ":1"))}", () => { e.shape = m.id; Again(); }, 80); b.Root.transform.Pin(0, 1, 150 + i % 5 * 88, -y - i / 5 * 78, 84, 74); var s = App.PartPicture(m.id, 58); b.SetPicture(s.Color, s.Width, s.Height, 58); redo.Add(() => b.On = e.shape == m.id); }
                y += rows * 78 + 12;
            }
            void Row(string label, string tip, string[] names, Func<int> now, Action<int> set, Func<int, string> tips) { var l = Ui.Label(d, label, 15, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 28, -y, 120, 40); l.raycastTarget = true; Ui.Tooltip(l, () => tip); float w = 434f / names.Length; for (int i = 0; i < names.Length; i++) { int k = i; var b = Gui.Action(d, null, names[i], () => tips(k), () => { set(k); Again(); }, w - 5, 40); b.Label.fontSize = 14; b.Root.transform.Pin(0, 1, 150 + i * w, -y, w - 5, 40); redo.Add(() => b.On = now() == k); } y += 50; }
            Row("Size", "Larger cylinders give more power, weigh more and drink more", new[] { "Small", "Smaller", "Normal", "Larger", "Large" }, () => Array.FindIndex(CompanySim.Sizes, v => Mathf.Abs(v - e.size) < 0.01f), k => e.size = CompanySim.Sizes[k], k => $"{CompanySim.Sizes[k] * 100:0} % of the usual size");
            Row("Tune", "What the engine is meant for", CompanySim.Tunes, () => e.tune, k => e.tune = k, k => k == 0 ? "For family cars and vans: thrifty and calm" : k == 1 ? "For any car" : "For fast and heavy cars: more power, more thirst, more wear");
            Row("Making", "How well it is built", CompanySim.Makes, () => e.make, k => e.make = k, k => k == 0 ? "Cheap and quickly made, but more repairs" : k == 1 ? "Ordinary care" : "Better bearings and closer fits: dearer, slower to make, more dependable");
            Row("Testing", "Time on the test bench before the first car gets one", new[] { "Short", "Normal", "Long" }, () => e.test, k => e.test = k, k => k == 0 ? "Quick and cheap. Hidden weaknesses go to the customers" : k == 1 ? "A few hundred hours" : "Until it breaks. Half as long again, and far fewer surprises");
            right = Ui.Box(d, "Figures", Gui.Dark).Pin(1, 1, -28, -76, 520, 560); redo.Add(() =>
            {
                Ui.Clear(right); Sim.Figure(e); var b = Sim.Component(e.shape); var last = Sim.Engine(e.parent); var pic = App.PartPicture(e.shape, 150); Ui.Picture(right, pic.Color).Pin(0.5f, 1, 0, -14, pic.Width, pic.Height); float ry = 176; Ui.Label(right, last != null ? "now / before" : "ours / bought", 14, TextAnchor.MiddleRight, Ui.Dim).Pin(1, 1, -20, -ry, 200, 24); ry += 26;
                void L(string icon, string name, string a, string o, int good, string tip) { Ui.Picture(right, Icons.Get(icon)).Pin(0, 1, 20, -ry, 26, 26); var l = Ui.Label(right, name, 16, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 56, -ry, 210, 28); l.raycastTarget = true; Ui.Tooltip(l, () => tip); Ui.Label(right, a, 17, TextAnchor.MiddleRight, good > 0 ? Ui.Good : good < 0 ? (Color)new Color32(240, 180, 60, 255) : Ui.Ink).Pin(1, 1, -120, -ry, 120, 28); Ui.Label(right, o, 16, TextAnchor.MiddleRight, Ui.Dim).Pin(1, 1, -20, -ry, 100, 28); ry += 34; }
                int C(float a, float o) => a > o * 1.01f ? 1 : a < o * 0.99f ? -1 : 0; float hp = last?.hp ?? b.hp, kg = last?.weight ?? b.weight, th = last?.thrift ?? b.thrift, re = last?.reliability ?? b.reliability; double buy = last != null ? Sim.EnginePrice(last, false) : Sim.PartPrice(e.shape + ":1");
                L("dial", "Power", $"{e.hp:0} hp", $"{hp:0}", C(e.hp, hp), "Speed and pulling power"); L("load", "Weight", $"{e.weight:0} kg", $"{kg:0}", -C(e.weight, kg), "A light engine makes every car faster and thriftier"); L("purse", "Economy", $"{e.thrift * 100:0}", $"{th * 100:0}", C(e.thrift, th), "Miles from a gallon, compared with an ordinary engine"); L("wrench", "Reliability", $"{e.reliability * 100:0}", $"{re * 100:0}", C(e.reliability, re), "Before hidden weaknesses, which only the road brings to light");
                L("money", "Made by us", Gui.Money(Sim.EnginePrice(e, false)), Gui.Money(buy), -C(Sim.EnginePrice(e, false), (float)buy), "Material for one engine. Wages, machines and rent come on top"); L("ship", "By a contractor", Gui.Money(Sim.EnginePrice(e, true)), last != null ? Gui.Money(Sim.EnginePrice(last, true)) : "", 0, "A contractor builds it to our drawings, without any machines of our own");
                ry += 4; float days = Sim.EngineSpeed <= 0 ? 0 : Sim.EngineDays(e) / Sim.EngineSpeed; Ui.Label(right, $"Development {Gui.Money(Sim.EngineCost(e))}, about {days:0} days" + (S.project != "" ? "\n<color=#f0b43c>The engineers also have research to do. Both go slower together</color>" : ""), 16, TextAnchor.UpperLeft).Pin(0, 1, 20, -ry, 480, 60);
            }); Again();
            var go = Gui.Action(d, "check", "Begin development", () => "The money is due now", () => { var p = Sim.DevelopEngine(e); if (p != null) { App.Toast(p); return; } App.Toast($"Work on the {e.Title} has begun"); App.CloseDialog(); Refresh(); }, 320, 56); go.On = true; go.Root.transform.Pin(1, 0, -28, 28, 320, 56);
        }
    }
}
