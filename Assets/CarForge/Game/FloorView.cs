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
    /// for building, and Live (isometric) for watching and inspecting. Building works while the clock is paused.
    /// </summary>
    public class FloorView
    {
        enum Tool { Select, Place, Move, Connect, Sell }
        readonly GameApp app; readonly LabContent content; readonly RectTransform root, marks, shop, detail, bar;
        CompanySim Sim => app.Sim; FactorySim Line => app.Sim.Line;
        FloorPainter painter; Tool tool; StationDef placing; int placeDir = 1; Station selected, from; Unit car; string detailKey = "", shopKey = "";
        Vector2 pan; float scale = 72, anim; bool active, world, panning, fit; float sellUntil; Station selling;
        public bool Planning { get; private set; } = false; bool overlays = true;
        readonly IconButton planButton, liveButton, overlayButton, connectButton, sellButton, expandButton; readonly UnityEngine.UI.Text stats, neckText;
        readonly List<IconButton> palette = new List<IconButton>(); readonly List<PixelSprite> thumbs = new List<PixelSprite>();
        class Mark { public RectTransform Root, Bar; public UnityEngine.UI.RawImage Icon; public UnityEngine.UI.Image Fill, Frame; public string Name; }
        readonly Dictionary<Station, Mark> shown = new Dictionary<Station, Mark>();

        public FloorView(GameApp app)
        {
            this.app = app; content = app.Content;
            root = Ui.Node(app.UiRoot, "Floor"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            marks = Ui.Node(root, "Marks"); marks.anchorMin = marks.anchorMax = marks.pivot = Vector2.zero;
            bar = Ui.Box(root, "Bar").Pin(0.5f, 1, 0, -80, 880, 68); float x = 10;
            IconButton T(string icon, Func<string> tip, Action act) { var b = Ui.Button(bar, icon, tip, act); b.Root.transform.Pin(0, 0.5f, x, 0, 52, 52); x += 58; return b; }
            liveButton = T("eye", () => "<b>Live</b>: watch the factory at work  [Tab]", () => SetPlanning(false));
            planButton = T("plan", () => "<b>Planning</b>: build, move and connect stations  [Tab]\nWorks while the clock is paused", () => SetPlanning(true));
            overlayButton = T("bottleneck", () => "Show or hide station status  [O]", () => overlays = !overlays); x += 14;
            stats = Ui.Label(bar, "", 17).Pin(0, 0.5f, x, 0, 330, 56); x += 336; neckText = Ui.Label(bar, "", 17).Pin(0, 0.5f, x, 0, 330, 56);
            var hover = Ui.Node(bar, "NeckTip").Pin(0, 0.5f, x, 0, 330, 56); hover.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
            Ui.Tooltip(hover, () => "The step holding back the others: it hardly ever waits.\nAdd a person there, or build a second station beside it and connect it in parallel");

            var defs = content.Factory.stations; shop = Ui.Box(root, "Shop").Pin(0, 1, 12, -80, 224, 5 * 116 + 138);
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i]; var b = Ui.Button(shop, null, () => $"<b>{d.name}</b>  {Gui.Money(d.cost)}\n{d.tip}\n<color=#9ea4b2>{Work(d)}</color>\nClick, then click the floor to build", () => Begin(d), 100);
                b.Root.transform.Pin(0, 1, 9 + i % 2 * 104, -9 - i / 2 * 116, 101, 112);
                var s = content.StationThumb(d, content.Catalog.FromPreset(content.Catalog.Data.presets[1]), 86); thumbs.Add(s); b.SetPicture(s.Color, s.Width, s.Height, 86); b.Picture.rectTransform.anchoredPosition = new Vector2(0, 10);
                b.Label = Ui.Label(b.Root.transform, Gui.Money(d.cost), 16, TextAnchor.LowerCenter).Pin(0.5f, 0, 0, 4, 96, 20); palette.Add(b);
            }
            connectButton = Gui.Action(shop, "connect", "Connect", () => "Connect two stations with a track, or disconnect them again  [C]", () => SetTool(tool == Tool.Connect ? Tool.Select : Tool.Connect), 101); connectButton.Root.transform.Pin(0, 0, 9, 66, 101, 46); Small(connectButton);
            sellButton = Gui.Action(shop, "trash", "Sell", () => "Sell a station at 60 % of its value, or remove a track  [Del]", () => SetTool(tool == Tool.Sell ? Tool.Select : Tool.Sell), 101); sellButton.Root.transform.Pin(0, 0, 113, 66, 101, 46); Small(sellButton);
            expandButton = Gui.Action(shop, "home", "", ExpandTip, () => { var p = Sim.Expand(); app.Toast(p ?? $"Welcome to the {Sim.Hall.name.ToLowerInvariant()}. Everything stands where it stood"); if (p == null) fit = true; }, 205, 50); expandButton.Root.transform.Pin(0, 0, 9, 9, 205, 50); expandButton.Label.fontSize = 16;
            detail = Ui.Box(root, "Detail").Pin(1, 1, -12, -80, 330, 400); root.gameObject.SetActive(false);
        }
        static void Small(IconButton b) { b.Label.fontSize = 15; b.Picture.Pin(0, 0.5f, 5, 0, 24, 24); b.Label.Pin(0, 0.5f, 32, 0, 68, 44); }
        static string Work(StationDef d) { if (d.work.Length == 0) return "Needs no staff"; float t = 0; foreach (float w in d.workSeconds) t += w; return $"About {t / 3:0.#} days per ordinary car with one skilled person"; }
        string ExpandTip()
        {
            int n = Sim.S.hall + 1; if (n >= Sim.Data.halls.Length) return "These are the largest premises available"; var h = Sim.Data.halls[n];
            return $"<b>{h.name}</b>  {Gui.Money(h.cost)}\n{h.tip}\n{h.width * 2} x {h.depth * 2} m instead of {Sim.Hall.width * 2} x {Sim.Hall.depth * 2} m\nRent {Gui.Money(h.rent)} a month instead of {Gui.Money(Sim.Hall.rent)}";
        }

        /// <summary>Points the view at the current company after a new game or a load.</summary>
        public void Attach()
        {
            painter = new FloorPainter(content, app.Stage, Line) { IsFounder = (s, i) => { var c = Sim.CrewOf(s); return i < c.Count && c[i].founder; }, PlanColor = PlanColor };
            foreach (var m in shown.Values) UnityEngine.Object.Destroy(m.Root.gameObject); shown.Clear(); Select(null); SetTool(Tool.Select); Planning = false; fit = true; shopKey = "";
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
        public bool Cancel() { if (tool == Tool.Select && selected == null && car == null) return false; SetTool(Tool.Select); Select(null); return true; }

        void SetTool(Tool t)
        {
            tool = t; from = null; if (t != Tool.Place) placing = null; connectButton.On = t == Tool.Connect; sellButton.On = t == Tool.Sell;
            for (int i = 0; i < palette.Count; i++) palette[i].On = placing == content.Factory.stations[i];
        }
        void Begin(StationDef d) { bool same = placing == d; placing = same ? null : d; SetTool(same ? Tool.Select : Tool.Place); }
        public void Select(Station s) { selected = s; car = null; detailKey = ""; }

        static readonly string[] StatusIcon = { "pause", "work", "wait", "block", "unplug", "worker", "crate", "clock" };
        public string Explain(Station s)
        {
            switch (s.Status)
            {
                case StationStatus.Working: return "Working" + (s.Unit != null && CompanySim.NeedsCrew(s.Def) ? $" on a {Sim.Model(s.Unit.Model).name}" : "");
                case StationStatus.Starved: return "Waiting for the next car";
                case StationStatus.Blocked: return "Blocked: the next step has no room";
                case StationStatus.NotConnected: return s.Def.In >= 0 && !Line.HasInput(s) ? "No track leads here" : "No track leads on from here";
                case StationStatus.NoWorker: return "Nobody works here";
                case StationStatus.NoOrder: return "Nothing to build: stock targets are met or no model is released";
                case StationStatus.NoParts: { var l = Sim.Missing(s).ConvertAll(k => content.Catalog.Get(k.Substring(0, k.IndexOf(':'))).name); return "Out of parts" + (l.Count > 0 ? ": " + string.Join(", ", l) : ""); }
                default: return "Stopped";
            }
        }
        static bool Trouble(StationStatus s) => s == StationStatus.NoWorker || s == StationStatus.NoParts || s == StationStatus.NotConnected;
        Color PlanColor(Station s) => s == Line.Bottleneck() ? new Color(1, 0.25f, 0.2f, 0.75f) : Trouble(s.Status) ? new Color(1, 0.7f, 0.15f, 0.75f) : s.Status == StationStatus.Working ? new Color(0.35f, 0.9f, 0.45f, 0.6f) : new Color(0.75f, 0.8f, 0.9f, 0.5f);

        // ------------------------------------------------------------ frame

        public void Tick(float dt)
        {
            anim += dt; var kb = Keyboard.current; var mouse = Mouse.current; var hall = Sim.Hall;
            if (fit) { fit = false; pan = new Vector2(Line.Width, Line.Depth); app.Stage.Scale = Mathf.Clamp(Mathf.Min(Screen.width * 0.62f / ((Line.Width + Line.Depth) * 1.45f), Screen.height * 0.9f / ((Line.Width + Line.Depth) * 0.95f)), 24, 96); app.Stage.Scale = Mathf.Max(1, Mathf.Round(app.Stage.Zoom * 2) / 2) * GameApp.FactoryDensity; }
            if (active && kb != null && !Gui.Typing)
            {
                if (kb.tabKey.wasPressedThisFrame) SetPlanning(!Planning); if (kb.oKey.wasPressedThisFrame) overlays = !overlays;
                if (Planning)
                {
                    if (kb.cKey.wasPressedThisFrame) SetTool(tool == Tool.Connect ? Tool.Select : Tool.Connect); if (kb.rKey.wasPressedThisFrame) Turn();
                    if (kb.deleteKey.wasPressedThisFrame) { if (selected != null) Sell(selected); else SetTool(Tool.Sell); }
                }
                Shift(new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0)) * (Time.unscaledDeltaTime * 600f / app.Stage.Scale));
            }
            if (active && mouse != null)
            {
                bool press = mouse.rightButton.isPressed || mouse.middleButton.isPressed; if (press && !panning) panning = !Ui.PointerOverUi; else if (!press) panning = false;
                if (panning) Shift(-mouse.delta.ReadValue() / app.Stage.Scale);
                float w = mouse.scroll.ReadValue().y; if (w != 0 && !Ui.PointerOverUi) app.Stage.Scale = Mathf.Clamp(app.Stage.Zoom + (w > 0 ? 0.5f : -0.5f), 1, 6) * GameApp.FactoryDensity;
            }
            if (selected != null && !Line.Stations.Contains(selected)) Select(null);
            painter.Dressing = hall.dressing; painter.Floor = hall.floor; bool plan = Planning && active; painter.Plan = plan; painter.Cars = painter.Workers = !plan;
            app.Stage.Centre = content.View.Project(new Vector3(pan.x, 0, pan.y)) + new Vector2(0, active ? 36f / app.Stage.Scale : 0); app.Stage.Begin(); painter.Draw(active ? selected : null, anim);
            if (active) Interact(mouse, plan); app.Stage.End(new Color(0.03f, 0.034f, 0.05f)); if (!active) return;

            planButton.On = Planning; liveButton.On = !Planning; overlayButton.On = overlays; if (shop.gameObject.activeSelf != plan) shop.gameObject.SetActive(plan); if (plan) UpdateShop();
            var b = Sim.CurrentBook(); stats.text = $"{b.built} built, {b.sold} sold this month\n<color=#9ea4b2>{Line.InProgress} on the floor, {Sim.S.yard.Count} for sale</color>";
            var neck = Line.Bottleneck(); var held = Line.Stations.Find(s => Trouble(s.Status)); bool full = Line.Stations.Exists(s => s.Status == StationStatus.NoOrder);
            neckText.text = held != null ? $"<color=#f0b43c>Held up: {held.Def.name}</color>\n<color=#9ea4b2>{Explain(held)}</color>" : full ? "Stock targets are met\n<color=#9ea4b2>Sales set the pace, not the factory</color>" : neck == null ? "<color=#9ea4b2>No clear bottleneck</color>" : $"Bottleneck: {neck.Def.name}\n<color=#9ea4b2>{neck.CycleSeconds / Sim.DaySeconds:0.0} days per car</color>";
            UpdateMarks(plan || overlays, neck); UpdateDetail(plan);
        }

        void Shift(Vector2 plane)
        {
            if (plane == Vector2.zero) return; var g = content.View.Unproject(content.View.Project(new Vector3(pan.x, 0, pan.y)) + plane); pan = new Vector2(Mathf.Clamp(g.x, 0, Line.Width * 2), Mathf.Clamp(g.z, 0, Line.Depth * 2));
        }

        void UpdateShop()
        {
            int n = Sim.S.hall + 1; bool more = n < Sim.Data.halls.Length; string key = n + "|" + (int)Sim.S.cash; if (key == shopKey) return; shopKey = key;
            for (int i = 0; i < palette.Count; i++) { bool can = Sim.S.cash >= content.Factory.stations[i].cost; palette[i].Label.color = can ? Ui.Ink : Ui.Bad; palette[i].Picture.color = can ? Color.white : new Color(1, 1, 1, 0.45f); }
            expandButton.Label.text = more ? $"{Sim.Data.halls[n].name}  {Gui.Money(Sim.Data.halls[n].cost)}" : "Largest premises"; expandButton.Enabled = more; if (more) expandButton.Label.color = Sim.S.cash >= Sim.Data.halls[n].cost ? Ui.Ink : Ui.Bad;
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
                    var moving = tool == Tool.Move ? selected : null; var d = moving?.Def ?? placing; if (d == null) { SetTool(Tool.Select); break; }
                    string problem = Line.PlacementProblem(cx, cz, moving) ?? (moving == null && Sim.S.cash < d.cost ? $"{d.name} costs {Gui.Money(d.cost)}" : null);
                    painter.Ghost(d, cx, cz, placeDir, problem == null ? new Color(0.3f, 1, 0.4f, 0.4f) : new Color(1, 0.15f, 0.1f, 0.55f));
                    app.Stage.Draw(content.Marker(), FloorPainter.At(cx, cz), problem == null ? new Color(0.2f, 1, 0.3f, 0.8f) : new Color(1, 0.1f, 0.1f, 0.8f));
                    app.Stage.Draw(content.Arrow(placeDir), FloorPainter.At(cx, cz) + FloorPainter.Fwd(placeDir) * 4);
                    app.WorldTip = problem ?? (moving == null ? $"Build for {Gui.Money(d.cost)}. " : "Move here. ") + "[R] turns, [Esc] cancels"; if (!click || problem != null) break;
                    if (moving != null) { Line.Move(moving, cx, cz, placeDir); SetTool(Tool.Select); Broken(moving); }
                    else
                    {
                        string p = Sim.BuyStation(d, cx, cz, placeDir, out var s); if (p != null) { app.Toast(p); break; }
                        Select(s); SetTool(Tool.Connect); app.Toast(CompanySim.NeedsCrew(d) ? "Built. Connect it to the line, then give it somebody to work there" : "Built. Now connect it to the line");
                    }
                    break;
                }
                case Tool.Connect:
                    app.WorldTip = from == null ? "Click the station cars come from" : $"From {from.Def.name}: click the next station"; if (from != null) Ring(from, new Color(0.2f, 0.6f, 1, 0.8f)); if (over != null) Ring(over, new Color(1, 0.8f, 0.2f, 0.6f)); if (!click) break;
                    if (over == null) { from = null; break; } if (from == null) { from = over; break; } Link(from, over); from = null; break;
                case Tool.Sell:
                {
                    Route route = null; if (over == null) foreach (var r in Line.Routes) if (r.Valid && r.Cells.Contains((cx, cz))) route = r;
                    app.WorldTip = over != null ? SellText(over) : route != null ? $"Remove the track {route.From.Def.name} > {route.To.Def.name}" : "Click a station or track"; if (over != null) Ring(over, new Color(1, 0.1f, 0.1f, 0.8f));
                    if (click && over != null) Sell(over); else if (click && route != null) Line.Disconnect(route); break;
                }
                default:
                {
                    Unit near = null; float best = 1.7f; if (over == null && !plan) foreach (var r in Line.Routes) foreach (var u in r.Units) { var p = r.At(u.S); float q = Mathf.Sqrt((p.x - g.x) * (p.x - g.x) + (p.z - g.z) * (p.z - g.z)); if (q < best) { best = q; near = u; } }
                    if (over != null) app.WorldTip = $"<b>{over.Def.name}</b>\n{Explain(over)}\nClick to inspect"; else if (near != null) app.WorldTip = $"<b>{Sim.Model(near.Model).name}</b>\nClick to inspect";
                    if (click) { Select(over); car = near; } break;
                }
            }
        }

        string SellText(Station s) => $"Sell the {s.Def.name.ToLowerInvariant()} for {Gui.Money(Sim.ResaleValue(s))}" + (s.Unit != null || Line.Queue(s) > 0 ? ". Cars inside or on its way are scrapped" : "");
        void Sell(Station s)
        {
            if (selling != s || Time.unscaledTime > sellUntil) { selling = s; sellUntil = Time.unscaledTime + 5; app.Toast(SellText(s) + "? Click again to confirm"); return; }
            selling = null; Sim.SellStation(s); if (selected == s) Select(null); app.Toast("Sold");
        }
        void Link(Station a, Station b)
        {
            foreach (var r in Line.Routes) if (r.From == a && r.To == b) { Line.Disconnect(r); app.Toast("Disconnected"); return; }
            app.Toast(Line.Connect(a, b) ?? $"Connected {a.Def.name} to {b.Def.name}");
        }
        void Broken(Station s) { foreach (var r in Line.Routes) if (!r.Valid && (r.From == s || r.To == s)) { app.Toast($"No free path from {r.From.Def.name} to {r.To.Def.name}. Leave a gap between stations"); return; } }
        void Turn() { if (tool == Tool.Place || tool == Tool.Move) { placeDir = (placeDir + 1) & 3; return; } if (selected == null) return; Line.Move(selected, selected.X, selected.Z, (selected.Dir + 1) & 3); Broken(selected); }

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
                m.Root.anchoredPosition = app.Stage.WorldToScreen(FloorPainter.At(s.X, s.Z) + Vector3.up * 3.9f) * k; bool bad = Trouble(s.Status);
                string icon = bad ? StatusIcon[(int)s.Status] : s == neck ? "bottleneck" : StatusIcon[(int)s.Status]; if (m.Name != icon) { m.Name = icon; m.Icon.texture = Icons.Get(icon); }
                m.Frame.color = bad ? new Color32(128, 92, 24, 250) : s == neck ? new Color32(120, 40, 36, 250) : Ui.Panel; m.Bar.sizeDelta = new Vector2(46 * (s.Unit != null && s.Progress < 1 ? s.Progress : 0), 6);
            }
        }

        UnityEngine.UI.Text detailText;
        void UpdateDetail(bool plan)
        {
            if (car != null && selected == null) { bool there = false; foreach (var r in Line.Routes) there |= r.Units.Contains(car); foreach (var s in Line.Stations) there |= s.Unit == car; if (!there) car = null; }
            bool on = selected != null || car != null; if (detail.gameObject.activeSelf != on) detail.gameObject.SetActive(on); if (!on) return;
            if (selected == null)
            {
                string ck = "car" + car.Id; var m = Sim.Model(car.Model);
                if (ck != detailKey) { detailKey = ck; Ui.Clear(detail); detail.sizeDelta = new Vector2(330, 330); Ui.Label(detail, m.name, 20, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -10, 310, 28); var pic = app.CarPicture(car.Design, 26); Ui.Picture(detail, pic.Color).Pin(0.5f, 1, 0, -44, pic.Width, pic.Height); detailText = Ui.Label(detail, "", 17, TextAnchor.UpperLeft).Pin(0, 0, 18, 12, 296, 150); }
                detailText.text = CarFacts(car); return;
            }
            var st = selected; var crew = Sim.CrewOf(st); string key = st.Id + "|" + plan + "|" + string.Join(",", crew.ConvertAll(w => w.id.ToString())) + "|" + Sim.S.workers.Count;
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
                        var free = Sim.S.workers.FindAll(w => w.station != st.Id); free.Sort((a, b) => (a.station == 0 ? 0 : 1).CompareTo(b.station == 0 ? 0 : 1));
                        if (free.Count > 0) { var next = free[0]; var from = Sim.Station(next.station); Gui.Action(detail, "plus", $"Bring {next.name}", () => (from == null ? "From the office" : $"From the {from.Def.name.ToLowerInvariant()}") + "\nA second and third pair of hands add about 60 % each", () => { app.Toast(Sim.Assign(next, st) ?? $"{next.name} now works here"); detailKey = ""; }, 300, 38).Root.transform.Pin(0.5f, 1, 0, -y, 300, 38); y += 46; }
                        else { Ui.Label(detail, "Everyone works here already", 15, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 1, 0, -y, 300, 26); y += 32; }
                    }
                }
                detailText = Ui.Label(detail, "", 16, TextAnchor.UpperLeft).Pin(0, 1, 18, -y - 4, 296, 190); y += 196;
                if (plan)
                {
                    float x = 16; void B(string icon, string tip, Action a) { Ui.Button(detail, icon, () => tip, a, 46).Root.transform.Pin(0, 1, x, -y, 46, 46); x += 58; }
                    B("right", "Turn  [R]", Turn); B("move", "Move free of charge. Tracks follow", () => { placeDir = st.Dir; SetTool(Tool.Move); }); B("connect", "Connect from here to the next station", () => { SetTool(Tool.Connect); from = st; }); B("trash", SellText(st) + "  [Del]", () => Sell(st)); y += 58;
                }
                detail.sizeDelta = new Vector2(330, y + 8);
            }
            string t = Explain(st) + "\n"; if (CompanySim.NeedsCrew(st.Def)) t += $"<color=#9ea4b2>{(st.Crew > 0 && st.Seconds > 0 ? $"{st.CycleSeconds / Sim.DaySeconds:0.0} days per car" : Work(st.Def))}\nBusy {st.Busy * 100:0} %, blocked {st.Blocked * 100:0} %, waiting {st.Starved * 100:0} %</color>\n"; t += $"<color=#9ea4b2>{st.Completed} cars done</color>";
            if (st.Unit != null) t += "\n\n" + CarFacts(st.Unit); detailText.text = t;
        }
        string CarFacts(Unit u)
        {
            string s = $"<b>{Sim.Model(u.Model).name}</b>, car no. {u.Id}\nParts fitted so far {Gui.Money(u.Cost)}\nWages so far {Gui.Money(u.Labour)}\n"; return s + (u.Checked ? u.Defects == 0 ? "<color=#78cd82>Inspected, no fault found</color>" : "<color=#f0b43c>Inspected</color>" : "<color=#9ea4b2>Not inspected: any faults are still hidden</color>");
        }
    }
}
