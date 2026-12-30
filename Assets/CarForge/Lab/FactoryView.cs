using System;
using System.Collections.Generic;
using CarForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Lab
{
    /// <summary>Shows and edits the production line. Reads the simulation, never drives its results.</summary>
    public class FactoryView
    {
        enum Tool { Select, Place, Move, Connect, Delete }

        public const int Width = 26, Depth = 16;
        readonly LabApp app; readonly LabContent content; readonly RectTransform root, overlay, detail;
        public readonly FactorySim Sim = new FactorySim(Width, Depth);
        readonly Dictionary<Station, Overlay> overlays = new Dictionary<Station, Overlay>();
        readonly List<IconButton> palette = new List<IconButton>(); readonly List<PixelSprite> sprites = new List<PixelSprite>();
        readonly IconButton playButton, speedButton, connectButton, deleteButton;
        readonly UnityEngine.UI.Text speedText, outText, wipText, doneText, neckText;
        readonly UnityEngine.UI.RawImage neckIcon;
        Tool tool; StationDef placing; int placeDir = 1; Station selected, connectFrom; string detailKey = "";
        Vector2 pan = new Vector2(float.NaN, 0); int speed = 1, mix; bool panning; float anim;
        readonly Dictionary<(int, int), int> belts = new Dictionary<(int, int), int>(); // cell -> direction, 4 = turntable

        readonly StationShow show; readonly List<Rect> taken = new List<Rect>(); (int x, int z)? ghost;

        class Overlay { public RectTransform Root; public UnityEngine.UI.RawImage Icon; public RectTransform Bar; public UnityEngine.UI.Image BarImage, Frame; public string IconName; }

        public FactoryView(LabApp app)
        {
            this.app = app; content = app.Content;
            root = Ui.Node(app.UiRoot, "Factory"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.sizeDelta = Vector2.zero;
            overlay = Ui.Node(root, "StationMarks"); overlay.anchorMin = overlay.anchorMax = overlay.pivot = Vector2.zero;
            Sim.NextDesign = NextDesign; show = new StationShow(app);

            var side = Ui.Box(root, "Stations").Pin(0, 1, 12, -80, 116, 118 * 6 + 14 + 60);
            for (int i = 0; i < content.Factory.stations.Length; i++)
            {
                var d = content.Factory.stations[i];
                var b = Ui.Button(side, null, () => $"<b>{d.name}</b>\n{d.tip}\n<color=#9ea4b2>{d.seconds:0} s per vehicle with one worker</color>\nClick, then click the floor to build", () => Begin(d), 100);
                b.Root.transform.Pin(0.5f, 1, 0, -10 - i * 118, 100, 112);
                var s = content.StationThumb(d, content.Catalog.FromPreset(content.Catalog.Data.presets[2]), 98);
                sprites.Add(s); b.SetPicture(s.Color, s.Width, s.Height, 98); palette.Add(b);
            }
            connectButton = Ui.Button(side, "connect", () => "Connect two stations, or disconnect them again  [C]", () => SetTool(tool == Tool.Connect ? Tool.Select : Tool.Connect), 46);
            connectButton.Root.transform.Pin(0, 0, 8, 8, 46, 46);
            deleteButton = Ui.Button(side, "trash", () => "Remove stations or conveyors  [Del]", () => SetTool(tool == Tool.Delete ? Tool.Select : Tool.Delete), 46);
            deleteButton.Root.transform.Pin(1, 0, -8, 8, 46, 46);

            var bar = Ui.Box(root, "Controls").Pin(0.5f, 1, 0, -80, 820, 68); float x = 10;
            IconButton T(string icon, Func<string> tip, Action act) { var b = Ui.Button(bar, icon, tip, act); b.Root.transform.Pin(0, 0.5f, x, 0, 52, 52); x += 58; return b; }
            playButton = T("play", () => Sim.Running ? "Stop production  [Space]" : "Start production  [Space]", TogglePlay);
            speedButton = T("speed", () => $"Speed {speed}x. Click for the next step  [F]", CycleSpeed);
            speedText = Ui.Label(speedButton.Root.transform, "1x", 14, TextAnchor.LowerRight).Pin(1, 0, -5, 2, 40, 18);
            T("reset", () => "Clear all vehicles and statistics", () => { Sim.ResetProduction(); });
            T("factory", () => "Restore the example line", () => { DefaultLayout(); });
            UnityEngine.UI.Text Stat(string icon, string tip, float w, out UnityEngine.UI.RawImage pic)
            {
                x += 10; var n = Ui.Node(bar, icon).Pin(0, 0.5f, x, 0, w, 52); n.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
                pic = Ui.Picture(n, Icons.Get(icon)); pic.Pin(0, 0.5f, 0, 0, 36, 36); Ui.Tooltip(n, () => tip); x += w;
                return Ui.Label(n, "", 19).Pin(0, 0.5f, 44, 0, w - 44, 50);
            }
            outText = Stat("clock", "Finished vehicles per minute, last two minutes", 118, out _);
            wipText = Stat("wip", "Vehicles on the line", 90, out _);
            doneText = Stat("flag", "Finished vehicles since the last reset", 100, out _);
            neckText = Stat("bottleneck", "The step holding back the line: it never waits for vehicles and is never blocked.\nAdd a worker, or build a second station and connect it in parallel", 230, out neckIcon);
            detail = Ui.Box(root, "Detail").Pin(1, 1, -12, -80, 250, 268);
            detail.gameObject.SetActive(false);
            DefaultLayout();
        }

        VehicleDefinition NextDesign()
        {
            var list = new List<VehicleDefinition>(); foreach (var g in app.Garage) if (app.InProduction.Contains(g)) list.Add(g);
            return list.Count == 0 ? app.Current.Clone() : list[mix++ % list.Count].Clone();
        }

        public void DefaultLayout()
        {
            while (Sim.Stations.Count > 0) Sim.Remove(Sim.Stations[0]);
            Sim.ResetProduction(); selected = null;
            BuildExample(Sim, content.Factory.stations);
        }

        /// <summary>U-shaped starter line. Finishing is deliberately the slowest step, with free floor beside it.</summary>
        public static Station[] BuildExample(FactorySim sim, StationDef[] d)
        {
            var s = new[] { sim.Place(d[0], 4, 11, 1), sim.Place(d[1], 8, 11, 1), sim.Place(d[2], 12, 11, 1), sim.Place(d[3], 12, 6, 3), sim.Place(d[4], 7, 6, 3), sim.Place(d[5], 3, 6, 3) };
            for (int i = 0; i < 5; i++) sim.Connect(s[i], s[i + 1]);
            return s;
        }

        public void Show(bool on)
        {
            bool was = root.gameObject.activeSelf && active;
            root.gameObject.SetActive(on); active = on;
            if (on) { if (float.IsNaN(pan.x)) pan = new Vector2(16.5f, 17f); app.Stage.Visible = true; }
            else if (was) { StorePan(); SetTool(Tool.Select); }
        }
        bool active;
        public void LookAt(Station s) { var c = At(s.X, s.Z); pan = new Vector2(c.x, c.z); }
        void StorePan() { var g = content.View.Unproject(app.Stage.Centre); pan = new Vector2(g.x, g.z); }

        void TogglePlay() => Sim.Running = !Sim.Running;
        void CycleSpeed() => SetSpeed(speed == 1 ? 2 : speed == 2 ? 4 : speed == 4 ? 8 : 1);
        public void SetSpeed(int s) { speed = s; speedText.text = s + "x"; }

        void SetTool(Tool t)
        {
            tool = t; connectFrom = null; if (t != Tool.Place) placing = null;
            connectButton.On = t == Tool.Connect; deleteButton.On = t == Tool.Delete;
            for (int i = 0; i < palette.Count; i++) palette[i].On = placing == content.Factory.stations[i];
        }
        void Begin(StationDef d) { bool same = placing == d; placing = same ? null : d; SetTool(same ? Tool.Select : Tool.Place); }
        public void Select(Station s) { selected = s; detailKey = ""; }

        // ------------------------------------------------------------ frame

        public void Tick()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) { UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); TogglePlay(); }
                if (kb.fKey.wasPressedThisFrame) CycleSpeed();
                if (kb.cKey.wasPressedThisFrame) SetTool(tool == Tool.Connect ? Tool.Select : Tool.Connect);
                if (kb.escapeKey.wasPressedThisFrame) { SetTool(Tool.Select); Select(null); }
                if (kb.deleteKey.wasPressedThisFrame) { if (selected != null) Remove(selected); else SetTool(Tool.Delete); }
                if (kb.rKey.wasPressedThisFrame) Rotate();
                var d = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                Shift(d * (Time.unscaledDeltaTime * 500f / (app.Stage.Zoom * content.Style.Density)));
            }
            if (mouse != null)
            {
                bool press = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                if (press && !panning) panning = !Ui.PointerOverUi; else if (!press) panning = false;
                if (panning) Shift(-mouse.delta.ReadValue() / (app.Stage.Zoom * content.Style.Density));
            }

            Sim.Advance(Mathf.Min(Time.unscaledDeltaTime, 0.1f) * speed);
            if (Sim.Running) anim += Time.unscaledDeltaTime * Mathf.Min(speed, 3);

            app.Stage.Centre = content.View.Project(new Vector3(pan.x, 0, pan.y));
            app.Stage.Begin();
            DrawWorld();
            Interact(mouse);
            app.Stage.End(new Color(0.03f, 0.034f, 0.05f));
            UpdateMarks(); UpdateStats(); UpdateDetail();
        }

        void Shift(Vector2 plane)
        {
            if (plane == Vector2.zero) return;
            var g = content.View.Unproject(content.View.Project(new Vector3(pan.x, 0, pan.y)) + plane);
            pan = new Vector2(Mathf.Clamp(g.x, 0, Width * 2), Mathf.Clamp(g.z, 0, Depth * 2));
        }

        static Vector3 At(int cx, int cz) { var c = FactorySim.Centre(cx, cz); return new Vector3(c.x, 0, c.z); }
        static Vector3 Fwd(int dir) => new Vector3(FactorySim.DX[dir], 0, FactorySim.DZ[dir]);

        void DrawWorld()
        {
            var st = app.Stage;
            st.Draw(content.Hall(Width, Depth), Vector3.zero);
            belts.Clear();
            foreach (var r in Sim.Routes)
            {
                if (!r.Valid) continue;
                int inDir = r.From.Dir;
                for (int i = 0; i < r.Cells.Count; i++)
                {
                    var c = r.Cells[i]; int outDir = r.To.Dir;
                    if (i + 1 < r.Cells.Count) { var n = r.Cells[i + 1]; for (int k = 0; k < 4; k++) if (c.x + FactorySim.DX[k] == n.x && c.z + FactorySim.DZ[k] == n.z) outDir = k; }
                    int kind = inDir == outDir ? inDir : 4;
                    belts[c] = belts.TryGetValue(c, out int old) && old != kind ? 4 : kind;
                    inDir = outDir;
                }
            }
            int beltFrame = (int)(anim * 10) % LabContent.BeltFrames;
            foreach (var b in belts) st.Draw(content.Belt(b.Value, beltFrame), At(b.Key.Item1, b.Key.Item2));

            foreach (var s in Sim.Stations)
            {
                var tint = s == selected ? new Color(1, 0.85f, 0.5f, 0.05f) : default; float p = Sim.VisualProgress(s);
                DrawStation(s.Def, s.X, s.Z, s.Dir, s.Status == StationStatus.Working, s.Crew, tint, beltFrame);
                if (s.Def.Out >= 0) show.Draw(s.Def, At(s.X, s.Z), s.Dir, p, Sim.Arrival(s), s.Unit?.Design, s.Reserved?.Design, anim, tint);
                else if (s.Unit != null) DrawVehicle(s.Unit, At(s.X, s.Z) + Fwd(s.Dir) * (Mathf.SmoothStep(0, 1, (p - 0.3f) / 0.7f) * 4.6f), s.Dir * 90);
            }
            DrawProps();
            foreach (var r in Sim.Routes)
                foreach (var u in r.Units)
                {
                    var a = r.At(u.S - 1.3f); var b = r.At(u.S + 1.3f);
                    DrawVehicle(u, new Vector3((a.x + b.x) / 2, 0, (a.z + b.z) / 2), Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg);
                }
            if (selected != null) st.Draw(content.Marker(), At(selected.X, selected.Z));
        }

        /// <summary>Decoration gives way: anything touching a station, a conveyor or the placement ghost is not drawn.</summary>
        void DrawProps()
        {
            taken.Clear();
            void Block(float x, float z, float half) => taken.Add(new Rect(x - half, z - half, half * 2, half * 2));
            foreach (var s in Sim.Stations) { var c = At(s.X, s.Z); Block(c.x, c.z, 2.95f); }
            foreach (var b in belts.Keys) { var c = At(b.Item1, b.Item2); Block(c.x, c.z, 1.05f); }
            if (ghost.HasValue) { var c = At(ghost.Value.x, ghost.Value.z); Block(c.x, c.z, 2.95f); }
            foreach (var s in Sim.Stations)
            {
                var f = Fwd(s.Dir); var right = Fwd((s.Dir + 1) & 3); var c = At(s.X, s.Z);
                foreach (var n in s.Def.nearby) { var p = c + right * n.x + f * n.z; DrawProp(n.prop, p.x, p.z, n.turn + s.Dir); }
            }
            foreach (var n in content.Factory.dressing) DrawProp(n.prop, n.x, n.z, n.turn);
            ghost = null;
        }

        void DrawProp(string id, float x, float z, int turn)
        {
            var d = content.PropInfo(id); bool side = (turn & 1) == 1; float w = side ? d.d : d.w, l = side ? d.w : d.d;
            var area = new Rect(x - w / 2, z - l / 2, w, l);
            if (area.xMin < 0.1f || area.yMin < 0.1f || area.xMax > Width * 2 - 0.05f || area.yMax > Depth * 2 - 0.05f) return;
            foreach (var t in taken) if (t.Overlaps(area)) return;
            taken.Add(area);
            app.Stage.Draw(content.Prop(id, turn), new Vector3(x, 0, z));
        }

        void DrawStation(StationDef d, int x, int z, int dir, bool working, int crew, Color tint, int beltFrame)
        {
            var p = At(x, z); var f = Fwd(dir);
            for (int i = -1; i <= 1; i++) app.Stage.Draw(content.Belt(dir, beltFrame), p + f * (i * 2), tint);
            app.Stage.Draw(content.Station(d, dir), p, tint);
            var right = Fwd((dir + 1) & 3);
            for (int i = 0; i < crew; i++)
            {
                float side = d.crew[i * 2], along = d.crew[i * 2 + 1];
                app.Stage.Draw(content.Worker(dir * 90 + (side < 0 ? 90 : -90), working ? (int)(anim * 6 + i * 2 + x) & 3 : 0), p + right * side + f * along, tint);
            }
        }

        void DrawVehicle(Unit u, Vector3 p, float heading) => app.Stage.Draw(content.Vehicle(u.Design, u.State, heading, u.State < AssemblyState.Finished), p + Vector3.up * 0.10f);

        // ------------------------------------------------------------ tools

        void Interact(Mouse mouse)
        {
            app.FactoryTip = null;
            if (mouse == null || Ui.PointerOverUi) return;
            var g = app.Stage.ScreenToGround(mouse.position.ReadValue());
            int cx = Mathf.FloorToInt(g.x / 2), cz = Mathf.FloorToInt(g.z / 2);
            bool click = mouse.leftButton.wasPressedThisFrame; var over = Sim.StationAt(cx, cz);
            switch (tool)
            {
                case Tool.Place: case Tool.Move:
                {
                    var moving = tool == Tool.Move ? selected : null; var d = moving != null ? moving.Def : placing;
                    if (d == null) { SetTool(Tool.Select); break; }
                    string problem = Sim.PlacementProblem(cx, cz, moving);
                    var tint = problem == null ? new Color(0.3f, 1, 0.4f, 0.4f) : new Color(1, 0.15f, 0.1f, 0.55f); ghost = (cx, cz);
                    DrawStation(d, cx, cz, placeDir, false, 0, tint, 0);
                    show.Draw(d, At(cx, cz), placeDir, 0, 0, null, null, 0, tint);
                    app.Stage.Draw(content.Marker(), At(cx, cz), problem == null ? new Color(0.2f, 1, 0.3f, 0.8f) : new Color(1, 0.1f, 0.1f, 0.8f));
                    app.FactoryTip = problem ?? "Click to build, [R] turns, [Esc] cancels";
                    if (!click || problem != null) break;
                    if (moving != null) { Sim.Move(moving, cx, cz, placeDir); SetTool(Tool.Select); WarnBroken(moving); }
                    else { Select(Sim.Place(d, cx, cz, placeDir)); SetTool(Tool.Connect); app.Toast("Now connect it: click the station before it, then this one"); }
                    break;
                }
                case Tool.Connect:
                    app.FactoryTip = connectFrom == null ? "Click the station vehicles come from" : $"From {connectFrom.Def.name}: click the next station";
                    if (connectFrom != null) app.Stage.Draw(content.Marker(), At(connectFrom.X, connectFrom.Z), new Color(0.2f, 0.6f, 1, 0.8f));
                    if (over != null) app.Stage.Draw(content.Marker(), At(over.X, over.Z), new Color(1, 0.8f, 0.2f, 0.6f));
                    if (!click) break;
                    if (over == null) { connectFrom = null; break; }
                    if (connectFrom == null) { connectFrom = over; break; }
                    ToggleRoute(connectFrom, over);
                    connectFrom = null;
                    break;
                case Tool.Delete:
                {
                    Route route = null; if (over == null) foreach (var r in Sim.Routes) if (r.Valid && r.Cells.Contains((cx, cz))) route = r;
                    app.FactoryTip = over != null ? "Remove " + over.Def.name : route != null ? $"Remove conveyor {route.From.Def.name} > {route.To.Def.name}" : "Click a station or conveyor to remove it";
                    if (over != null) app.Stage.Draw(content.Marker(), At(over.X, over.Z), new Color(1, 0.1f, 0.1f, 0.8f));
                    if (click && over != null) Remove(over); else if (click && route != null) Sim.Disconnect(route);
                    break;
                }
                default:
                    if (over != null) app.FactoryTip = Describe(over);
                    if (click) Select(over);
                    break;
            }
        }

        public void ToggleRoute(Station a, Station b)
        {
            foreach (var r in Sim.Routes) if (r.From == a && r.To == b) { Sim.Disconnect(r); app.Toast("Disconnected"); return; }
            var problem = Sim.Connect(a, b);
            app.Toast(problem ?? $"Connected {a.Def.name} to {b.Def.name}");
        }

        void WarnBroken(Station s)
        {
            foreach (var r in Sim.Routes) if (!r.Valid && (r.From == s || r.To == s)) { app.Toast($"No free path from {r.From.Def.name} to {r.To.Def.name}. Move a station to reconnect"); return; }
        }

        void Rotate()
        {
            if (tool == Tool.Place || tool == Tool.Move) { placeDir = (placeDir + 1) & 3; return; }
            if (selected == null) return;
            Sim.Move(selected, selected.X, selected.Z, selected.Dir + 1); WarnBroken(selected);
        }

        void Remove(Station s) { Sim.Remove(s); if (selected == s) Select(null); }

        // ------------------------------------------------------------ readouts

        static readonly string[] StatusIcon = { "pause", "work", "wait", "block", "unplug" };
        static readonly string[] StatusText = { "Production stopped", "Working", "Waiting for vehicles", "Blocked: the next step has no room", "Not connected" };

        string Describe(Station s) => $"<b>{s.Def.name}</b>\n{StatusText[(int)s.Status]}\nBusy {s.Busy:P0}, blocked {s.Blocked:P0}, waiting {s.Starved:P0}\n{s.CycleSeconds:0.0} s per vehicle, {Sim.Queue(s)} approaching, {s.Completed} done" +
            (Sim.Bottleneck() == s ? "\n<color=#ec6858>Bottleneck: every other step has time to spare</color>" : "");

        void UpdateMarks()
        {
            float k = ((RectTransform)app.UiRoot).rect.width / Screen.width;
            var neck = Sim.Bottleneck();
            var gone = new List<Station>(); foreach (var o in overlays.Keys) if (!Sim.Stations.Contains(o)) gone.Add(o);
            foreach (var g in gone) { UnityEngine.Object.Destroy(overlays[g].Root.gameObject); overlays.Remove(g); }
            foreach (var s in Sim.Stations)
            {
                if (!overlays.TryGetValue(s, out var o))
                {
                    o = overlays[s] = new Overlay { Root = Ui.Box(overlay, "Mark").Pin(0, 0, 0, 0, 62, 50) };
                    o.Frame = o.Root.GetComponent<UnityEngine.UI.Image>(); o.Frame.raycastTarget = false; o.Root.pivot = new Vector2(0.5f, 0);
                    o.Icon = Ui.Picture(o.Root, null); o.Icon.Pin(0.5f, 1, 0, -5, 30, 30);
                    var back = Ui.Node(o.Root, "Back").gameObject.AddComponent<UnityEngine.UI.Image>(); back.color = new Color32(20, 22, 30, 255); back.raycastTarget = false; back.Pin(0, 0, 6, 6, 50, 7);
                    o.BarImage = Ui.Node(o.Root, "Bar").gameObject.AddComponent<UnityEngine.UI.Image>(); o.BarImage.raycastTarget = false; o.Bar = o.BarImage.Pin(0, 0, 6, 6, 1, 7).rectTransform;
                }
                o.Root.anchoredPosition = app.Stage.WorldToScreen(At(s.X, s.Z) + Vector3.up * 4.4f) * k;
                string icon = s == neck ? "bottleneck" : StatusIcon[(int)s.Status];
                if (o.IconName != icon) { o.IconName = icon; o.Icon.texture = Icons.Get(icon); }
                o.Frame.color = s == neck ? new Color32(120, 40, 36, 250) : Ui.Panel;
                float v = s.Unit != null && s.Progress < 1 ? s.Progress : 0;
                o.Bar.sizeDelta = new Vector2(50 * v, 7); o.BarImage.color = s == neck ? Ui.Bad : Ui.Good;
            }
        }

        void UpdateStats()
        {
            playButton.Picture.texture = Icons.Get(Sim.Running ? "pause" : "play"); playButton.On = Sim.Running;
            outText.text = $"{Sim.OutputPerMinute:0.0}/min"; wipText.text = Sim.InProgress.ToString(); doneText.text = Sim.Produced.ToString();
            var n = Sim.Bottleneck(); neckText.text = n == null ? "No bottleneck" : n.Def.name; neckText.fontSize = 16; neckText.color = n == null ? Ui.Dim : Ui.Bad; neckIcon.color = n == null ? new Color(1, 1, 1, 0.3f) : Color.white;
        }

        UnityEngine.UI.Text detailText;
        void UpdateDetail()
        {
            detail.gameObject.SetActive(selected != null);
            if (selected == null) return;
            var s = selected; string key = s.Id + "|" + s.Crew;
            if (key != detailKey)
            {
                detailKey = key; Ui.Clear(detail);
                Ui.Label(detail, s.Def.name, 18, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -8, 236, 26);
                for (int i = 0; i < FactorySim.MaxCrew; i++)
                {
                    int c = i + 1; var b = Ui.Button(detail, "worker", () => $"{c} worker{(c > 1 ? "s" : "")}: {s.Def.seconds / (1 + 0.6f * (c - 1)):0.0} s per vehicle", () => s.Crew = c, 46);
                    b.Root.transform.Pin(0, 1, 14 + i * 52, -40, 46, 46); b.On = i < s.Crew; if (i >= s.Crew) b.Picture.color = new Color(1, 1, 1, 0.35f);
                }
                detailText = Ui.Label(detail, "", 16, TextAnchor.UpperLeft, Ui.Dim).Pin(0, 1, 14, -96, 226, 110);
                float x = 14;
                void B(string icon, string tip, Action a) { Ui.Button(detail, icon, () => tip, a, 46).Root.transform.Pin(0, 0, x, 12, 46, 46); x += 56; }
                B("right", "Turn  [R]", Rotate);
                B("move", "Move to another place. Conveyors follow", () => { placeDir = s.Dir; SetTool(Tool.Move); });
                B("connect", "Connect from here to the next station", () => { SetTool(Tool.Connect); connectFrom = s; });
                B("trash", "Remove  [Del]", () => Remove(s));
            }
            detailText.text = $"{StatusText[(int)s.Status]}\nBusy {s.Busy:P0}\nBlocked {s.Blocked:P0}\nWaiting {s.Starved:P0}\n{s.CycleSeconds:0.0} s per vehicle";
        }
    }
}
