using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Game
{
    /// <summary>
    /// The factory in two presentations of one simulation: Planning (angled top-down, grid and routes, no cars or people)
    /// for building, and Live (isometric) for watching and inspecting. The player draws a route; stations snap onto it.
    /// Building and checking a line work while the clock is paused.
    /// </summary>
    public class FloorView
    {
        enum Tool { Select, Route, Place, Move, Remove }
        readonly GameApp app; readonly LabContent content; readonly RectTransform root, marks, shop, detail, bar, strip;
        CompanySim Sim => app.Sim; FactorySim Line => app.Sim.Line;
        FloorPainter painter; Tool tool; StationDef placing; Station selected; ProductionLine line; Unit car; string detailKey = "", shopKey = "";
        Vector2 pan; float scale = 72, anim; bool active, world, panning, fit;
        public bool Planning { get; private set; } = false; bool overlays = true;
        readonly IconButton planButton, liveButton, overlayButton, routeButton, removeButton, undoButton, expandButton; readonly UnityEngine.UI.Text stats, neckText;
        readonly List<IconButton> palette = new List<IconButton>(); readonly List<StationDef> jobs = new List<StationDef>(); readonly List<IconButton> swaps = new List<IconButton>();
        ProductionLine extend; (int x, int z)? start; int startHeading = -1; readonly Stack<(ProductionLine line, int cells)> laid = new Stack<(ProductionLine, int)>(); string stripKey = ""; Station removing; (int, int) removingCell; float removeUntil;
        class LineCard { public ProductionLine Line; public UnityEngine.UI.Text Text; public IconButton Pause; public UnityEngine.UI.Image Frame; } readonly List<LineCard> cards = new List<LineCard>();
        class Mark { public RectTransform Root, Bar; public UnityEngine.UI.RawImage Icon; public UnityEngine.UI.Image Fill, Frame; public string Name; }
        readonly Dictionary<Station, Mark> shown = new Dictionary<Station, Mark>();

        public FloorView(GameApp app)
        {
            this.app = app; content = app.Content;
            root = Ui.Node(app.UiRoot, "Floor"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            marks = Ui.Node(root, "Marks"); marks.anchorMin = marks.anchorMax = marks.pivot = Vector2.zero;
            bar = Ui.Box(root, "Bar").Pin(0.5f, 1, 0, -80, 944, 68); float x = 10;
            IconButton T(string icon, Func<string> tip, Action act) { var b = Ui.Button(bar, icon, tip, act); b.Root.transform.Pin(0, 0.5f, x, 0, 52, 52); x += 58; return b; }
            liveButton = T("eye", () => "<b>Live</b>: watch the factory at work  [Tab]", () => SetPlanning(false));
            planButton = T("plan", () => "<b>Planning</b>: draw routes and place stations  [Tab]\nWorks while the clock is paused", () => SetPlanning(true));
            overlayButton = T("bottleneck", () => "Show or hide station status  [O]", () => overlays = !overlays); T("wip", () => "<b>Output of the works</b>\nWhat every line could build, what it does build and what holds it back", Output); x += 14;
            stats = Ui.Label(bar, "", 17).Pin(0, 0.5f, x, 0, 330, 56); x += 336; neckText = Ui.Label(bar, "", 17).Pin(0, 0.5f, x, 0, 330, 56);
            var hover = Ui.Node(bar, "NeckTip").Pin(0, 0.5f, x, 0, 330, 56); hover.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
            Ui.Tooltip(hover, () => "The step holding back the others: it hardly ever waits.\nAdd a person there, or open a second line");

            var defs = content.Factory.stations; shop = Ui.Box(root, "Shop").Pin(0, 1, 12, -80, 224, 70 + 5 * 104 + 176);
            routeButton = Gui.Action(shop, "route", "Draw route", () => "<b>Draw a production route</b>  [C]\nClick where the line begins, then click along the way to its doorway.\nStations are placed on the route afterwards and take its direction.\nStart at the end of a route to extend it", () => SetTool(tool == Tool.Route ? Tool.Select : Tool.Route), 205, 50); routeButton.Root.transform.Pin(0, 1, 9, -9, 205, 50);
            foreach (var basic in defs)
            {   // one tile for every job; newer equipment for the same job is reached with the small button on it
                if (basic.tech != "") continue; int i = jobs.Count; jobs.Add(basic); var b = Ui.Button(shop, null, () => { var d = jobs[i]; return $"<b>{d.name}</b>  {Gui.Money(Sim.PriceOf(d))}\n{d.tip}\n{Flow(d)}\n<color=#9ea4b2>{Work(d)}{(d.upkeep > 0 ? $"\nPower and oil {Gui.Money(d.upkeep * Sim.PriceLevel)} a month" : "")}</color>" + (Fits(d) ? "\n<color=#78cd82>Fits the chosen line next</color>" : ""); }, () => Begin(jobs[i]), 100);
                b.Root.transform.Pin(0, 1, 9 + i % 2 * 104, -65 - i / 2 * 104, 101, 100); b.Label = Ui.Label(b.Root.transform, "", 15, TextAnchor.LowerCenter).Pin(0.5f, 0, 0, 3, 96, 20); palette.Add(b);
                var c = Ui.Button(b.Root.transform, "swap", () => "Other equipment for the same job:\n" + string.Join("\n", Choices(jobs[i]).ConvertAll(d => $"{(d == jobs[i] ? "<b>" : "")}{d.name}{(d == jobs[i] ? "</b>" : "")}  {Gui.Money(Sim.PriceOf(d))}")), () => { var l = Choices(jobs[i]); jobs[i] = l[(l.IndexOf(jobs[i]) + 1) % l.Count]; if (tool == Tool.Place) SetTool(Tool.Select); shopKey = ""; }, 28); c.Root.transform.Pin(0, 1, 2, -2, 28, 28); swaps.Add(c);
            }
            undoButton = Ui.Button(shop, "undo", () => "Take up the stretch of route drawn last  [Z]", Undo, 50); undoButton.Root.transform.Pin(0, 1, 9, -65 - 5 * 104, 101, 46);
            removeButton = Gui.Action(shop, "trash", "Remove", () => "Remove a station, a doorway or a piece of route  [Del]", () => SetTool(tool == Tool.Remove ? Tool.Select : Tool.Remove), 101); removeButton.Root.transform.Pin(0, 1, 113, -65 - 5 * 104, 101, 46); Small(removeButton);
            expandButton = Gui.Action(shop, "home", "", ExpandTip, () => { var p = Sim.Expand(); app.Toast(p ?? $"Welcome to the {Sim.Hall.name.ToLowerInvariant()}. Routes and doorways kept their places at the walls"); if (p == null) fit = true; }, 205, 50); expandButton.Root.transform.Pin(0, 0, 9, 62, 205, 50); expandButton.Label.fontSize = 16;
            Ui.Label(shop, "Routes are free. Doorways and\nstations are paid for", 14, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 0, 0, 8, 210, 44);
            strip = Ui.Node(root, "Lines").Pin(0.5f, 0, 60, 14, 1240, 92);
            detail = Ui.Box(root, "Detail").Pin(1, 1, -12, -80, 330, 400); root.gameObject.SetActive(false);
        }
        static void Small(IconButton b) { b.Label.fontSize = 15; b.Picture.Pin(0, 0.5f, 5, 0, 24, 24); b.Label.Pin(0, 0.5f, 32, 0, 68, 44); }
        static string Work(StationDef d) { if (d.work.Length == 0) return "Needs no staff"; float t = 0; foreach (float w in d.workSeconds) t += w; return $"About {t / 3:0.#} days per ordinary car with one skilled person"; }

        /// <summary>All known equipment for one job, the simplest first.</summary>
        List<StationDef> Choices(StationDef d) { var l = Sim.Alternatives(d).FindAll(x => x.tech == "" || Sim.Knows(x.tech)); l.Add(d); l.Sort((a, b) => a.cost.CompareTo(b.cost)); return l; }

        /// <summary>What a station takes in, hands on and connects to.</summary>
        string Flow(StationDef d)
        {
            if (d.store > 0) return $"<color=#c8ccd8>Holds up to {d.store} cars between any two stations</color>"; var before = new List<string>(); var after = new List<string>(); foreach (var o in content.Factory.stations) { if (o.tech != "" || o.store > 0) continue; if (FactorySim.Follows(o, d) && o != d) before.Add(o.name.ToLowerInvariant()); if (FactorySim.Follows(d, o) && o != d) after.Add(o.name.ToLowerInvariant()); }
            string t = "Takes in: " + (d.In < 0 ? "parts from the stores" : FactorySim.StateNames[d.In]) + "\nHands on: " + (d.Out < 0 ? "cars to the yard" : FactorySim.StateNames[d.Out]);
            if (d.In >= 0) t += "\nComes after: " + string.Join(" or ", before); else if (d.Out >= 0) t += "\nBegins a line"; if (after.Count > 0) t += "\nLeads to: " + string.Join(" or ", after); return $"<color=#c8ccd8>{t}</color>";
        }
        /// <summary>Whether a station would close the first gap of the chosen line.</summary>
        bool Fits(StationDef d)
        {
            if (line == null || d.store > 0) return false; foreach (var i in line.Issues) if (i.Kind != "door" && i.Kind != "order") return i.Kind == "start" && i.Need == null ? d.In < 0 && i.Station != null && d.Out <= i.Station.Def.In : i.Need == AssemblyState.Rails ? d.In < 0 && d.Out >= 0 : d.In >= 0 && d.In == (int)i.Need.Value && d.Out > d.In; else if (i.Kind == "door") return d.Out < 0; return false;
        }
        string ExpandTip()
        {
            int n = Sim.S.hall + 1; if (n >= Sim.Data.halls.Length) return "These are the largest premises available"; var h = Sim.Data.halls[n];
            return $"<b>{h.name}</b>  {Gui.Money(Sim.HallCost(n))}\n{h.tip}\n{h.width * 2} x {h.depth * 2} m instead of {Sim.Hall.width * 2} x {Sim.Hall.depth * 2} m\nRent {Gui.Money(Math.Round(h.rent * Sim.Home.rent * Sim.PriceLevel))} a month instead of {Gui.Money(Sim.Rent)}";
        }

        /// <summary>Points the view at the current company after a new game or a load.</summary>
        public void Attach()
        {
            painter = new FloorPainter(content, app.Stage, Line) { IsFounder = (s, i) => { var c = Sim.CrewOf(s); return i < c.Count && c[i].founder; }, PlanColor = PlanColor, Ports = Ports, Doorways = true };
            foreach (var m in shown.Values) UnityEngine.Object.Destroy(m.Root.gameObject); shown.Clear(); Select((Station)null); line = null; laid.Clear(); for (int i = 0; i < jobs.Count; i++) while (jobs[i].tech != "") jobs[i] = Sim.Alternatives(jobs[i]).Find(x => x.tech == "") ?? jobs[i]; SetTool(Tool.Select); Planning = false; fit = true; shopKey = stripKey = "";
        }

        public void StoreScale(Page before) { if (world) { scale = app.Stage.Scale; world = false; } }
        public void Show(bool on, bool showWorld)
        {
            if (active && !on) SetTool(Tool.Select);
            active = on; root.gameObject.SetActive(on); if (!showWorld) return;
            content.Style.Density = GameApp.FactoryDensity; content.View = Planning && on ? ViewMode.TopDown : ViewMode.Isometric; if (!world) { app.Stage.Scale = scale; world = true; }
        }
        /// <summary>Changes the presentation only; the simulation is not touched.</summary>
        public void SetPlanning(bool on) { Planning = on; SetTool(Tool.Select); detailKey = ""; content.View = on ? ViewMode.TopDown : ViewMode.Isometric; }
        public void Fit() => fit = true;
        /// <summary>Esc: drops the current tool or selection. False when there was nothing to drop.</summary>
        public bool Cancel() { if (tool == Tool.Route && start != null) { start = null; extend = null; return true; } if (tool == Tool.Select && selected == null && car == null && line == null) return false; SetTool(Tool.Select); Select((Station)null); line = null; return true; }

        void SetTool(Tool t)
        {
            tool = t; start = null; extend = null; removing = null; if (t != Tool.Place) placing = null; routeButton.On = t == Tool.Route; removeButton.On = t == Tool.Remove;
            for (int i = 0; i < palette.Count; i++) palette[i].On = placing == jobs[i];
        }
        public void StartRoute() { SetPlanning(true); SetTool(Tool.Route); }
        void Begin(StationDef d) { bool same = placing == d; placing = same ? null : d; SetTool(same ? Tool.Select : Tool.Place); }
        public void Select(Station s) { selected = s; car = null; detailKey = ""; if (s != null) line = s.Line; }
        public void Select(ProductionLine l) { Select((Station)null); line = l; }
        static readonly string[] StatusIcon = { "pause", "work", "wait", "block", "unplug", "worker", "crate", "clock", "pause", "tools", "tools" };
        public string Explain(Station s)
        {
            switch (s.Status)
            {
                case StationStatus.Working: return s.Def.store > 0 ? $"{s.Store.Count} of {s.Def.store} places are taken" : "Working" + (s.Unit != null && CompanySim.NeedsCrew(s.Def) ? $" on a {Sim.Model(s.Unit.Model).name}" : "");
                case StationStatus.Starved: return "Waiting for the next car";
                case StationStatus.Blocked: return "Blocked: the next step has no room";
                case StationStatus.NotConnected: { if (s.Line == null) return FactorySim.IsDoor(s) ? Line.Lines.Exists(l => l.Door == s) ? "No finished cars can come here yet" : "No route ends here" : "Not on a production route"; foreach (var i in s.Line.Issues) if (i.Station == s) return i.Text; return s.Line.Issues.Count > 0 ? s.Line.Issues[0].Text : "The route is broken here"; }
                case StationStatus.Paused: return "Paused by you";
                case StationStatus.Retooling: return s.Setup > 0 ? $"Being set up for the {Sim.Model(s.Line.Model)?.name}: {DaysLeft(s):0.0} days left" : s.Line.Next != 0 ? $"Finishing the last cars before the change to the {Sim.Model(s.Line.Next)?.name}" : "Ready. Waiting for the other stations to be set up";
                case StationStatus.Installing: return $"New equipment is being installed: {Mathf.Max(0.1f, s.Install):0.0} days left";
                case StationStatus.NoWorker: return "Nobody works here";
                case StationStatus.NoOrder: return s.Line?.Model == 0 ? "No model is assigned to this line" : "The stock target is met";
                case StationStatus.NoParts when Sim.Missing(s) is var gone && gone.Count > 0 && Sim.EngineOf(gone[0]) is OwnEngine eng: return $"Waits for an engine: no {eng.Title} in the stores";
                case StationStatus.NoParts: { var l = Sim.Missing(s).ConvertAll(Sim.PartName); return "Out of parts" + (l.Count > 0 ? ": " + string.Join(", ", l) : ""); }
                default: return "Stopped";
            }
        }
        static float DaysLeft(Station s) => s.Setup / (s.Crew == 0 ? 1 : 1 + 0.5f * (s.Crew - 1));
        static bool Trouble(StationStatus s) => s == StationStatus.NoWorker || s == StationStatus.NoParts || s == StationStatus.NotConnected;
        Color PlanColor(Station s) => s == Line.Bottleneck() ? new Color(1, 0.25f, 0.2f, 0.75f) : Trouble(s.Status) ? new Color(1, 0.7f, 0.15f, 0.75f) : s.Status == StationStatus.Working ? new Color(0.35f, 0.9f, 0.45f, 0.6f) : new Color(0.75f, 0.8f, 0.9f, 0.5f);

        static readonly Color Joined = new Color(0.3f, 0.95f, 0.45f, 0.95f), Open = new Color(1, 0.25f, 0.2f, 0.95f);
        /// <summary>Green where the neighbouring step fits, red where something is missing.</summary>
        (Color, Color) Ports(Station s)
        {
            if (FactorySim.IsDoor(s)) return (Line.Routes.Exists(r => r.To == s && r.Valid) ? Joined : Line.Lines.Exists(l => l.Door == s) ? new Color(1, 0.7f, 0.2f, 0.95f) : Open, default);
            return (Line.Routes.Exists(r => r.To == s && r.Valid) ? Joined : Open, Line.Routes.Exists(r => r.From == s && r.Valid) ? Joined : Open);
        }

        // ------------------------------------------------------------ frame

        public void Tick(float dt)
        {
            anim += dt; var kb = Keyboard.current; var mouse = Mouse.current; var hall = Sim.Hall;
            if (fit)
            {   // the whole hall, in the space the panels leave free
                fit = false; pan = new Vector2(Line.Width, Line.Depth); float ui = Screen.height / 1080f; app.Stage.Scale = Planning ? Mathf.Min((Screen.width - 620 * ui) / (Line.Width * 2f + 3), (Screen.height - 330 * ui) / (Line.Depth * 2f + 5)) : Mathf.Min(Screen.width * 0.62f / ((Line.Width + Line.Depth) * 1.45f), Screen.height * 0.9f / ((Line.Width + Line.Depth) * 0.95f));
                app.Stage.Scale = Mathf.Clamp(Mathf.Floor(app.Stage.Zoom * 4 + 0.05f) / 4, 0.5f, 4) * GameApp.FactoryDensity; if (Planning) pan.x += 50 * ui / app.Stage.Scale;
            }
            if (active && kb != null && !Gui.Typing)
            {
                if (kb.tabKey.wasPressedThisFrame) SetPlanning(!Planning); if (kb.oKey.wasPressedThisFrame) overlays = !overlays;
                if (Planning)
                {
                    if (kb.cKey.wasPressedThisFrame) SetTool(tool == Tool.Route ? Tool.Select : Tool.Route); if (kb.zKey.wasPressedThisFrame) Undo(); if (kb.enterKey.wasPressedThisFrame && tool == Tool.Route) SetTool(Tool.Select);
                    if (kb.deleteKey.wasPressedThisFrame) { if (selected != null) Sell(selected); else SetTool(Tool.Remove); }
                }
                Shift(new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0)) * (Time.unscaledDeltaTime * 600f / app.Stage.Scale));
            }
            if (active && mouse != null)
            {
                bool press = mouse.rightButton.isPressed || mouse.middleButton.isPressed; if (press && !panning) panning = !Ui.PointerOverUi; else if (!press) panning = false;
                if (panning) Shift(-mouse.delta.ReadValue() / app.Stage.Scale);
                float w = mouse.scroll.ReadValue().y; if (w != 0 && !Ui.PointerOverUi) app.Stage.Scale = Mathf.Clamp(app.Stage.Zoom + (w > 0 ? 0.5f : -0.5f), 0.5f, 6) * GameApp.FactoryDensity;
            }
            if (selected != null && !Line.Stations.Contains(selected)) Select((Station)null); if (line != null && !Line.Lines.Contains(line)) { line = null; detailKey = ""; }
            content.Powered = Sim.Knows("moving"); painter.Stock = Mathf.Clamp(Mathf.CeilToInt((float)(Sim.PartsValue / (260 * Sim.PriceLevel))), 0, 14); painter.Dressing = hall.dressing; painter.Floor = hall.floor; bool plan = Planning && active; painter.Plan = plan; painter.Chosen = line; painter.Cars = painter.Workers = !plan;
            app.Stage.Centre = content.View.Project(new Vector3(pan.x, 0, pan.y)) + new Vector2(0, active ? 36f / app.Stage.Scale : 0); app.Stage.Begin(); painter.Draw(active ? selected : null, anim);
            if (active) Interact(mouse, plan); app.Stage.End(new Color(0.03f, 0.034f, 0.05f)); if (!active) return;

            planButton.On = Planning; liveButton.On = !Planning; overlayButton.On = overlays; if (shop.gameObject.activeSelf != plan) shop.gameObject.SetActive(plan); if (plan) UpdateShop();
            var b = Sim.CurrentBook(); stats.text = $"{b.built} built, {b.sold} sold this month\n<color=#9ea4b2>{Line.InProgress} on the floor, {Sim.S.yard.Count} for sale</color>";
            UpdateStrip(); if (Time.frameCount % 6 == 0 || app.Paused) Line.Recheck();
            var neck = Line.Bottleneck(line); var held = Line.Stations.Find(s => Trouble(s.Status) && !FactorySim.IsDoor(s) && (line == null || s.Line == line)); bool full = Line.Stations.Exists(s => s.Status == StationStatus.NoOrder);
            neckText.text = held != null ? $"<color=#f0b43c>Held up: {held.Def.name}</color>\n<color=#9ea4b2>{Explain(held)}</color>" : Sim.Own.Count == 0 ? "Nothing to build yet\n<color=#9ea4b2>Design a model first</color>" : full ? "Stock targets are met\n<color=#9ea4b2>Sales set the pace, not the factory</color>" : neck == null ? "<color=#9ea4b2>No clear bottleneck</color>" : $"Bottleneck: {neck.Def.name}\n<color=#9ea4b2>{neck.CycleSeconds / Sim.DaySeconds:0.0} days per car</color>";
            UpdateMarks(plan || overlays, neck); UpdateDetail(plan);
        }

        void Shift(Vector2 plane)
        {
            if (plane == Vector2.zero) return; var g = content.View.Unproject(content.View.Project(new Vector3(pan.x, 0, pan.y)) + plane); pan = new Vector2(Mathf.Clamp(g.x, 0, Line.Width * 2), Mathf.Clamp(g.z, 0, Line.Depth * 2));
        }

        void UpdateShop()
        {
            int n = Sim.S.hall + 1; bool more = n < Sim.Data.halls.Length; string key = n + "|" + (int)Sim.S.cash + "|" + Sim.S.techs.Count + "|" + Sim.Month + string.Join(",", jobs.ConvertAll(j => j.id)); undoButton.Enabled = laid.Count > 0; key += "|" + line?.Id + "|" + (line == null ? 0 : line.Issues.Count + 10 * line.Cells.Count); if (key == shopKey) return; shopKey = key;
            for (int i = 0; i < palette.Count; i++) { var d = jobs[i]; int cost = Sim.PriceOf(d); bool can = Sim.S.cash >= cost; var pic = app.StationPicture(d.id, 76); palette[i].SetPicture(pic.Color, pic.Width, pic.Height, 76); palette[i].Picture.rectTransform.anchoredPosition = new Vector2(0, 9); palette[i].Label.text = Gui.Money(cost); swaps[i].Root.SetActive(Choices(d).Count > 1); palette[i].Label.color = can ? Ui.Ink : Ui.Bad; palette[i].Picture.color = can ? Color.white : new Color(1, 1, 1, 0.45f); palette[i].SetBadge(Fits(d) ? "check" : null); }
            expandButton.Label.text = more ? $"{Sim.Data.halls[n].name}  {Gui.Money(Sim.HallCost(n))}" : "Largest premises"; expandButton.Enabled = more; if (more) expandButton.Label.color = Sim.S.cash >= Sim.HallCost(n) ? Ui.Ink : Ui.Bad;
        }

        // ------------------------------------------------------------ tools

        void Interact(Mouse mouse, bool plan)
        {
            if (mouse == null || Ui.PointerOverUi) return;
            var g = app.Stage.ScreenToGround(mouse.position.ReadValue()); int cx = Mathf.FloorToInt(g.x / 2), cz = Mathf.FloorToInt(g.z / 2);
            bool click = mouse.leftButton.wasPressedThisFrame; var over = Line.StationAt(cx, cz); void Ring(Station s, Color c) => app.Stage.Draw(content.Marker(), FloorPainter.At(s.X, s.Z), c);
            switch (plan ? tool : Tool.Select)
            {
                case Tool.Place: case Tool.Move:
                {
                    var moving = tool == Tool.Move ? selected : null; var d = moving?.Def ?? placing; if (d == null) { SetTool(Tool.Select); break; } string poor = moving == null && Sim.S.cash < Sim.PriceOf(d) ? $"{d.name} costs {Gui.Money(Sim.PriceOf(d))}" : null;
                    if (d.Out < 0) { GhostDoor(cx, cz, out string bad); bad = poor ?? bad; app.WorldTip = bad ?? $"Cut a doorway here for {Gui.Money(Sim.PriceOf(d))}"; if (click && bad == null) { app.Toast(Sim.BuyStation(d, cx, cz, out _) ?? "Doorway cut. Draw a route to it"); if (moving == null) SetTool(Tool.Route); } break; }
                    bool fits = Line.Snap(d, cx, cz, moving, out var on, out int at, out string problem); problem = poor ?? problem; var p = on != null ? on.Cells[at] : (cx, cz); int dir = on?.Dir(at) ?? 1; string hint = fits ? Hint(on, at, d, moving) : null; bool good = fits && problem == null;
                    painter.Ghost(d, p.Item1, p.Item2, dir, good ? hint == null ? new Color(0.3f, 1, 0.4f, 0.4f) : new Color(1, 0.75f, 0.2f, 0.45f) : new Color(1, 0.15f, 0.1f, 0.55f));
                    app.Stage.Draw(content.Marker(), FloorPainter.At(p.Item1, p.Item2), good ? hint == null ? new Color(0.2f, 1, 0.3f, 0.8f) : new Color(1, 0.75f, 0.2f, 0.9f) : new Color(1, 0.1f, 0.1f, 0.8f));
                    app.WorldTip = !good ? $"<color=#ec6858>{problem}</color>" : (moving == null ? $"Build on {on.Name} for {Gui.Money(Sim.PriceOf(d))}" : $"Move here, on {on.Name}") + (hint == null ? "\n<color=#78cd82>Fits between its neighbours</color>" : $"\n<color=#f0b43c>{hint}</color>"); if (!click || !good) break;
                    if (moving != null) { string e = Sim.MoveStation(moving, cx, cz); if (e != null) app.Toast(e); SetTool(Tool.Select); Select(moving); break; }
                    { string e = Sim.BuyStation(d, cx, cz, out var s); if (e != null) { app.Toast(e); break; } bool again = Keyboard.current != null && Keyboard.current.shiftKey.isPressed; Select(s); if (!again) SetTool(Tool.Select); Sound.Say("stamp", 0.7f); app.Toast(on.Sound ? $"{on.Name} is complete" + (s.Crew == 0 ? ". Now give the station somebody to work there" : "") : on.Issues[0].Text); }
                    break;
                }
                case Tool.Route: DrawRoute(mouse, cx, cz); break;
                case Tool.Remove:
                {
                    var l = over == null ? Line.LineAt(cx, cz, out int cell) : null; if (l == null) cell = -1; else Line.LineAt(cx, cz, out cell);
                    if (over != null) { Ring(over, new Color(1, 0.1f, 0.1f, 0.8f)); app.WorldTip = SellText(over); if (click) Sell(over); break; }
                    if (l == null) { app.WorldTip = "Click a station, a doorway or a piece of route"; break; }
                    var seq = Line.StationsOf(l); bool head = seq.Count > 0 && cell < seq[0].At - 1; int a = head ? 0 : cell, b = head ? cell : l.Cells.Count - 1; painter.Preview(l.Cells.GetRange(a, b - a + 1), -1, new Color(1, 0.15f, 0.1f, 0.6f)); int off = head ? 0 : seq.FindAll(x => x.At + 1 >= cell).Count;
                    app.WorldTip = $"Take up {b - a + 1} cells of {l.Name}" + (off > 0 ? $". {off} station{(off > 1 ? "s stay" : " stays")} standing without a route; draw through to use {(off > 1 ? "them" : "it")} again" : ""); if (!click) break;
                    if (Line.CarsOn(l) > 0 && (removingCell != (cx, cz) || Time.unscaledTime > removeUntil)) { removingCell = (cx, cz); removeUntil = Time.unscaledTime + 5; app.Toast("Cars on it may lose their place and are taken apart; their parts return to the stores. Click again to confirm"); break; }
                    Sim.EraseRoute(l, cell); laid.Clear(); break;
                }
                default:
                {
                    Unit near = null; float best = 1.7f; if (over == null && !plan) foreach (var r in Line.Routes) foreach (var u in r.Units) { var p = r.At(u.S); float q = Mathf.Sqrt((p.x - g.x) * (p.x - g.x) + (p.z - g.z) * (p.z - g.z)); if (q < best) { best = q; near = u; } }
                    if (over != null) app.WorldTip = $"<b>{over.Def.name}</b>\n{Explain(over)}" + (plan ? "\n" + Flow(over.Def) : "") + "\nClick to inspect"; else if (near != null) app.WorldTip = $"<b>{Sim.Model(near.Model).name}</b>\nClick to inspect";
                    var under = over == null && near == null ? Line.LineAt(cx, cz, out _) : null; if (under != null) app.WorldTip = $"<b>{under.Name}</b>\n{LineStatus(under)}";
                    if (click) { Select(over); car = near; if (over == null) line = under; } break;
                }
            }
        }

        /// <summary>Why a station would be out of order at a place on a line, or null when it fits its neighbours.</summary>
        string Hint(ProductionLine l, int at, StationDef d, Station moving)
        {
            Station a = null, b = null; foreach (var s in Line.StationsOf(l)) { if (s == moving) continue; if (s.At < at) a = s; else if (b == null) b = s; } string n = d.name.ToLowerInvariant(); if (d.store > 0) return null; if (l.From != 0 && a == null || l.Into != 0 && b == null || Line.Lines.Exists(o => o.Into == l.Id || o.From == l.Id)) return null;
            if (a == null && d.In >= 0) return $"The {n} waits for a {FactorySim.StateNames[d.In]}: something must come before it"; if (a != null && !FactorySim.Follows(a.Def, d)) return d.In < 0 ? $"The {n} begins a car, so it must stand first" : $"The {a.Def.name.ToLowerInvariant()} hands on a {FactorySim.StateNames[a.Def.Out]}, but the {n} needs a {FactorySim.StateNames[d.In]}";
            if (b != null && !FactorySim.Follows(d, b.Def)) return $"The {b.Def.name.ToLowerInvariant()} after it needs {(b.Def.In < 0 ? "to stand first" : "a " + FactorySim.StateNames[b.Def.In])}"; return null;
        }

        /// <summary>Shows a doorway about to be cut into the nearest drawn wall.</summary>
        void GhostDoor(int cx, int cz, out string problem)
        {
            problem = Line.DoorSpot(cx, cz, out int x, out int z, out int dir); var d = Sim.StationDef("dispatch"); var tint = problem == null ? new Color(0.3f, 1, 0.4f, 0.5f) : new Color(1, 0.15f, 0.1f, 0.6f); painter.Ghost(d, x, z, dir, tint); app.Stage.Draw(content.Port(dir, true), FloorPainter.At(x - 2 * FactorySim.DX[dir], z - 2 * FactorySim.DZ[dir]), tint);
        }

        /// <summary>
        /// The route tool. Pressing sets the beginning, releasing elsewhere lays the stretch between, so both dragging and
        /// clicking along the way work. A route is finished when it reaches a doorway.
        /// </summary>
        void DrawRoute(Mouse mouse, int cx, int cz)
        {
            bool press = mouse.leftButton.wasPressedThisFrame, release = mouse.leftButton.wasReleasedThisFrame; Station door = null; int doorAway = 99; (int x, int z) cell = (Mathf.Clamp(cx, 0, Line.Width - 1), Mathf.Clamp(cz, 0, Line.Depth - 1));
            foreach (var s in Line.Stations) if (FactorySim.IsDoor(s)) { var a = Line.ApronOf(s); int far = Mathf.Min(Mathf.Abs(a.x - cx) + Mathf.Abs(a.z - cz), Mathf.Abs(s.X - cx) + Mathf.Abs(s.Z - cz)); if (far <= 1 && far < doorAway) { doorAway = far; door = s; } }
            if (start == null)
            {
                var end = Line.Lines.Find(l => l.Door == null && l.Into == 0 && l.End == cell); var from = end == null && door == null && Line.StationAt(cell.x, cell.z) == null ? Line.LineAt(cell.x, cell.z, out _) : null; if (from != null && (from.Retooling || from.Next != 0)) from = null; bool free = end != null || from != null || Line.LineAt(cell.x, cell.z, out _) == null && Line.StationAt(cell.x, cell.z) == null && door == null; var tint = free ? new Color(0.3f, 1, 0.4f, 0.6f) : new Color(1, 0.15f, 0.1f, 0.6f);
                painter.Preview(new List<(int x, int z)> { cell }, end != null ? end.Dir(end.Cells.Count - 1) : 1, tint); app.WorldTip = end != null ? $"Continue {end.Name} from here" : from != null ? $"Branch off from {from.Name} here" : free ? "Begin a production route here" : door != null ? "Begin inside the hall and draw towards the doorway" : Line.LineAt(cell.x, cell.z, out _) is ProductionLine there ? $"{there.Name} is being retooled" : "Begin on free floor";
                if (press && free) { start = cell; extend = end; startHeading = end == null ? -1 : end.Dir(end.Cells.Count - 1); line = end ?? line; } return;
            }
            bool outside = cx >= Line.Width || cz >= Line.Depth; bool cutDoor = false; string why = null; int doorDir = -1; var to = cell; bool shared = false; ProductionLine into = null;
            if (door != null) { to = Line.ApronOf(door); doorDir = door.Dir; shared = true; }
            else if (outside) { why = Line.DoorSpot(cx, cz, out int gx, out int gz, out doorDir) ?? (Sim.S.cash < Sim.PriceOf(Sim.StationDef("dispatch")) ? $"A doorway costs {Gui.Money(Sim.PriceOf(Sim.StationDef("dispatch")))}" : null); to = (gx - 2 * FactorySim.DX[doorDir], gz - 2 * FactorySim.DZ[doorDir]); cutDoor = true; GhostDoor(cx, cz, out _); }
            else { var joins = Line.Lines.Find(l => l != extend && l.Cells[0] == cell); if (joins != null) { doorDir = joins.Dir(0); shared = true; } else { var goal = Line.StationAt(cell.x, cell.z) == null ? Line.LineAt(cell.x, cell.z, out int k) : null; if (goal != null && cell != start.Value) { Line.LineAt(cell.x, cell.z, out k); doorDir = goal.Dir(k); shared = true; into = goal; why = extend != null ? Sim.JoinProblem(extend, goal) : goal.Retooling || goal.Next != 0 ? $"{goal.Name} is being retooled" : null; } } }
            if (to == start.Value) { painter.Preview(new List<(int x, int z)> { to }, startHeading, new Color(0.3f, 1, 0.4f, 0.5f)); app.WorldTip = "Now lead the route to a doorway, or beyond the far or right wall to cut one"; return; }
            var path = Line.Trace(start.Value, startHeading, to, doorDir, shared, out string blocked); why ??= blocked;
            if (path == null || why != null) { painter.Preview(path ?? new List<(int x, int z)> { start.Value, to }, doorDir, new Color(1, 0.15f, 0.1f, 0.6f)); app.WorldTip = $"<color=#ec6858>{why}</color>"; return; }
            painter.Preview(path, doorDir, new Color(0.3f, 1, 0.4f, 0.5f)); app.WorldTip = cutDoor ? $"Finish here and cut a doorway for {Gui.Money(Sim.PriceOf(Sim.StationDef("dispatch")))}" : door != null ? "Finish at this doorway" : into != null ? $"Join {into.Name} here. Joined routes build the same car" : shared ? "Join the route that begins here" : $"{path.Count} cells. Click to lay them, [Esc] ends the route"; if (!release) return;
            if (cutDoor) { string e = Sim.BuyStation(Sim.StationDef("dispatch"), cx, cz, out door); if (e != null) { app.Toast(e); return; } }
            int had = extend?.Cells.Count ?? 0; var l2 = Sim.DrawRoute(extend, path, door); laid.Push((l2, had)); Select(l2);
            Sound.Say("stamp", 0.5f); if (l2.Door != null || l2.Into != 0) { SetTool(Tool.Select); app.Toast(l2.Sound ? $"{l2.Name} is complete" : $"{l2.Name} reaches {(l2.Into != 0 ? Line.LineById(l2.Into)?.Name : "its doorway")}. {l2.Issues[0].Text}"); } else { extend = l2; start = l2.End; startHeading = l2.Dir(l2.Cells.Count - 1); }
        }

        void Undo()
        {
            if (laid.Count == 0) return; var (l, cells) = laid.Pop(); if (!Line.Lines.Contains(l) || l.Cells.Count <= cells) { laid.Clear(); return; } if (Line.StationsOf(l).Exists(s => s.At + 1 >= cells)) { app.Toast("Stations stand on that stretch. Use Remove instead"); laid.Clear(); return; }
            bool drawing = tool == Tool.Route; Sim.EraseRoute(l, cells); start = null; extend = null; if (drawing && Line.Lines.Contains(l)) { extend = l; start = l.End; startHeading = l.Dir(l.Cells.Count - 1); }
        }

        string SellText(Station s) { int n = Line.Lines.FindAll(l => l.Door == s).Count; return $"Remove the {s.Def.name.ToLowerInvariant()} and get back {Gui.Money(Sim.ResaleValue(s))}" + (FactorySim.IsDoor(s) ? n > 0 ? $". {n} route{(n > 1 ? "s end" : " ends")} here" : "" : s.Unit != null || Line.Queue(s) > 0 ? ". Cars that lose their place are taken apart; their parts return to the stores" : ""); }
        void Sell(Station s)
        {
            if (removing != s || Time.unscaledTime > removeUntil) { removing = s; removeUntil = Time.unscaledTime + 5; app.Toast(SellText(s) + ". Click again to confirm"); return; }
            removing = null; Sim.SellStation(s); Line.Recheck(); if (selected == s) Select((Station)null); app.Toast("Removed");
        }

        // ------------------------------------------------------------ lines

        public string LineStatus(ProductionLine l)
        {
            if (!l.Sound) return $"<color=#f0b43c>{l.Issues[0].Text}</color>"; if (l.Paused) return "Paused"; var m = Sim.Model(l.Model); if (m == null) return "<color=#f0b43c>No model assigned</color>"; if (l.Next != 0) return $"Finishing {Line.CarsOn(l)} cars, then the {Sim.Model(l.Next).name}";
            if (l.Retooling) { float d = 0; foreach (var s in Line.StationsOf(l)) d = Mathf.Max(d, DaysLeft(s)); return $"<color=#f0b43c>Being retooled, {d:0.0} days left</color>"; }
            foreach (var s in Line.StationsOf(l)) if (Trouble(s.Status)) return $"<color=#f0b43c>{s.Def.name}: {Explain(s).ToLowerInvariant()}</color>"; var all = Line.StationsOf(l); if (all.Count == 0) return Sim.Sound(l) ? "Leads to a joined line" : "No stations yet"; var first = all[0]; if (first.Status == StationStatus.NoOrder && Line.CarsOn(l) == 0) return "The stock target is met"; int n = Line.CarsOn(l); return $"{n} car{(n == 1 ? "" : "s")} on the line";
        }

        /// <summary>A card for every line along the lower edge: what it builds, how it is doing, and a pause button.</summary>
        void UpdateStrip()
        {
            string key = ""; foreach (var l in Line.Lines) key += $"{l.Id},{l.Model},{l.Name}|"; if (key != stripKey)
            {
                stripKey = key; Ui.Clear(strip); cards.Clear(); int n; bool tight = Line.Lines.Count > 4; n = Mathf.Min(10, Line.Lines.Count); float cw = tight ? Mathf.Min(248, 1280f / n) : 304; strip.sizeDelta = new Vector2(n * cw, 92);
                for (int i = 0; i < n; i++)
                {
                    var l = Line.Lines[i]; var b = Ui.Button(strip, null, () => $"<b>{l.Name}</b>\n{LineStatus(l)}\n{l.BuiltMonth} built this month, {l.BuiltLast} last month\nClick for details and to choose its model", () => { SetTool(Tool.Select); Select(l); }, 86); b.Root.transform.Pin(0, 0, i * cw, 0, cw - 6, 88); var m = Sim.Model(l.Model); b.Picture.enabled = m != null;
                    if (m != null) { var pic = app.CarPicture(m.design, 16); float k = Mathf.Min(1, Mathf.Min((tight ? 58f : 92f) / pic.Width, 70f / pic.Height)); b.Picture.texture = pic.Color; if (tight) b.Picture.Pin(0, 1, 4, -4, pic.Width * k, pic.Height * k); else b.Picture.Pin(0, 0.5f, 6, 0, pic.Width * k, pic.Height * k); }
                    var c = new LineCard { Line = l, Frame = b.Frame, Text = Ui.Label(b.Root.transform, "", tight ? 12 : 14).Pin(0, 0.5f, tight ? 64 : 102, 0, cw - (tight ? 72 : 152), 82) }; c.Pause = Ui.Button(b.Root.transform, "pause", () => l.Paused ? $"Let {l.Name} work again" : $"Pause {l.Name}. Cars stay where they are and no warnings are sent", () => Sim.PauseLine(l, !l.Paused), tight ? 24 : 34); if (tight) c.Pause.Root.transform.Pin(0, 0, 5, 5, 24, 24); else c.Pause.Root.transform.Pin(1, 0.5f, -7, 0, 34, 34); cards.Add(c);
                }
            }
            foreach (var c in cards) { var m = Sim.Model(c.Line.Model); c.Text.text = $"<b>{c.Line.Name}</b>  {(m == null ? "" : m.name)}\n<size=12>{LineStatus(c.Line)}</size>"; c.Text.verticalOverflow = VerticalWrapMode.Truncate; c.Frame.color = c.Line == line ? Ui.Accent * 0.8f : Ui.Raised; c.Pause.Picture.texture = Icons.Get(c.Line.Paused ? "play" : "pause"); c.Pause.On = c.Line.Paused; }
        }

        void LineDetail(bool plan)
        {
            var l = line; var m = Sim.Model(l.Model); string key = $"line{l.Id}|{l.Name}|{l.Model}|{l.Next}|{l.Retooling}|{l.Paused}|{l.Pace}|{plan}|{l.Rank}|{l.Into}|{l.From}|{Line.Group(l).Count}|{l.Issues.Count}|{(l.Issues.Count > 0 ? l.Issues[0].Text : "")}";
            if (key != detailKey)
            {
                detailKey = key; Ui.Clear(detail); Gui.Input(detail, l.Name, "Name", v => { if (v.Trim() != "") l.Name = v; }, 14).Pin(0.5f, 1, 0, -10, 306, 36); float y = 54;
                if (m != null) { var pic = app.CarPicture(m.design, 26); float k = Mathf.Min(1, 120f / pic.Height); Ui.Picture(detail, pic.Color).Pin(0.5f, 1, 0, -y, pic.Width * k, pic.Height * k); y += 124; }
                Ui.Label(detail, m == null ? "Builds nothing yet" : $"Builds the {m.name}", 17, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -y, 306, 26); y += 30;
                if (l.Next != 0) { Gui.Action(detail, "undo", "Call off the change", () => $"Keep building the {m?.name}. {Gui.Money(l.NextCost)} is returned", () => { Sim.CancelChange(l); }, 306, 42).Root.transform.Pin(0.5f, 1, 0, -y, 306, 42); }
                else { var b = Gui.Action(detail, "tools", m == null ? "Choose a model" : "Change model", () => l.Retooling ? "Wait until the line has been retooled" : "Shows the time and cost of retooling before anything happens", () => ChooseModel(l), 306, 42); b.Root.transform.Pin(0.5f, 1, 0, -y, 306, 42); b.Enabled = !l.Retooling; b.On = m == null && l.Sound; } y += 48;
                Gui.Action(detail, l.Paused ? "play" : "pause", l.Paused ? "Resume" : "Pause", () => "Pausing a line on purpose sends no warnings", () => Sim.PauseLine(l, !l.Paused), 150, 40).Root.transform.Pin(0, 1, 12, -y, 150, 40);
                Gui.Action(detail, "crate", "Orders", () => "Stock target and automatic parts of the model", () => app.Go(Page.Supplies), 150, 40).Root.transform.Pin(1, 1, -12, -y, 150, 40); y += 46;
                for (int i = 0; i < 3; i++) { int k = i; var p = Sim.Data.paces[i]; var b = Gui.Action(detail, null, p.name, () => $"<b>{p.name}</b>\n{p.tip}\nSpeed {p.speed * 100:0} %, faults {p.faults * 100:0} %", () => Sim.SetPace(k, l), 98, 34); b.Label.fontSize = 15; b.Root.transform.Pin(0, 1, 12 + i * 104, -y, 98, 34); b.On = l.Pace == i; } y += 42;
                var mates = Line.Group(l); if (mates.Count > 1)
                {
                    Ui.Picture(detail, Icons.Get("connect")).Pin(0, 1, 12, -y, 26, 26); Ui.Label(detail, "Joined with " + string.Join(", ", mates.FindAll(o => o != l).ConvertAll(o => o.Name)), 14).Pin(0, 1, 44, -y, 272, 26); y += 30;
                    if (l.Into != 0 || l.From != 0) { string where = l.Into != 0 ? "Where it joins" : "Where it branches off"; string[] rn = { "First", "In turn", "Last" }; for (int i = 0; i < 3; i++) { int k = i - 1; var b = Gui.Action(detail, null, rn[i], () => $"{where}: " + (k < 0 ? "this route goes before the others" : k > 0 ? "this route only takes what the others leave" : "cars take turns"), () => { Sim.SetRank(l, k); detailKey = ""; }, 98, 32); b.Label.fontSize = 15; b.Root.transform.Pin(0, 1, 12 + i * 104, -y, 98, 32); b.On = l.Rank == k; } y += 40; }
                }
                foreach (var i in l.Issues) { Ui.Picture(detail, Icons.Get(i.Kind == "door" ? "door" : "alert")).Pin(0, 1, 12, -y - 4, 26, 26); var t = Ui.Label(detail, i.Text, 14, TextAnchor.UpperLeft, new Color32(240, 180, 60, 255)).Pin(0, 1, 44, -y, 272, 20); float h = Mathf.Max(34, t.preferredHeight + 6); t.rectTransform.sizeDelta = new Vector2(272, h); y += h + 2; }
                if (l.Sound) { Ui.Picture(detail, Icons.Get("check")).Pin(0, 1, 12, -y, 26, 26); Ui.Label(detail, "Route and stations are complete", 14, TextAnchor.MiddleLeft, Ui.Good).Pin(0, 1, 44, -y, 272, 26); y += 32; }
                detailText = Ui.Label(detail, "", 15, TextAnchor.UpperLeft).Pin(0, 1, 14, -y, 302, 130); y += 126; detail.sizeDelta = new Vector2(330, y);
            }
            var neck = Line.Bottleneck(l); float day = neck == null ? 0 : neck.CycleSeconds / Sim.DaySeconds, most = Sim.LineCapacity(l, out _);
            detailText.text = $"{(l.Sound ? LineStatus(l) + "\n" : "")}<color=#9ea4b2>Built: {l.BuiltMonth} this month, {l.BuiltLast} last month, {l.Built} in all\n{(neck == null ? "" : $"Slowest step: {neck.Def.name}, {day:0.0} days per car\n")}{(most <= 0 ? "" : $"With these people at most {most:0} a month\n")}Lost to retooling: {l.DownMonth:0.0} days this month, {l.DownLast:0.0} last month</color>";
        }

        /// <summary>Assignment of a model to a line, with everything the change will take.</summary>
        public void ChooseModel(ProductionLine l, CarModel pick = null)
        {
            var own = Sim.Own; var d = app.Dialog($"What should {l.Name} build?", 1080, 700); float y = 74; if (own.Count == 0) Ui.Label(d, "No model is released. Draw one first.", 18).Pin(0, 1, 30, -y, 400, 40); if (pick == null) pick = own.Find(m => m.id != l.Model && m.status == ModelStatus.Ready) ?? own.Find(m => m.status == ModelStatus.Ready);
            foreach (var x in own)
            {
                var m = x; bool ready = m.status == ModelStatus.Ready; var b = Ui.Button(d, null, () => ready ? $"{Sim.OwnStock(m)} for sale, {m.soldLast} sold last month" : "Still in development", () => ChooseModel(l, m), 92); b.Root.transform.Pin(0, 1, 26, -y, 400, 94); b.On = m == pick; b.Enabled = ready; var pic = app.CarPicture(m.design, 20); float k = Mathf.Min(1, 84f / pic.Height); b.Picture.texture = pic.Color; b.Picture.Pin(0, 0.5f, 10, 0, pic.Width * k, pic.Height * k);
                Ui.Label(b.Root.transform, $"{m.name}\n<color=#9ea4b2>{(m.id == l.Model ? "built here now" : !ready ? "in development" : Sim.Builds(m) ? "built on another line" : "not built anywhere")}</color>", 17).Pin(0, 0.5f, 150, 0, 240, 80); y += 100;
            }
            if (pick == null) return; float py = 74; UnityEngine.UI.Text T(string s, int size, float h, Color? c = null, float x = 456) { var t = Ui.Label(d, s, size, TextAnchor.UpperLeft, c).Pin(0, 1, x, -py, 1054 - x, h); return t; }
            if (pick.id == l.Model) { T($"{l.Name} already builds the {pick.name}.", 18, 30); return; } var plan = Sim.PlanRetooling(l, pick); T($"Change to the {pick.name}", 21, 30); py += 40;
            if (plan.Steps.Count == 0) { T(l.Model == 0 ? "The stations are not set up for any model yet, so this costs nothing." : "No station has to be changed for this model.", 17, 50, Ui.Dim); py += 54; }
            else
            {
                T("Every station must be set up for the parts that differ. Meanwhile it cannot build.", 16, 44, Ui.Dim); py += 34; float longest = Mathf.Max(0.1f, plan.Days);
                foreach (var s in plan.Steps) { T($"{s.Station.Def.name}{(s.Station.Crew == 0 ? "  <color=#f0b43c>nobody works here</color>" : "")}", 17, 24); Ui.Label(d, $"{s.Days:0.0} days   {Gui.Money(s.Cost)}", 17, TextAnchor.UpperRight).Pin(1, 1, -28, -py, 220, 24); py += 25; Gui.Fill(d, 456, -py, 596, 8, Gui.Dark); Gui.Fill(d, 456, -py, 596 * s.Days / longest, 8, Ui.Accent); py += 12; T("New: " + string.Join(", ", s.Changes), 14, 22, Ui.Dim); py += 30; }
                py += 6; void Sum(string icon, string a, string b) { Ui.Picture(d, Icons.Get(icon)).Pin(0, 1, 456, -py, 26, 26); T(a, 17, 26, null, 492); Ui.Label(d, b, 18, TextAnchor.UpperRight).Pin(1, 1, -28, -py, 300, 26); py += 32; }
                Sum("wip", "Cars finished before the change", plan.Cars.ToString()); Sum("clock", "The line stands still for about", plan.Unstaffed ? "until somebody does the work" : $"{plan.Days:0.0} days"); Sum("money", "New jigs and patterns", Gui.Money(plan.Cost)); Sum("people", "Wages paid meanwhile", Gui.Money(plan.Wages));
            }
            var go = Gui.Action(d, "check", plan.Cost > 0 ? $"Retool for {Gui.Money(plan.Cost)}" : "Build this model", () => plan.Cars > 0 ? "Unfinished cars are completed first" : "Starts at once", () => { string e = Sim.AssignModel(l, pick); if (e != null) { app.Toast(e); return; } app.CloseDialog(); app.Toast(l.Next != 0 ? $"{l.Name} finishes its cars, then changes to the {pick.name}" : l.Retooling ? $"{l.Name} is being set up for the {pick.name}" : $"{l.Name} now builds the {pick.name}"); }, 300, 54); go.Root.transform.Pin(1, 0, -28, 24, 300, 54); go.On = true;
        }

        /// <summary>The whole works on one sheet: what every line could build, what it built and what stands in its way.</summary>
        public void Output()
        {
            var d = app.Dialog("Output of the works", 1240, 760); float y = 72; void T(float x, float w, string s, TextAnchor a = TextAnchor.MiddleLeft, Color? c = null, int size = 16) => Ui.Label(d, s, size, a, c).Pin(0, 1, x, -y, w, 40); T(26, 200, "Line", TextAnchor.MiddleLeft, Ui.Dim, 14); T(360, 330, "Built last month, of what is possible", TextAnchor.MiddleLeft, Ui.Dim, 14); T(700, 90, "People", TextAnchor.MiddleCenter, Ui.Dim, 14); T(800, 150, "Slowest work", TextAnchor.MiddleLeft, Ui.Dim, 14); T(960, 250, "Buyers want", TextAnchor.MiddleLeft, Ui.Dim, 14); y += 36; var done = new HashSet<ProductionLine>(); float all = 0; int built = 0, rows = 0;
            foreach (var l in Line.Lines)
            {
                if (!done.Add(l)) continue; var g = Line.Group(l); foreach (var o in g) done.Add(o); float cap = Sim.LineCapacity(l, out string slow); int last = 0, now = 0, crew = 0, posts = 0; foreach (var o in g) { last += o.BuiltLast; now += o.BuiltMonth; } foreach (var s in Sim.StationsOf(l)) if (CompanySim.NeedsCrew(s.Def)) { posts++; crew += s.Crew; } all += cap; built += last; if (rows++ > 8) continue; var m = Sim.Model(l.Model);
                if (m != null) { var pic = app.CarPicture(m.design, 16); float k = Mathf.Min(1, Mathf.Min(80f / pic.Width, 54f / pic.Height)); Ui.Picture(d, pic.Color).Pin(0, 1, 26, -y + 6, pic.Width * k, pic.Height * k); } T(116, 236, $"{string.Join(" + ", g.ConvertAll(o => o.Name))}\n<color=#9ea4b2>{(m == null ? "no model" : m.name)}</color>"); float full = 320; Gui.Fill(d, 360, -y - 12, full, 16, Gui.Dark); if (cap > 0) Gui.Fill(d, 360, -y - 12, full * Mathf.Clamp01(last / cap), 16, Ui.Accent); Ui.Label(d, cap > 0 ? $"{last} of {cap:0}, {now} so far this month" : "cannot build at present", 13, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 1, 360, -y - 28, 320, 20);
                T(700, 90, $"{crew}", TextAnchor.MiddleCenter, crew < posts ? new Color32(240, 180, 60, 255) : Ui.Ink); T(800, 156, slow == null ? "-" : SlowName(l, slow)); float want = m == null ? 0 : m.soldLast + m.missedLast; T(960, 200, m == null ? "-" : want > cap * 1.05f && cap > 0 ? $"{want} a month\n<color=#f0b43c>more than it can build</color>" : last > want * 1.3f + 2 ? $"{want} a month\n<color=#9ea4b2>less than it builds</color>" : $"{want} a month"); var pick = l; Ui.Button(d, "right", () => "Show this line", () => { app.CloseDialog(); Select(pick); }, 38).Root.transform.Pin(1, 1, -26, -y, 38, 38); y += 64;
            }
            y = 690; T(26, 1100, $"All lines together: {built} built last month, room for about {all:0}. {Sim.S.workers.FindAll(w => !w.founder && w.station == 0 && !CompanySim.InOffice(w)).Count} people without a place", TextAnchor.MiddleLeft, Ui.Dim);
        }
        string SlowName(ProductionLine l, string op) { foreach (var s in Sim.StationsOf(l)) if (Array.IndexOf(s.Def.work, op) >= 0) return s.Def.name; return op; }

        // ------------------------------------------------------------ readouts

        void UpdateMarks(bool on, Station neck)
        {
            if (marks.gameObject.activeSelf != on) marks.gameObject.SetActive(on); if (!on) return; float k = ((RectTransform)app.UiRoot).rect.width / Screen.width;
            List<Station> gone = null; foreach (var s in shown.Keys) if (!Line.Stations.Contains(s)) (gone ??= new List<Station>()).Add(s);
            if (gone != null) foreach (var s in gone) { UnityEngine.Object.Destroy(shown[s].Root.gameObject); shown.Remove(s); }
            foreach (var s in Line.Stations)
            {
                if (!shown.TryGetValue(s, out var m))
                {
                    m = shown[s] = new Mark { Root = Ui.Box(marks, "Mark").Pin(0, 0, 0, 0, 58, 48) }; m.Frame = m.Root.GetComponent<UnityEngine.UI.Image>(); m.Frame.raycastTarget = false; m.Root.pivot = new Vector2(0.5f, 0);
                    m.Icon = Ui.Picture(m.Root, null); m.Icon.Pin(0.5f, 1, 0, -5, 28, 28); Gui.Fill(m.Root, 6, -36, 46, 6, Gui.Dark); m.Fill = Gui.Fill(m.Root, 6, -36, 1, 6, Ui.Good); m.Bar = m.Fill.rectTransform;
                }
                bool quiet = !CompanySim.NeedsCrew(s.Def) && !Trouble(s.Status); if (m.Root.gameObject.activeSelf == quiet) m.Root.gameObject.SetActive(!quiet); if (quiet) continue;
                m.Root.localScale = Vector3.one * (app.Stage.Zoom < 0.8f ? 0.55f : 1); m.Root.anchoredPosition = app.Stage.WorldToScreen(FloorPainter.At(s.X, s.Z) + Vector3.up * 3.9f) * k; bool bad = Trouble(s.Status);
                string icon = bad ? StatusIcon[(int)s.Status] : s == neck ? "bottleneck" : StatusIcon[(int)s.Status]; if (m.Name != icon) { m.Name = icon; m.Icon.texture = Icons.Get(icon); }
                m.Frame.color = bad ? new Color32(128, 92, 24, 250) : s == neck ? new Color32(120, 40, 36, 250) : Ui.Panel; m.Bar.sizeDelta = new Vector2(46 * (s.Unit != null && s.Progress < 1 ? s.Progress : 0), 6);
            }
        }

        UnityEngine.UI.Text detailText;
        void UpdateDetail(bool plan)
        {
            if (car != null && selected == null) { bool there = false; foreach (var r in Line.Routes) there |= r.Units.Contains(car); foreach (var s in Line.Stations) there |= s.Unit == car; if (!there) car = null; }
            bool on = selected != null || car != null || line != null; if (detail.gameObject.activeSelf != on) detail.gameObject.SetActive(on); if (!on) return;
            if (selected == null && car == null) { LineDetail(plan); return; }
            if (selected == null)
            {
                string ck = "car" + car.Id; var m = Sim.Model(car.Model);
                if (ck != detailKey) { detailKey = ck; Ui.Clear(detail); detail.sizeDelta = new Vector2(330, 330); Ui.Label(detail, m.name, 20, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -10, 310, 28); var pic = app.CarPicture(car.Design, 26); Ui.Picture(detail, pic.Color).Pin(0.5f, 1, 0, -44, pic.Width, pic.Height); detailText = Ui.Label(detail, "", 17, TextAnchor.UpperLeft).Pin(0, 0, 18, 12, 296, 150); }
                detailText.text = CarFacts(car); return;
            }
            var st = selected; var crew = Sim.CrewOf(st); string key = st.Id + "|" + plan + "|" + st.Line?.Name + st.Line?.Issues.Count + "|" + string.Join(",", crew.ConvertAll(w => w.id.ToString())) + "|" + Sim.S.workers.Count + "|" + st.Def.id + "|" + Sim.S.techs.Count + "|" + (st.Install > 0) + "|" + Sim.S.applicants.Count;
            if (key != detailKey)
            {
                detailKey = key; Ui.Clear(detail); Ui.Label(detail, st.Def.name, 20, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -10, 310, 28); float y = 46;
                if (CompanySim.NeedsCrew(st.Def))
                {
                    foreach (var w in crew)
                    {
                        var who = w; Ui.Picture(detail, Icons.Get(w.founder ? "star" : "worker")).Pin(0, 1, 16, -y - 3, 28, 28); Ui.Label(detail, $"{w.name}\n<color=#9ea4b2>skill {w.skill * 100:0}</color>", 15).Pin(0, 1, 52, -y, 210, 36);
                        Ui.Button(detail, "minus", () => $"Send {who.name} to the office", () => { Sim.Assign(who, null); detailKey = ""; }, 32).Root.transform.Pin(1, 1, -14, -y - 2, 32, 32); y += 40;
                    }
                    if (crew.Count < FactorySim.MaxCrew)
                    {
                        var free = Sim.S.workers.FindAll(w => w.station != st.Id && !CompanySim.InOffice(w)); free.Sort((a, b) => (a.station == 0 ? 0 : 1).CompareTo(b.station == 0 ? 0 : 1));
                        if (free.Count > 0 && (free[0].station == 0 || Sim.S.applicants.Count == 0)) { var next = free[0]; var from = Sim.Station(next.station); Gui.Action(detail, "plus", $"Bring {next.name}", () => (from == null ? "From the office" : $"From the {from.Def.name.ToLowerInvariant()}") + "\nA second and third pair of hands add about 60 % each", () => { app.Toast(Sim.Assign(next, st) ?? $"{next.name} now works here"); detailKey = ""; }, 300, 38).Root.transform.Pin(0.5f, 1, 0, -y, 300, 38); y += 46; }
                        else if (Sim.S.applicants.Count > 0) { var a = Sim.S.applicants.ToArray(); Array.Sort(a, (p, q) => q.skill.CompareTo(p.skill)); var next = a[0]; Gui.Action(detail, "plus", $"Hire {next.name}", () => $"Skill {next.skill * 100:0}, {Gui.Money(Sim.Pay(next))} a month\nA second and third pair of hands add about 60 % each", () => { app.Toast(Sim.Hire(next) ?? Sim.Assign(next, st) ?? $"{next.name} starts here today"); detailKey = ""; }, 300, 38).Root.transform.Pin(0.5f, 1, 0, -y, 300, 38); y += 46; }
                        else { Ui.Label(detail, "Everyone works here already", 15, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 1, 0, -y, 300, 26); y += 32; }
                    }
                }
                if (st.Install <= 0) foreach (var alt in Sim.Alternatives(st.Def))
                {
                    var d = alt; if (d.cost <= st.Def.cost && d.tech == "") continue; bool known = d.tech == "" || Sim.Knows(d.tech); if (!known && Sim.Tech(d.tech).year > Sim.Year) continue; var m = Sim.Model(st.Line?.Model ?? 0) ?? Sim.Own.Find(q => true);
                    var b = Gui.Action(detail, known ? "tools" : "research", known ? $"{d.name}  {Gui.Money(Sim.UpgradeCost(st, d))}" : d.name, () => $"<b>{d.name}</b>\n{d.tip}" + (m == null ? "" : $"\nWork on a {m.name}: {Sim.StationSeconds(d, m.design, m.grades) / Sim.DaySeconds:0.0} instead of {Sim.StationSeconds(st.Def, m.design, m.grades) / Sim.DaySeconds:0.0} days for one person") + $"\nPower and oil {Gui.Money(d.upkeep * Sim.PriceLevel)} instead of {Gui.Money(st.Def.upkeep * Sim.PriceLevel)} a month" + (known ? $"\nInstalling takes {CompanySim.InstallDays(d):0} days, during which this station stands still. The old equipment is sold" : $"\n<color=#f0b43c>Must be developed first: {Sim.Tech(d.tech).name}</color>"), () => { if (known) { app.Toast(Sim.Upgrade(st, d) ?? $"The {d.name.ToLowerInvariant()} is being installed"); detailKey = ""; } else app.Go(Page.Research); }, 300, 38); b.Label.fontSize = 14; b.Root.transform.Pin(0.5f, 1, 0, -y, 300, 38); y += 42;
                }
                detailText = Ui.Label(detail, "", 16, TextAnchor.UpperLeft).Pin(0, 1, 18, -y - 4, 296, 190); y += 196;
                if (plan) { var f = Ui.Label(detail, Flow(st.Def), 14, TextAnchor.UpperLeft).Pin(0, 1, 18, -y, 296, 100); y += f.preferredHeight + 10; }
                {
                    float x = 16; void B(string icon, string tip, Action a) { Ui.Button(detail, icon, () => tip, a, 46).Root.transform.Pin(0, 1, x, -y, 46, 46); x += 58; }
                    if (st.Line != null) { var ln = st.Line; B("factory", $"Show {ln.Name}", () => Select(ln)); } if (plan && !FactorySim.IsDoor(st)) B("move", "Move free of charge, along the route or to another one", () => SetTool(Tool.Move)); if (plan) B("trash", SellText(st) + "  [Del]", () => Sell(st)); if (x > 20) y += 58;
                }
                detail.sizeDelta = new Vector2(330, y + 8);
            }
            string t = (st.Line == null ? "" : $"{st.Line.Name}. ") + Explain(st) + "\n"; if (CompanySim.NeedsCrew(st.Def)) t += $"<color=#9ea4b2>{(st.Crew > 0 && st.Seconds > 0 ? $"{st.CycleSeconds / Sim.DaySeconds:0.0} days per car" : Work(st.Def))}\nBusy {st.Busy * 100:0} %, blocked {st.Blocked * 100:0} %, waiting {st.Starved * 100:0} %</color>\n"; t += $"<color=#9ea4b2>{st.Completed} cars done</color>";
            if (st.Unit != null) t += "\n\n" + CarFacts(st.Unit); detailText.text = t;
        }
        string CarFacts(Unit u)
        {
            string s = $"<b>{Sim.Model(u.Model).name}</b>, car no. {u.Id}\nParts fitted so far {Gui.Money(u.Cost)}\nWages so far {Gui.Money(u.Labour)}\n"; return s + (u.Checked ? u.Defects == 0 ? "<color=#78cd82>Inspected, no fault found</color>" : "<color=#f0b43c>Inspected</color>" : "<color=#9ea4b2>Not inspected: any faults are still hidden</color>");
        }
    }
}
