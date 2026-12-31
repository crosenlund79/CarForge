using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Game
{
    /// <summary>Drawing office: assemble a model from the 1908 catalogue, choose qualities, see who would buy it, approve it.</summary>
    public class DesignView
    {
        readonly GameApp app; readonly LabContent content; readonly RectTransform root, slots, options, sheet, bench; CompanySim Sim => app.Sim;
        readonly IconButton[] slotButtons = new IconButton[Catalog.SlotCount + 5]; int open = (int)Slot.Cabin; // after the visible parts: paint, springs, brakes, gearbox, electrics
        const int Step = 64, Size = 60; bool distant; static bool IsFit(int slot) => slot > Catalog.SlotCount;
        VehicleDefinition car = new VehicleDefinition(); int[] grades = { 1, 1, 1 }; int test = 1, price = 600; bool priceSet, dragging, next; int parent; float heading = 135; string error;
        PixelSprite sprite, plinth; string spriteKey = "", plinthKey = ""; float due; UnityEngine.UI.Text priceText; RectTransform figures;

        public DesignView(GameApp app)
        {
            this.app = app; content = app.Content; root = Ui.Node(app.UiRoot, "Design"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            slots = Ui.Box(root, "Slots").Pin(0, 1, 12, -80, 100, 908);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int k = i; slotButtons[i] = Ui.Button(slots, null, () => k == Catalog.SlotCount ? "<b>Paint</b>" : IsFit(k) ? $"<b>{CompanySim.FitNames[k - Catalog.SlotCount - 1]}</b>\n{Sim.PartName(Sim.Fitting(car, k - Catalog.SlotCount - 1))}" : $"<b>{Name((Slot)k)}</b>\n{content.Catalog.Get(car.modules[k]).name}", () => { open = k; BuildOptions(); }, Size);
                slotButtons[i].Root.transform.Pin(0.5f, 1, 0, -7 - i * Step, Size + 14, Size); if (IsFit(i)) slotButtons[i].Picture.texture = Icons.Get(new[] { "springs", "brakes", "gearbox", "electrics" }[i - Catalog.SlotCount - 1]);
            }
            options = Ui.Box(root, "Options").Pin(0, 1, 120, -80, 236, 100); sheet = Ui.Box(root, "Sheet").Pin(1, 1, -12, -80, 452, 986); bench = Ui.Box(root, "Bench").Pin(0.5f, 0, -46, 14, 1076, 118);
            root.gameObject.SetActive(false);
        }
        static string Name(Slot s) => s == Slot.Chassis ? "Frame" : s == Slot.Front ? "Bonnet" : s == Slot.Cabin ? "Coachwork" : s == Slot.Rear ? "Rear" : s == Slot.Engine ? "Engine" : s == Slot.Grille ? "Radiator" : s == Slot.Lamps ? "Lamps" : s == Slot.Bumper ? "Front bar" : "Wheels";

        public void Attach() { parent = 0; next = false; var p = content.Catalog.Data.presets[0]; car = content.Catalog.FromPreset(p); car.name = Fresh(p.name); grades = new[] { 1, 1, 1 }; test = 1; priceSet = false; var own = Sim.Own; if (own.Count > 0) { var m = own[own.Count - 1]; car = m.design.Clone(); car.name = Fresh(m.name); grades = (int[])m.grades.Clone(); } }
        string Fresh(string name)
        {
            int cut = name.LastIndexOf(' '); if (cut > 0 && int.TryParse(name.Substring(cut + 1), out _)) name = name.Substring(0, cut);
            string n = name; for (int k = 2; Sim.S.models.Exists(m => m.maker == 0 && m.name == n) || Sim.S.drafts.Exists(d => d.name == n); k++) n = $"{name} {k}"; return n;
        }
        public void Show(bool on) { root.gameObject.SetActive(on); if (on) Changed(); }
        public void Refresh() { if (root.gameObject.activeSelf) Changed(); }

        /// <summary>Opens an existing design as the starting point for a new one.</summary>
        public void Use(VehicleDefinition v, int[] g, string name) { parent = 0; next = false; car = v.Clone(); car.name = name; if (g != null) grades = (int[])g.Clone(); priceSet = false; Changed(); }
        /// <summary>Begins a variant or the next generation of a model.</summary>
        public void Follow(CarModel m, bool generation) { Use(m.design, m.grades, generation ? Next(m) : Fresh(m.name)); test = m.test; parent = m.id; next = generation; Changed(); }
        string Next(CarModel m) { string n = m.name; foreach (var r in new[] { " II", " III", " IV", " V", " VI" }) if (n.EndsWith(r)) n = n.Substring(0, n.Length - r.Length); string[] num = { "", " II", " III", " IV", " V", " VI" }; string full = n + num[Mathf.Min(5, m.generation)]; return Sim.S.models.Exists(x => x.maker == 0 && x.name == full) ? Fresh(n) : full; }
        /// <summary>Puts an engine of the company's own into the drawing, with a car around it that can carry it.</summary>
        public void TakeEngine(OwnEngine e) { content.Catalog.Install(car, content.Catalog.Get(e.shape)); car.engine = car.modules[(int)Slot.Engine] == e.shape ? e.id : 0; open = (int)Slot.Engine; Changed(); }
        void Changed() { var own = Sim.Engine(car.engine); if (own == null || own.shape != car.modules[(int)Slot.Engine] || own.status != EngineStatus.Ready) car.engine = 0; BuildOptions(); BuildSheet(); BuildBench(); spriteKey = ""; }

        void Picture(IconButton b, string module, int size) { var s = app.PartPicture(module, size); b.SetPicture(s.Color, s.Width, s.Height, size); }

        void BuildOptions()
        {
            for (int i = 0; i < Catalog.SlotCount; i++) { Picture(slotButtons[i], car.modules[i], 54); slotButtons[i].On = i == open; slotButtons[i].SetBadge(Sim.Access(car.modules[i]) == PartAccess.Available ? null : "research"); }
            for (int i = Catalog.SlotCount + 1; i < slotButtons.Length; i++) { slotButtons[i].On = i == open; slotButtons[i].SetBadge(Sim.Access(Sim.Fitting(car, i - Catalog.SlotCount - 1)) == PartAccess.Available ? null : "research"); }
            var pb = slotButtons[Catalog.SlotCount]; pb.Picture.texture = Texture2D.whiteTexture; pb.Picture.color = Palette.Hex(content.Catalog.Paint(car.paint).hex); pb.Picture.rectTransform.sizeDelta = new Vector2(44, 44); pb.On = open == Catalog.SlotCount;
            Ui.Clear(options); if (open == Catalog.SlotCount) { Paints(); return; } if (IsFit(open)) { FittingOptions(open - Catalog.SlotCount - 1); return; }
            var list = Sorted((Slot)open, out int later); Ui.Label(options, Name((Slot)open), 19, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -8, 200, 26); var mine = open == (int)Slot.Engine ? Sim.S.engines.FindAll(e => e.status == EngineStatus.Ready) : new List<OwnEngine>(); mine.Reverse(); int before = mine.Count; float full = (list.Count + before + 1) / 2 * 124, high = Mathf.Min(full, 7 * 124), foot = later > 0 || distant ? 44 : 0; options.sizeDelta = new Vector2(244, 48 + high + foot);
            if (foot > 0) { var more = Gui.Action(options, distant ? "eye" : "clock", distant ? "Hide later parts" : $"{later} later part{(later > 1 ? "s" : "")}", () => "Parts that belong to a later time or cannot be researched yet", () => { distant = !distant; BuildOptions(); }, 222, 36); more.Label.fontSize = 14; more.Root.transform.Pin(0, 0, 9, 7, 222, 36); }
            var area = Gui.Scroll(options, "parts" + open, 0, 40, 244, high, new Vector2(236, full)); int grade = grades[CompanySim.GradeGroup((Slot)open)];
            for (int i = 0; i < before; i++)
            {
                var e = mine[i]; string why = content.Catalog.WhyNot(car, content.Catalog.Get(e.shape)); var b = Ui.Button(area, null, () => $"<b>{e.Title}</b>, our own\n{e.hp:0} hp, {e.weight:0} kg, reliability {e.reliability * 100:0}, economy {e.thrift * 100:0}\n{Gui.Money(Sim.PartPrice(CompanySim.EngineKey(e.id)))} {(e.source == 1 ? "from the contractor" : "of material, made in our works")}" + (why == null ? "" : "\n<color=#f0b43c>Other parts change with it</color>"), () => TakeEngine(e), 106); b.Root.transform.Pin(0, 1, 9 + i % 2 * 111, -i / 2 * 124, 107, 120); Picture(b, e.shape, 78); b.Picture.rectTransform.anchoredPosition = new Vector2(0, 12); if (why != null) b.Picture.color = new Color(1, 1, 1, 0.45f);
                Ui.Label(b.Root.transform, e.Title, 13, TextAnchor.LowerCenter).Pin(0.5f, 0, 0, 5, 102, 20); b.On = car.engine == e.id; b.SetBadge("star");
            }
            for (int i = before; i < list.Count + before; i++)
            {
                var m = list[i - before]; string why = content.Catalog.WhyNot(car, m), swaps = null; if (why != null) { var n = content.Catalog.Install(car.Clone(), m)?.ConvertAll(Name); swaps = n == null ? "" : string.Join(", ", n); }
                var b = Ui.Button(area, null, () => $"<b>{m.name}</b>  {Gui.Money(Sim.PartPrice(m.id + ":" + grade))}\n{Facts(m)}{Study(m.id)}" + (why == null ? "" : $"\n<color=#f0b43c>{(swaps == "" ? "Cannot be combined with this car" : "Click to install; also changes: " + swaps.ToLowerInvariant())}</color>"), () => Install(m), 106);
                b.Root.transform.Pin(0, 1, 9 + i % 2 * 111, -i / 2 * 124, 107, 120); Picture(b, m.id, 84); b.Picture.rectTransform.anchoredPosition = new Vector2(0, 9);
                Ui.Label(b.Root.transform, Gui.Money(Sim.PartPrice(m.id + ":" + grade)), 15, TextAnchor.LowerCenter).Pin(0.5f, 0, 0, 5, 100, 20); b.On = car.modules[open] == m.id && (open != (int)Slot.Engine || car.engine == 0); if (why != null) { b.SetBadge("swap"); b.Picture.color = new Color(1, 1, 1, 0.45f); } if (Sim.Access(m.id) != PartAccess.Available) { b.SetBadge("research"); b.Picture.color = new Color(1, 1, 1, 0.5f); }
            }
        }

        /// <summary>Parts that fit and can be made come first, the newest on top; distant ones are left out unless asked for.</summary>
        List<ModuleDef> Sorted(Slot slot, out int later)
        {
            var l = new List<(ModuleDef m, int k)>(); later = 0; foreach (var m in content.Catalog.InSlot(slot))
            {
                bool can = Sim.Access(m.id) == PartAccess.Available, now = car.modules[(int)slot] == m.id; var t = Sim.TechFor(m.id); int year = t?.year ?? 1900; if (!can && !now && year > Sim.Year) { later++; if (!distant) continue; }
                l.Add((m, (can ? 0 : 10000) + (content.Catalog.WhyNot(car, m) == null ? 0 : 5000) - year + 2000));
            }
            l.Sort((a, b) => a.k != b.k ? a.k.CompareTo(b.k) : string.CompareOrdinal(a.m.id, b.m.id)); return l.ConvertAll(x => x.m);
        }

        /// <summary>Whether a part can be made today, and if not, what is needed.</summary>
        string Study(string part)
        {
            var t = Sim.TechFor(part); if (t == null || Sim.Knows(t.id)) return ""; string stop = Sim.ResearchProblem(t); return $"\n<color=#f0b43c>Must be developed first: {t.name}{(stop != null ? $" ({stop.ToLowerInvariant()})" : $", {Gui.Money(t.cost)}")}</color>";
        }

        void FittingOptions(int kind)
        {
            var list = Sim.Fittings(kind); options.sizeDelta = new Vector2(236, 48 + list.Count * 112); Ui.Label(options, CompanySim.FitNames[kind], 19, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -8, 200, 26); int grade = grades[kind >= 2 ? 1 : 0];
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i]; bool free = Sim.Access(c.id) == PartAccess.Available; var facts = new List<string>(); void F(string n, float v) { if (Mathf.Abs(v) > 0.01f) facts.Add($"{n} {(v > 0 ? "+" : "")}{v * 100:0}"); } F("reliability", c.reliability); F("comfort", c.comfort); F("pull", c.gear - 1); F("speed", c.performance); F("finish", c.finish); F("economy", c.thrift - 1);
                var b = Ui.Button(options, null, () => $"<b>{c.name}</b>  {Gui.Money(Sim.PartPrice(c.id + ":" + grade))}\n{c.tip}\n<color=#9ea4b2>{(facts.Count == 0 ? "The usual kind" : string.Join(", ", facts))}</color>{Study(c.id)}", () => { var fit = new string[CompanySim.FitNames.Length]; for (int f = 0; f < fit.Length; f++) fit[f] = Sim.Fitting(car, f); car.fittings = fit; car.fittings[kind] = c.id; Changed(); }, 100); b.Root.transform.Pin(0, 1, 9, -40 - i * 112, 218, 106); b.Picture.enabled = false;
                Ui.Label(b.Root.transform, $"{c.name}\n<size=14><color=#9ea4b2>{string.Join(", ", facts)}</color></size>", 16, TextAnchor.UpperLeft).Pin(0, 1, 10, -8, 200, 66); Ui.Label(b.Root.transform, Gui.Money(Sim.PartPrice(c.id + ":" + grade)), 15, TextAnchor.LowerLeft).Pin(0, 0, 10, 6, 120, 20); b.On = Sim.Fitting(car, kind) == c.id; if (!free) b.SetBadge("research");
            }
        }

        string Facts(ModuleDef m)
        {
            var c = Sim.Component(m.id); var l = new List<string>(); if (!string.IsNullOrEmpty(c.tip)) l.Add(c.tip); string f = "";
            void A(string s) => f += (f == "" ? "" : ", ") + s; if (c.hp > 0) A($"{c.hp:0} hp"); if (c.rated > 0) A($"carries {c.rated:0} hp safely"); A($"{c.weight:0} kg");
            void P(string n, float v) { if (Mathf.Abs(v) >= 0.02f) A($"{n} {(v > 0 ? "+" : "")}{v * 100:0}"); } if (m.Slot != Slot.Chassis) P("reliability", c.reliability); P("comfort", c.comfort); P("finish", c.finish); P("room", c.room); P("load", c.cargo); P("speed", c.performance); P("economy", c.thrift - 1); l.Add($"<color=#9ea4b2>{f}</color>"); return string.Join("\n", l);
        }

        void Install(ModuleDef m)
        {
            if (m.Slot == Slot.Engine) car.engine = 0;
            var changed = content.Catalog.Install(car, m); if (changed == null) { app.Toast("No car can be built with " + m.name); return; }
            if (changed.Count > 0) app.Toast("Also changed so that everything fits: " + string.Join(", ", changed.ConvertAll(Name)).ToLowerInvariant()); Changed();
        }

        void Paints()
        {
            var paints = content.Catalog.Data.paints; int rows = (paints.Length + 4) / 5; float block = 34 + rows * 44; options.sizeDelta = new Vector2(236, 2 * block + 16);
            for (int part = 0; part < 2; part++)
            {
                int which = part; float top = -8 - part * block; Ui.Label(options, part == 0 ? "Coachwork" : "Frame and wings", 17, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 1, 0, top, 200, 24);
                for (int i = 0; i < paints.Length; i++)
                {
                    var p = paints[i]; bool known = Sim.PaintKnown(p.id); string kind = p.tech == "" ? "Oil varnish: many coats, days of drying" : $"{Sim.Tech(p.tech).name}: {100 - p.work * 100:0} % less work in the paint shop" + (p.finish > 0 ? $", finish +{p.finish * 100:0}" : ""); var b = Ui.Button(options, null, () => $"<b>{p.name}</b>\n{kind}" + (known ? "" : $"\n<color=#f0b43c>Must be developed first: {Sim.Tech(p.tech).name}</color>"), () => { if (which == 0) car.paint = p.id; else car.paint2 = p.id; Changed(); }, 44); b.Root.transform.Pin(0, 1, 11 + i % 5 * 43, top - 28 - i / 5 * 44, 41, 42);
                    b.On = (part == 0 ? car.paint : car.paint2) == p.id; b.Picture.texture = Texture2D.whiteTexture; var c = Palette.Hex(p.hex); b.Picture.color = known ? c : new Color(c.r, c.g, c.b, 0.35f); b.Picture.rectTransform.sizeDelta = new Vector2(28, 28); if (!known) { b.SetBadge("lock"); b.Badge.rectTransform.sizeDelta = new Vector2(18, 18); }
                }
            }
        }

        // ------------------------------------------------------------ specification sheet

        double Cost => Sim.PartsCost(car, grades) + Sim.LabourEstimate(car, grades);
        void BuildSheet()
        {
            Ui.Clear(sheet); if (!priceSet) price = Mathf.RoundToInt((float)Cost * 1.55f / 10) * 10; var name = Gui.Input(sheet, car.name, "Name of the model", v => { car.name = v; }, 22); name.Pin(0, 1, 16, -14, 420, 46);
            float y = 72; void Row(string label, string tip, string[] names, Func<int, string> tips, int now, Action<int> set)
            {
                var l = Ui.Label(sheet, label, 16, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 18, -y, 116, 40); l.raycastTarget = true; Ui.Tooltip(l, () => tip);
                for (int i = 0; i < 3; i++) { int k = i; var b = Gui.Action(sheet, null, names[i], () => tips(k), () => { set(k); Changed(); }, 98, 38); b.Label.fontSize = 15; b.Root.transform.Pin(0, 1, 134 + i * 101, -y, 98, 38); b.On = i == now; } y += 43;
            }
            string[] gn = Array.ConvertAll(Sim.Data.grades, g => g.name);
            for (int g = 0; g < 3; g++) { int k = g; Row(CompanySim.GroupNames[g], k == 0 ? "Quality of frame and wheels" : k == 1 ? "Quality of the bought-in engine" : "Quality of body, trim, lamps and paint", gn, i => { var q = Sim.Data.grades[i]; return $"<b>{q.name}</b>\n{q.tip}\nCost {q.cost * 100:0} %, reliability {q.reliability * (k == 0 ? 60 : k == 1 ? 80 : 25):+0;-0;0}, faults while building {q.faults * 100:0} %"; }, grades[g], i => grades[k] = i); }
            Row("Testing", "Development before production starts. A design keeps its trial result for life", new[] { "None", "Road", "Endurance" }, i => { var t = Sim.Data.tests[i]; return $"<b>{t.name}</b>  {Gui.Money(Sim.TestCost(i))}, {t.days} days\n{t.tip}\nReliability {t.reliability * 100:+0;-0;0}\nGoes faster while the founder is off the shop floor, and with engineers"; }, test, i => test = i);
            figures = Ui.Node(sheet, "Figures").Pin(0, 1, 0, -y - 4, 452, 660); BuildFigures();
        }

        void BuildFigures()
        {
            Ui.Clear(figures); var r = Sim.Rate(car, grades, test); float y = 0; void M(string icon, string tip, float v, string t = null) { Gui.Meter(figures, 18, -y, 416, icon, tip, v, t); y += 25; } string used = $"\n<color=#9ea4b2>Measured against what buyers of {Sim.Year} are used to</color>";
            M("dial", $"<b>Performance</b>\n{r.Power:0} hp for {r.Weight:0} kg, about {r.Mph} mph" + used, r.Performance, r.Mph + " mph"); M("wrench", "<b>Reliability</b>\nHow long it runs without repair. Free repairs are paid by the maker", r.Reliability); M("seat", "<b>Comfort</b>" + used, r.Comfort); M("shine", "<b>Finish</b>\nLooks and workmanship" + used, r.Finish); M("room", "<b>Room</b>\nSpace for people and luggage" + used, r.Room); M("crate", "<b>Load</b>\nWhat it can carry and pull" + used, r.Cargo); M("purse", "<b>Economy</b>\nPetrol for every mile. Heavy cars and strong engines drink more" + used, r.Economy);
            string warn = r.Stress > 1.05f ? "The engine is too powerful for this frame and will wear it out" : r.Power / (r.Weight / 1000) < 13 ? "The car is heavy for its engine, which will be overworked" : null;
            var need = Sim.Locked(car); bool paint = Sim.PaintKnown(car.paint) && Sim.PaintKnown(car.paint2); if (!paint) warn = "This paint must be developed first"; if (need.Count > 0) warn = $"Not ready to build: {Sim.TechFor(need[0]).name.ToLowerInvariant()}{(need.Count > 1 ? $" and {need.Count - 1} more" : "")} must be developed first";
            Ui.Label(figures, warn ?? "Engine and frame suit each other", 15, TextAnchor.MiddleLeft, warn == null ? Ui.Dim : new Color32(240, 180, 60, 255)).Pin(0, 1, 18, -y, 420, 24); y += 27;
            double parts = Sim.PartsCost(car, grades), work = Sim.LabourEstimate(car, grades), repair = (14 + parts * 0.11) * Math.Max(0, 1 - r.Reliability) * 1.4; float days = Sim.WorkContent(car, grades) / Sim.DaySeconds;
            void L(string a, string b, string tip) { var n = Ui.Node(figures, a).Pin(0, 1, 18, -y, 416, 22); n.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; Ui.Tooltip(n, () => tip); Ui.Label(n, a, 16, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 0.5f, 0, 0, 300, 24); Ui.Label(n, b, 16, TextAnchor.MiddleRight).Pin(1, 0.5f, 0, 0, 200, 24); y += 22; }
            L("Parts", Gui.Money(parts), "At today's prices, before quantity discounts"); L("Wages", Gui.Money(work), $"About {days:0.#} days for one skilled person in the craft bay. The founder draws no wage"); float risk = Sim.FlawChance(car, grades, test); L("Free repairs, hidden weakness", $"{Gui.Money(repair)}, {risk * 100:0} %", "Average cost per car sold, from the reliability of the design. Building faults come on top.\nThe second figure is the chance that the design hides a weakness which only shows on the road. New parts, strained frames and short trials raise it; parts proved in earlier cars lower it");
            y += 6; var slider = Ui.Slider(figures, 20, 450, true, price / 10f, v => { price = (int)v * 10; priceSet = true; due = Time.unscaledTime + 0.08f; if (priceText != null) priceText.text = PriceLine(parts + work + repair); }); slider.Pin(0, 1, 18, -y - 32, 416, 26);
            priceText = Ui.Label(figures, PriceLine(parts + work + repair), 18).Pin(0, 1, 18, -y, 416, 28); y += 62;
            var f = Sim.Forecast(car, grades, test, price); float believed = 0.35f * r.Reliability + 0.65f * (0.5f * Sim.S.reputation / 100 + 0.5f * r.Reliability); float total = 0;
            for (int i = 0; i < f.Length; i++)
            {
                int seg = i; var s = Sim.Local(Sim.Home, i); total += f[i]; var n = Ui.Node(figures, s.id).Pin(0, 1, 18, -y, 416, 28); n.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear; Ui.Tooltip(n, () => $"<b>{s.name}</b>\n{s.tip}\nThey plan to spend about {Gui.Money(s.budget)}");
                Ui.Picture(n, Icons.Get(s.icon)).Pin(0, 0.5f, 0, 0, 24, 24); var why = Ui.Label(n, Sim.Reason(Sim.Home, seg, r, believed, price, 0), 14, TextAnchor.MiddleLeft, f[i] >= 0.5f ? Ui.Ink : Ui.Dim).Pin(0, 0.5f, 34, 0, 320, 28); why.verticalOverflow = VerticalWrapMode.Truncate; Ui.Label(n, $"{f[i]:0.0}", 17, TextAnchor.MiddleRight).Pin(1, 0.5f, 0, 0, 60, 28); y += 29;
            }
            L("Buyers a month at this price", $"about {total:0.#}", $"An estimate for all regions where the company sells, against today's competitors. {Sim.Aware(Sim.Home, 0) * 100:0} % of buyers in {Sim.Home.name} know the company; more will hear of it with every car sold"); y += 8;
            var t2 = Sim.Data.tests[test]; bool blocked = need.Count > 0 || !paint; float share = Sim.NewShare(car, grades, out var like); int fee = Sim.DevCost(car, grades, test); float span = Sim.DevDays(car, grades, test); var go = Gui.Action(figures, blocked ? "research" : "check", blocked ? "To research" : $"Approve  ({Gui.Money(fee)}, {span:0} days)", () => blocked ? "Some parts must be developed first. Keep the drawing with the button beside" : "Starts development. The design is then fixed; make a new model to change it" + (like == null ? "" : $"\n{(1 - share) * 100:0} % is shared with the {like.name}, which saves {Gui.Money(Sim.TestCost(test) - fee)}"), () => { if (blocked) app.Go(Page.Research); else Approve(); }, 286, 50); go.Root.transform.Pin(0, 1, 18, -y, 286, 50); go.On = true;
            Gui.Action(figures, "disk", "Keep", () => "Keep this drawing without developing it", SaveDraft, 124, 50).Root.transform.Pin(0, 1, 310, -y, 124, 50); y += 58; var from = Sim.Model(parent); if (from != null) for (int i = 0; i < 2; i++) { bool gen = i == 1; var b = Gui.Action(figures, gen ? "star" : "design", gen ? $"Follows {from.name}" : $"Variant of {from.name}", () => gen ? "The next generation: keeps half of the good or bad name. The older model can then be retired" : "A sister model beside the first one", () => { next = gen; BuildFigures(); }, 204, 34); b.Label.fontSize = 13; b.On = next == gen; b.Root.transform.Pin(0, 1, 18 + i * 212, -y, 204, 34); }
        }
        string PriceLine(double cost) => $"Price {Gui.Money(price)}   <color=#9ea4b2>leaves</color> {Gui.Signed(price - cost)} <color=#9ea4b2>per car</color>";

        void Approve()
        {
            string p = Sim.Release(car, grades, test, price, out var m, Sim.Model(parent), next); if (p != null) { app.Toast(p); return; }
            app.Toast($"The {m.name} is in development"); parent = 0; next = false; car = car.Clone(); car.name = Fresh(m.name); app.Go(Page.Company);
        }
        void SaveDraft()
        {
            if (string.IsNullOrWhiteSpace(car.name)) { app.Toast("Give the model a name first"); return; }
            Sim.S.drafts.RemoveAll(d => d.name == car.name); if (Sim.S.drafts.Count >= 8) { app.Toast("The drawer holds eight drawings. Throw one away first"); return; } Sim.S.drafts.Add(car.Clone()); app.Toast($"{car.name} kept in the drawer"); BuildBench();
        }

        /// <summary>Starting points: catalogue suggestions, own models and kept drawings.</summary>
        void BuildBench()
        {
            Ui.Clear(bench); var list = new List<(VehicleDefinition v, string tip, Action act, Action drop, bool far)>();
            foreach (var d in Sim.S.drafts.ToArray()) { var q = d; list.Add((d, $"<b>{d.name}</b>\nYour drawing", () => Use(q, null, q.name), () => { Sim.S.drafts.Remove(q); BuildBench(); }, false)); }
            for (int i = Sim.Own.Count - 1; i >= 0; i--) { var q = Sim.Own[i]; list.Add((q.design, $"<b>{q.name}</b>\nBase a new model on it", () => Follow(q, false), null, false)); }
            var presets = new List<(PresetDef p, VehicleDefinition v, int missing, int year)>(); foreach (var p in content.Catalog.Data.presets) { var v = content.Catalog.FromPreset(p); var need = Sim.Locked(v); int year = 0; foreach (var id in v.modules) year = Mathf.Max(year, Sim.TechFor(id)?.year ?? 0); if (year <= Sim.Year + 1) presets.Add((p, v, need.Count, year)); } presets.Sort((a, b) => (a.missing > 0 ? 1 : 0) != (b.missing > 0 ? 1 : 0) ? (a.missing > 0 ? 1 : -1) : b.year.CompareTo(a.year));
            foreach (var x in presets) { var q = x; list.Add((q.v, $"<b>{q.p.name}</b>\nSuggestion to start from" + (q.missing > 0 ? $"\n<color=#f0b43c>{q.missing} part{(q.missing > 1 ? "s" : "")} still to be developed</color>" : ""), () => Use(q.v, null, Fresh(q.p.name)), null, q.missing > 0)); }
            float w = 8 + list.Count * 98; bench.sizeDelta = new Vector2(Mathf.Min(1076, w + 8), 118); var row = Gui.Scroll(bench, "bench", 4, 6, bench.sizeDelta.x - 8, 108, new Vector2(w, 104), true); float at = 6;
            foreach (var x in list)
            {
                var s = app.CarPicture(x.v, 16); var b = Ui.Button(row, null, () => x.tip, x.act, 80); b.Root.transform.Pin(0, 1, at, -2, 94, 98); float k = Mathf.Min(1, Mathf.Min(86f / s.Width, 84f / s.Height)); b.Picture.texture = s.Color; b.Picture.rectTransform.sizeDelta = new Vector2(s.Width * k, s.Height * k); if (x.far) { b.Picture.color = new Color(1, 1, 1, 0.5f); b.SetBadge("research"); }
                if (x.drop != null) Ui.Button(b.Root.transform, "trash", () => "Throw this drawing away", x.drop, 24).Root.transform.Pin(1, 1, -2, -2, 24, 24); at += 98;
            }
        }

        // ------------------------------------------------------------ stage

        public PixelSprite Plinth()
        {
            if (plinth != null && plinth.Alive && plinthKey == content.LookKey) return plinth; plinth?.Release(); plinthKey = content.LookKey; var items = new List<DrawItem>();
            foreach (var g in content.Meshes("gameplinth", new[] { "lathe oak p=-0.30,3.0;-0.06,3.0;0,2.92;0,0 seg=48 rot=0,0,90", "lathe brass p=0.0,2.80;0.012,2.80;0.012,2.72;0.0,2.72 seg=48 rot=0,0,90" })) items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            return plinth = content.Forge.Render(items, content.Palette, content.View, content.Style, Layers.Solid);
        }

        public void Tick()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null && !Gui.Typing) { if (kb.qKey.wasPressedThisFrame) heading += 45; if (kb.eKey.wasPressedThisFrame) heading -= 45; }
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) dragging = !Ui.PointerOverUi; if (!mouse.leftButton.isPressed) dragging = false; if (dragging) heading -= mouse.delta.ReadValue().x * 0.5f;
                float w = mouse.scroll.ReadValue().y; if (w != 0 && !Ui.PointerOverUi) app.Stage.Scale = Mathf.Clamp(app.Stage.Zoom + (w > 0 ? 1 : -1), 2, 8) * GameApp.StudioDensity;
                if (!Ui.PointerOverUi) app.WorldTip = "Drag to turn, wheel to zoom";
            }
            if (due > 0 && Time.unscaledTime > due && (mouse == null || !mouse.leftButton.isPressed)) { due = 0; BuildFigures(); }
            float h = Mathf.Repeat(content.View.Yaw + Mathf.Round(heading / 5) * 5, 360); string key = $"{car.Key}|{h:0}|{content.LookKey}";
            if (key != spriteKey || sprite == null || !sprite.Alive) { sprite?.Release(); spriteKey = key; sprite = content.VehicleOnce(car, AssemblyState.Finished, h, content.View, content.Style); }
            float u = Screen.width / 1920f / app.Stage.Scale; app.Stage.Centre = content.View.Project(new Vector3(0, 0.8f, 0)) + new Vector2(46 * u, -20 * u); app.Stage.Begin(); app.Stage.Draw(Plinth(), new Vector3(0, -0.02f, 0)); app.Stage.Draw(sprite, Vector3.zero); app.Stage.End(new Color(0.055f, 0.05f, 0.06f));
        }
    }
}
