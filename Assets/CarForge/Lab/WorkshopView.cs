using System.Collections.Generic;
using CarForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Lab
{
    /// <summary>Assemble, repaint, randomise and inspect a vehicle.</summary>
    public class WorkshopView
    {
        readonly LabApp app; readonly LabContent content; readonly RectTransform root;
        readonly RectTransform slotColumn, optionPanel, paintPanel, infoPanel, strip;
        readonly IconButton[] slotButtons = new IconButton[Catalog.SlotCount];
        readonly Dictionary<string, PixelSprite> thumbs = new Dictionary<string, PixelSprite>();
        readonly UnityEngine.UI.RawImage[] stripImages = new UnityEngine.UI.RawImage[8];
        readonly UnityEngine.UI.RawImage smoothImage;
        readonly IconButton pixelButton, smoothButton;
        PixelSprite free; string freeKey = ""; PixelSprite plinth; string plinthKey = "";
        Slot open = Slot.Front;
        public float Heading = 135, Explode; public bool Smooth, Spin;
        public AssemblyState State = AssemblyState.Finished;
        bool dragging; string stripKey = "";
        float workshopScale = 160, otherScale = 64; // screen pixels per metre, so the framing survives density changes

        public WorkshopView(LabApp app)
        {
            this.app = app; content = app.Content;
            root = Ui.Node(app.UiRoot, "Workshop"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.sizeDelta = Vector2.zero;
            smoothImage = Ui.Picture(root, null); smoothImage.Pin(0.5f, 0.5f, 0, 0, 100, 100);

            slotColumn = Ui.Box(root, "Slots").Pin(0, 1, 12, -80, 104, 852);
            for (int i = 0; i < Catalog.SlotCount; i++)
            {
                var slot = (Slot)i;
                slotButtons[i] = Ui.Button(slotColumn, null, () => $"<b>{SlotName(slot)}</b>\n{content.Catalog.Get(app.Current.modules[(int)slot]).name}", () => { open = slot; RefreshOptions(); }, 86);
                slotButtons[i].Root.transform.Pin(0.5f, 1, 0, -10 - i * 93, 86, 86);
            }
            optionPanel = Ui.Box(root, "Options").Pin(0, 1, 124, -80, 232, 100);
            paintPanel = Ui.Box(root, "Paint").Pin(1, 1, -12, -80, 212, 520);
            infoPanel = Ui.Box(root, "Info").Pin(1, 1, -12, -612, 212, 178);

            var tools = Ui.Box(root, "Tools").Pin(0.5f, 1, 0, -80, 800, 68);
            float x = 10;
            IconButton T(string icon, string tip, System.Action act, string label = null)
            {
                var b = Ui.Button(tools, icon, () => tip, act); b.Root.transform.Pin(0, 0.5f, x, 0, 52, 52); x += 58;
                if (label != null) { Ui.Label(b.Root.transform, label, 14, TextAnchor.LowerRight).Pin(1, 0, -5, 3, 48, 18); b.Picture.rectTransform.anchoredPosition = new Vector2(-3, 5); b.Picture.rectTransform.sizeDelta = new Vector2(30, 30); }
                return b;
            }
            T("dice", "Random vehicle, any mix of eras that fits together  [Space]", () => Randomize(null));
            T("dice", "Random 1930s vehicle", () => Randomize("1930s"), "30s");
            T("dice", "Random 1950s vehicle", () => Randomize("1950s"), "50s");
            T("dice", "Random 1970s vehicle", () => Randomize("1970s"), "70s");
            x += 12;
            T("left", "Turn left  [Q]", () => Heading += 45);
            T("right", "Turn right  [E]", () => Heading -= 45);
            x += 12;
            pixelButton = T("pixels", "Generated pixel sprite", () => { Smooth = false; RefreshButtons(); });
            smoothButton = T("cube", "Source 3D model, for comparison", () => { Smooth = true; RefreshButtons(); });
            x += 12;
            T("explode", "Pull the modules apart  [X]", () => Explode = Explode > 0 ? 0 : 0.8f);
            var states = Ui.Node(tools, "States").Pin(0, 0.5f, x + 4, 0, 210, 52);
            var stateLabel = Ui.Label(states, "Assembly: Finished", 14, TextAnchor.UpperLeft, Ui.Dim).Pin(0, 1, 0, 0, 200, 18);
            Ui.Slider(states, 0, 5, true, 5, v => { State = (AssemblyState)(int)v; stateLabel.text = "Assembly: " + State; }).Pin(0, 0, 0, 2, 200, 28);
            states.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
            Ui.Tooltip(states, () => "Assembly state: " + State + "\nThe same states are used on the production line");

            strip = Ui.Box(root, "Directions").Pin(0.5f, 0, 0, 152, 1000, 112);
            Ui.Tooltip(strip, () => "Generated sprites at their true size, in 8 directions or the 4 diagonals when space is short. Click the stage and drag to turn the vehicle freely");
            for (int i = 0; i < 8; i++) { stripImages[i] = Ui.Picture(strip, null); stripImages[i].Pin(0, 0.5f, 0, 0, 10, 10); }
            RefreshButtons();
        }

        static string SlotName(Slot s) => s == Slot.Front ? "Front section" : s == Slot.Rear ? "Rear section" : s == Slot.Engine ? "Powertrain" : s == Slot.Lamps ? "Headlights" : s.ToString();

        public void Show(bool on)
        {
            bool was = root.gameObject.activeSelf && app.Stage.Zoom > 0 && active;
            root.gameObject.SetActive(on); active = on;
            if (on && !was) { otherScale = app.Stage.Scale; app.Stage.Scale = workshopScale; app.Stage.Visible = true; DesignChanged(); }
            else if (!on && was) { workshopScale = app.Stage.Scale; app.Stage.Scale = otherScale; }
        }
        bool active;

        void RefreshButtons() { pixelButton.On = !Smooth; smoothButton.On = Smooth; }

        public void Randomize(string era) { app.Current = content.Catalog.Randomize(app.Rng, era); DesignChanged(); }

        public void LookChanged() { freeKey = stripKey = ""; }

        public void DesignChanged() { RefreshOptions(); RefreshPaint(); RefreshInfo(); LookChanged(); }

        PixelSprite Thumb(ModuleDef m, int size)
        {
            string key = m.id + size + app.Current.paint + app.Current.paint2;
            if (thumbs.TryGetValue(key, out var s) && s.Alive) return s;
            if (thumbs.Count > 220) { foreach (var t in thumbs.Values) t.Release(); thumbs.Clear(); }
            return thumbs[key] = content.ModuleThumb(m, app.Current, size);
        }

        void RefreshOptions()
        {
            bool recycled = thumbs.Count > 200;
            for (int i = 0; i < Catalog.SlotCount; i++)
            {
                var m = content.Catalog.Get(app.Current.modules[i]); var t = Thumb(m, 78);
                slotButtons[i].SetPicture(t.Color, t.Width, t.Height, 78); slotButtons[i].On = i == (int)open;
            }
            Ui.Clear(optionPanel);
            var list = content.Catalog.InSlot(open);
            Ui.Label(optionPanel, SlotName(open), 18, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -8, 200, 26);
            optionPanel.sizeDelta = new Vector2(232, 48 + (list.Count + 1) / 2 * 112);
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i]; string why = content.Catalog.WhyNot(app.Current, m); string swaps = null;
                if (why != null)
                {
                    var names = content.Catalog.Install(app.Current.Clone(), m)?.ConvertAll(SlotName);
                    swaps = names == null ? null : string.Join(", ", names);
                }
                var b = Ui.Button(optionPanel, null, () => $"<b>{m.name}</b>  <color=#9ea4b2>{m.era}</color>\n{Facts(m)}" +
                    (why == null ? "" : $"\n<color=#f0b43c>Does not fit now: {why}\n" + (swaps == null ? "No valid combination" : $"Click to install and also change: {swaps}") + "</color>"),
                    () => Install(m), 104);
                b.Root.transform.Pin(0, 1, 8 + i % 2 * 110, -40 - i / 2 * 112, 106, 108);
                var t = Thumb(m, 88); b.SetPicture(t.Color, t.Width, t.Height, 92);
                b.On = app.Current.modules[(int)open] == m.id;
                if (why != null) { b.SetBadge("swap"); b.Picture.color = new Color(1, 1, 1, 0.45f); }
            }
            if (recycled) LookChanged();
        }

        static string Facts(ModuleDef m)
        {
            switch (m.Slot)
            {
                case Slot.Chassis: return $"Cabin bay {m.bay:0.00} m, wheels up to {m.maxRadius:0.00} m";
                case Slot.Cabin: return $"Stretches from {m.bayMin:0.00} to {m.bayMax:0.00} m";
                case Slot.Front: return $"Engine room {m.engineBay:0.00} m";
                case Slot.Engine: return $"Length {m.length:0.00} m";
                case Slot.Wheels: return $"Radius {m.radius:0.00} m";
                default: return "Fits " + m.mount.Replace("|", " / ");
            }
        }

        public void Install(ModuleDef m)
        {
            var changed = content.Catalog.Install(app.Current, m);
            if (changed == null) { app.Toast("No valid combination with " + m.name); return; }
            if (changed.Count > 0) app.Toast("Also changed to keep the vehicle buildable: " + string.Join(", ", changed.ConvertAll(SlotName)));
            DesignChanged();
        }

        void RefreshPaint()
        {
            Ui.Clear(paintPanel);
            for (int part = 0; part < 2; part++)
            {
                int which = part; float top = -10 - part * 254;
                Ui.Label(paintPanel, part == 0 ? "Body colour" : "Second colour", 16, TextAnchor.MiddleCenter, Ui.Dim).Pin(0.5f, 1, 0, top, 190, 24);
                for (int i = 0; i < content.Catalog.Data.paints.Length; i++)
                {
                    var p = content.Catalog.Data.paints[i]; bool on = (part == 0 ? app.Current.paint : app.Current.paint2) == p.id;
                    var b = Ui.Button(paintPanel, null, () => p.name, () => { if (which == 0) app.Current.paint = p.id; else app.Current.paint2 = p.id; DesignChanged(); }, 44);
                    b.Root.transform.Pin(0, 1, 12 + i % 4 * 48, top - 28 - i / 4 * 52, 44, 48);
                    b.On = on; b.Picture.texture = Texture2D.whiteTexture; b.Picture.color = Palette.Hex(p.hex); b.Picture.rectTransform.sizeDelta = new Vector2(30, 34);
                }
            }
        }

        void RefreshInfo()
        {
            Ui.Clear(infoPanel);
            var c = content.Catalog; var ch = c.Get(app.Current.modules[0]); var en = c.Get(app.Current.modules[(int)Slot.Engine]); var wh = c.Get(app.Current.modules[(int)Slot.Wheels]);
            float wb = 0; foreach (var s in ch.sockets) if (s.name == "axle.front") wb += s.z; else if (s.name == "axle.rear") wb -= s.z;
            Ui.Label(infoPanel, app.Current.name, 17, TextAnchor.MiddleCenter).Pin(0.5f, 1, 0, -8, 196, 26);
            void Row(int i, string icon, string text, string tip)
            {
                var r = Ui.Node(infoPanel, icon).Pin(0, 1, 14, -40 - i * 32, 184, 30); r.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
                Ui.Picture(r, Icons.Get(icon)).Pin(0, 0.5f, 0, 0, 24, 24); Ui.Label(r, text, 16).Pin(0, 0.5f, 34, 0, 150, 30); Ui.Tooltip(r, () => tip);
            }
            Row(0, "length", $"{wb:0.00} m", "Wheelbase");
            Row(1, "engine", en.name, "Powertrain");
            Row(2, "wheel", $"{wh.radius * 2:0.00} m", "Wheel diameter");
            var errors = c.Validate(app.Current);
            Row(3, errors.Count == 0 ? "check" : "alert", errors.Count == 0 ? "Buildable" : "Problem", errors.Count == 0 ? "Every module fits" : string.Join("\n", errors));
        }

        int SmoothDensity => Mathf.RoundToInt(Mathf.Clamp(app.Stage.Scale, 32, 260));

        public void Tick()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) Heading += 45;
                if (kb.eKey.wasPressedThisFrame) Heading -= 45;
                if (kb.xKey.wasPressedThisFrame) Explode = Explode > 0 ? 0 : 0.8f;
                if (kb.spaceKey.wasPressedThisFrame) { UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); Randomize(null); }
            }
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) dragging = !Ui.PointerOverUi;
                if (!mouse.leftButton.isPressed) dragging = false;
                if (dragging) Heading -= mouse.delta.ReadValue().x * 0.5f;
            }

            var view = content.View; float heading = Mathf.Repeat(view.Yaw + Heading, 360);
            string key = $"{app.Current.Key}|{State}|{heading:0}|{Explode:0.0}|{content.LookKey}|{Smooth}|{app.Stage.Zoom}";
            if (key != freeKey || free == null || !free.Alive)
            {
                free?.Release(); freeKey = key;
                var style = Smooth ? content.Style.Smooth(SmoothDensity) : content.Style;
                free = content.VehicleOnce(app.Current, State, heading, view, style, Explode);
            }
            if (plinth == null || !plinth.Alive || plinthKey != content.LookKey)
            {
                plinth?.Release(); plinthKey = content.LookKey;
                var items = new List<DrawItem>();
                foreach (var g in content.Meshes("plinth", new[] { "lathe concrete p=-0.30,3.3;-0.06,3.3;0,3.22;0,0 seg=48 rot=0,0,90", "lathe hazard p=0.0,3.10;0.012,3.10;0.012,2.98;0.0,2.98 seg=48 rot=0,0,90", "lathe steel p=-0.16,3.34;-0.10,3.34 seg=48 rot=0,0,90" }))
                    items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
                plinth = content.Forge.Render(items, content.Palette, view, content.Style, Layers.Solid);
            }
            // Keep the vehicle clear of the strip at the bottom of the screen.
            app.Stage.Centre = view.Project(new Vector3(0, Explode > 0 ? 0.9f : 0.5f, 0)) - new Vector2(0, 70f * Screen.height / 1080f / (app.Stage.Zoom * content.Style.Density));
            app.Stage.Begin();
            app.Stage.Draw(plinth, new Vector3(0, -0.02f, 0));
            if (!Smooth) app.Stage.Draw(free, Vector3.zero);
            app.Stage.End(new Color(0.055f, 0.062f, 0.085f));

            smoothImage.enabled = Smooth;
            if (Smooth)
            {
                var p = app.Stage.WorldToScreen(Vector3.zero); float k = ((RectTransform)root.root).rect.width / Screen.width;
                smoothImage.texture = free.Color;
                float ratio = app.Stage.Scale / SmoothDensity * k;
                smoothImage.Pin(0, 0, p.x * k - free.Pivot.x * ratio, p.y * k - free.Pivot.y * ratio, free.Width * ratio, free.Height * ratio);
            }

            string sk = app.Current.Key + State + content.LookKey;
            if (sk != stripKey)
            {
                stripKey = sk; int scale = content.Style.Density <= 24 ? 2 : 1; float size = 0;
                for (int i = 0; i < 8; i++) size += content.Vehicle(app.Current, State, view.Yaw + i * 45).Width * scale + 14;
                float x = 14; if (size > 1500 && scale > 1) { size = (size - 112) / scale + 112; scale = 1; }
                bool half = size > 1500; // high densities: only the diagonal views fit at true size
                for (int i = 0; i < 8; i++)
                {
                    stripImages[i].enabled = !half || i % 2 == 1; if (!stripImages[i].enabled) { stripImages[i].texture = Texture2D.blackTexture; continue; }
                    var s = content.Vehicle(app.Current, State, view.Yaw + i * 45);
                    stripImages[i].texture = s.Color; stripImages[i].Pin(0, 0.5f, x, 0, s.Width * scale, s.Height * scale); x += s.Width * scale + 14;
                }
                strip.sizeDelta = new Vector2(x, 150);
            }
            else for (int i = 0; i < 8; i++) if (stripImages[i].texture == null) { stripKey = ""; break; } // evicted
        }
    }

    /// <summary>The same vehicle in both presentations at four densities, all shown at equal physical size.</summary>
    public class CompareView
    {
        static readonly int[] Density = { 16, 24, 32, 48 };
        const int Scale = 96;
        readonly LabApp app; readonly RectTransform root; string key = "";
        readonly List<PixelSprite> made = new List<PixelSprite>();
        readonly UnityEngine.UI.RawImage[] images = new UnityEngine.UI.RawImage[8];
        public float Heading = 135; bool dragging;

        public CompareView(LabApp app)
        {
            this.app = app;
            root = Ui.Node(app.UiRoot, "Compare"); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.sizeDelta = Vector2.zero;
            var bg = root.gameObject.AddComponent<UnityEngine.UI.Image>(); bg.color = new Color32(86, 88, 96, 255); bg.raycastTarget = false;
            for (int r = 0; r < 2; r++)
            {
                Ui.Label(root, r == 0 ? "Isometric" : "Angled top-down", 22, TextAnchor.MiddleLeft).Pin(0, 1, 30, r == 0 ? -84 : -520, 400, 30);
                for (int c = 0; c < 4; c++)
                {
                    images[r * 4 + c] = Ui.Picture(root, null); images[r * 4 + c].Pin(0.5f, 1, 0, 0, 10, 10);
                    if (r == 0) Ui.Label(root, $"{Density[c]} px/m, shown at {Scale / Density[c]}x", 18, TextAnchor.MiddleCenter).Pin(0.5f, 0, (c - 1.5f) * 472, 24, 400, 30);
                }
            }
            var dice = Ui.Button(root, "dice", () => "Random vehicle  [Space]", () => app.Workshop.Randomize(null)); dice.Root.transform.Pin(0.5f, 1, 0, -78, 52, 52);
            Ui.Button(root, "left", () => "Turn left  [Q]", () => Heading += 45).Root.transform.Pin(0.5f, 1, -60, -78, 52, 52);
            Ui.Button(root, "right", () => "Turn right  [E]", () => Heading -= 45).Root.transform.Pin(0.5f, 1, 60, -78, 52, 52);
        }

        public void Show(bool on) { root.gameObject.SetActive(on); if (on) app.Stage.Visible = false; else { app.Stage.Visible = true; } }
        public void LookChanged() => key = "";

        public void Tick()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) Heading += 45;
                if (kb.eKey.wasPressedThisFrame) Heading -= 45;
                if (kb.spaceKey.wasPressedThisFrame) { UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); app.Workshop.Randomize(null); }
            }
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) dragging = !Ui.PointerOverUi;
                if (!mouse.leftButton.isPressed) dragging = false;
                if (dragging) Heading -= mouse.delta.ReadValue().x * 0.5f;
            }
            string k = $"{app.Current.Key}|{Heading:0}|{app.Content.Style.Key}|{app.TopView.Key}";
            if (k == key && made.Count == 8 && made[0].Alive) return;
            key = k;
            foreach (var s in made) s.Release(); made.Clear();
            for (int r = 0; r < 2; r++) for (int c = 0; c < 4; c++)
            {
                var view = r == 0 ? ViewMode.Isometric : app.TopView; var st = app.Content.Style.Clone(); st.Density = Density[c];
                var s = app.Content.VehicleOnce(app.Current, AssemblyState.Finished, view.Yaw + Heading, view, st); made.Add(s);
                int z = Scale / Density[c]; var img = images[r * 4 + c]; img.texture = s.Color;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); img.rectTransform.pivot = new Vector2((float)s.Pivot.x / s.Width, (float)s.Pivot.y / s.Height);
                img.rectTransform.anchoredPosition = new Vector2((c - 1.5f) * 472, r == 0 ? 170 : -280); img.rectTransform.sizeDelta = new Vector2(s.Width, s.Height) * z;
            }
        }
    }
}
