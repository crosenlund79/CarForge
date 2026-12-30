using System;
using System.Collections.Generic;
using System.IO;
using CarForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CarForge.Lab
{
    /// <summary>Entry point of the M000 visual lab: shared state, top bar, developer panel, tooltips.</summary>
    public class LabApp : MonoBehaviour
    {
        /// <summary>Set by the game: leaves the lab instead of quitting the program.</summary>
        public static Action Leave;
        public enum Mode { Workshop, Factory, Compare }

        [Serializable] class GarageFile { public List<VehicleDefinition> designs = new List<VehicleDefinition>(); public List<string> inProduction = new List<string>(); }

        public LabContent Content { get; private set; }
        public VehicleDefinition Current;
        public readonly List<VehicleDefinition> Garage = new List<VehicleDefinition>();
        public readonly HashSet<VehicleDefinition> InProduction = new HashSet<VehicleDefinition>();
        public const int GarageSize = 10;
        public Mode ActiveMode { get; private set; }
        public Transform UiRoot { get; private set; }
        public Stage Stage { get; private set; }
        public WorkshopView Workshop { get; private set; }
        public FactoryView FactoryScreen { get; private set; }
        public CompareView Comparison { get; private set; }
        public bool Persist = true;

        readonly IconButton[] modeButtons = new IconButton[3];
        IconButton isoButton, topButton, devButton;
        RectTransform devPanel, tipBox, toastBox, garageBox;
        UnityEngine.UI.Text tipText, toastText, devStats, fpsText;
        float toastUntil, smoothDt = 0.016f;
        string benchResult = "";
        public ViewMode TopView = ViewMode.TopDown;
        readonly List<PixelSprite> garageSprites = new List<PixelSprite>();
        public readonly System.Random Rng = new System.Random();

        static readonly int[] Densities = { 16, 24, 32, 48, 64 };
        readonly IconButton[] densityButtons = new IconButton[4]; RectTransform densityBox;

        void Awake()
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; // one number format in the interface
            QualitySettings.vSyncCount = 1;
            Application.runInBackground = true;
            Ui.EnsureEventSystem();
            UiRoot = Ui.Canvas("LabUi", 10, true).transform;
            try { Content = new LabContent(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                Ui.Label(UiRoot, "CarForge could not start: " + e.Message, 26, TextAnchor.MiddleCenter, Ui.Bad).Pin(0.5f, 0.5f, 0, 0, 1400, 200);
                enabled = false; return;
            }
            Persist = !Autopilot.Requested;
            LoadGarage();
            Current = Garage[1].Clone();
            Stage = new Stage(Content);
            Workshop = new WorkshopView(this); FactoryScreen = new FactoryView(this); Comparison = new CompareView(this);
            BuildTopBar(); BuildDevPanel(); BuildGarage(); BuildOverlays();
            SetMode(Mode.Workshop);
            if (Autopilot.Requested) gameObject.AddComponent<Autopilot>().App = this;
        }

        // ------------------------------------------------------------ garage

        string GaragePath => Path.Combine(Application.persistentDataPath, "garage.json");

        void LoadGarage()
        {
            if (Persist && File.Exists(GaragePath))
                try
                {
                    var file = JsonUtility.FromJson<GarageFile>(File.ReadAllText(GaragePath));
                    foreach (var d in file.designs)
                    {
                        if (d.modules == null || d.modules.Length != Catalog.SlotCount || Content.Catalog.Validate(d).Count > 0) continue; // content changed since it was saved
                        Garage.Add(d);
                        if (file.inProduction.Contains(d.Key)) InProduction.Add(d);
                    }
                }
                catch (Exception e) { Debug.LogWarning("[CarForge] garage file ignored: " + e.Message); }
            if (Garage.Count < 2)
            {
                Garage.Clear(); InProduction.Clear();
                foreach (var p in Content.Catalog.Data.presets) Garage.Add(Content.Catalog.FromPreset(p));
                for (int i = 0; i < 3; i++) InProduction.Add(Garage[i]);
            }
        }

        public void SaveGarage()
        {
            if (!Persist) return;
            var f = new GarageFile { designs = Garage };
            foreach (var d in InProduction) f.inProduction.Add(d.Key);
            try { File.WriteAllText(GaragePath, JsonUtility.ToJson(f, true)); }
            catch (Exception e) { Debug.LogWarning("[CarForge] could not save garage: " + e.Message); }
        }

        void BuildGarage()
        {
            garageBox = Ui.Box(UiRoot, "Garage").Pin(0.5f, 0, 0, 12, 1200, 128);
            RefreshGarage();
        }

        public void RefreshGarage()
        {
            Ui.Clear(garageBox);
            foreach (var s in garageSprites) s.Release();
            garageSprites.Clear();
            bool factory = ActiveMode == Mode.Factory;
            for (int i = 0; i < GarageSize; i++)
            {
                float x = 12 + i * 118;
                if (i >= Garage.Count)
                {
                    if (i > Garage.Count || factory) continue;
                    Ui.Button(garageBox, "save", () => "Store the current design in the garage", () =>
                    {
                        var d = Current.Clone(); Garage.Add(d); InProduction.Add(d); SaveGarage(); RefreshGarage();
                    }, 104).Root.transform.Pin(0, 0.5f, x, 0, 110, 104);
                    continue;
                }
                var v = Garage[i];
                var b = Ui.Button(garageBox, null, () => $"<b>{v.name}</b>\n" + (ActiveMode == Mode.Factory
                    ? (InProduction.Contains(v) ? "In the production mix. Click to take it out" : "Click to add it to the production mix")
                    : "Click to edit a copy\nRight side icon: production mix"), () =>
                {
                    if (ActiveMode == Mode.Factory) ToggleProduction(v);
                    else { Current = v.Clone(); Workshop.DesignChanged(); }
                }, 104);
                b.Root.transform.Pin(0, 0.5f, x, 0, 110, 104);
                var style = new SpriteStyle { Density = 20 };
                var s = Content.VehicleOnce(v, AssemblyState.Finished, 180, ViewMode.Isometric, style);
                garageSprites.Add(s);
                b.SetPicture(s.Color, s.Width, s.Height, 104);
                b.SetBadge(InProduction.Contains(v) ? "factory" : null);
                if (factory) b.On = InProduction.Contains(v);
                else if (Garage.Count > 2)
                {
                    var del = Ui.Button(b.Root.transform, "minus", () => $"Remove {v.name} from the garage", () => { Garage.Remove(v); InProduction.Remove(v); if (InProduction.Count == 0) InProduction.Add(Garage[0]); SaveGarage(); RefreshGarage(); }, 22);
                    del.Root.transform.Pin(1, 1, -4, -4, 22, 22); del.Picture.rectTransform.sizeDelta = new Vector2(16, 16);
                }
            }
        }

        void ToggleProduction(VehicleDefinition v)
        {
            if (!InProduction.Remove(v)) InProduction.Add(v);
            else if (InProduction.Count == 0) { InProduction.Add(v); Toast("At least one design must stay in production"); }
            SaveGarage(); RefreshGarage();
        }

        // ------------------------------------------------------------ chrome

        void BuildTopBar()
        {
            var bar = Ui.Box(UiRoot, "TopBar"); bar.anchorMin = new Vector2(0, 1); bar.anchorMax = Vector2.one; bar.pivot = new Vector2(0.5f, 1); bar.sizeDelta = new Vector2(0, 68); bar.anchoredPosition = Vector2.zero;
            string[] icons = { "workshop", "factory", "compare" }, tips = { "Vehicle workshop  [1]", "Factory floor  [2]", "Compare presentations and pixel densities  [3]" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                modeButtons[i] = Ui.Button(bar, icons[i], () => tips[k], () => SetMode((Mode)k));
                modeButtons[i].Root.transform.Pin(0, 0.5f, 10 + i * 60, 0, 52, 52);
            }
            densityBox = Ui.Node(bar, "Density").Pin(0, 0.5f, 214, 0, 240, 52);
            for (int i = 0; i < 4; i++)
            {
                int d = Densities[i]; var b = densityButtons[i] = Ui.Button(densityBox, "px" + d, () => $"<b>{d} pixels per metre</b>  [P] next\nCar, layout, camera and production stay as they are", () => SetDensity(d));
                b.Root.transform.Pin(0, 0.5f, i * 58, 0, 52, 52);
                Ui.Label(b.Root.transform, d.ToString(), 14, TextAnchor.LowerRight).Pin(1, 0, -5, 3, 48, 18); b.Picture.rectTransform.anchoredPosition = new Vector2(-4, 5); b.Picture.rectTransform.sizeDelta = new Vector2(28, 28);
            }
            Ui.Label(bar, "CARFORGE  <color=#9ea4b2>visual lab</color>", 22, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 0, 0, 400, 40);
            float x = -10;
            IconButton R(string icon, Func<string> tip, Action act) { var b = Ui.Button(bar, icon, tip, act); b.Root.transform.Pin(1, 0.5f, x, 0, 52, 52); x -= 58; return b; }
            R("quit", () => Leave != null ? "Back to the main menu" : "Quit", () => { if (Leave != null) Leave(); else Application.Quit(); });
            R("screen", () => "Window / full screen  [F11]", ToggleFullscreen);
            devButton = R("dev", () => "Developer controls  [F1]", ToggleDev);
            x -= 14;
            R("plus", () => $"Zoom in ({ZoomText})  [mouse wheel]", () => StepZoom(1));
            R("minus", () => $"Zoom out ({ZoomText})  [mouse wheel]", () => StepZoom(-1));
            x -= 14;
            topButton = R("top", () => "Angled top-down view  [Tab]", () => SetView(false));
            isoButton = R("iso", () => "Isometric view  [Tab]", () => SetView(true));
            fpsText = Ui.Label(bar, "", 15, TextAnchor.MiddleRight, Ui.Dim).Pin(1, 0.5f, x - 10, 0, 160, 40);
        }

        void ToggleFullscreen()
        {
            if (Screen.fullScreen) Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            else { var r = Screen.currentResolution; Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); }
        }

        public bool Isometric => Content.View.Yaw > 1;

        public void SetView(bool iso)
        {
            var centre = Content.View.Unproject(Stage.Centre);
            Content.View = iso ? ViewMode.Isometric : TopView;
            Stage.Centre = Content.View.Project(centre);
            isoButton.On = iso; topButton.On = !iso;
        }

        const float MinScale = 32, MaxScale = 256; // screen pixels per metre
        string ZoomText => FormattableString.Invariant($"now {Stage.Zoom:0.##}x, {Stage.Scale:0} screen pixels per metre");
        public void SetZoom(float z) { Stage.Scale = Mathf.Clamp(z * Content.Style.Density, MinScale, MaxScale); }

        /// <summary>Steps between whole-number scales, where every sprite pixel is an exact square.</summary>
        public void StepZoom(int dir)
        {
            float z = dir > 0 ? Mathf.Floor(Stage.Zoom + 0.001f) + 1 : Mathf.Ceil(Stage.Zoom - 0.001f) - 1, s = z * Content.Style.Density;
            if (z >= 1 && s >= MinScale - 0.5f && s <= MaxScale + 0.5f) Stage.Zoom = z;
        }

        /// <summary>Changes only how the scene is drawn. The on-screen scale is kept, so the framing does not move.</summary>
        public void SetDensity(int d, bool fromSlider = false)
        {
            float scale = Stage.Scale; Content.Style.Density = d; Stage.Scale = scale;
            Workshop.LookChanged(); Comparison.LookChanged(); ShowDensity(); // cached sprites of other densities stay available
            if (fromSlider) return;
            bool open = devPanel.gameObject.activeSelf; BuildDevPanel(); devPanel.gameObject.SetActive(open);
        }
        void ShowDensity() { for (int i = 0; i < 4; i++) densityButtons[i].On = Densities[i] == Content.Style.Density; }

        public void SetMode(Mode m)
        {
            ActiveMode = m;
            for (int i = 0; i < 3; i++) modeButtons[i].On = i == (int)m;
            Workshop.Show(m == Mode.Workshop); FactoryScreen.Show(m == Mode.Factory); Comparison.Show(m == Mode.Compare);
            garageBox.gameObject.SetActive(m != Mode.Compare); densityBox.gameObject.SetActive(m != Mode.Compare); ShowDensity();
            SetView(Isometric); RefreshGarage();
        }

        void BuildOverlays()
        {
            toastBox = Ui.Box(UiRoot, "Toast").Pin(0.5f, 1, 0, -154, 900, 44);
            toastText = Ui.Label(toastBox, "", 18, TextAnchor.MiddleCenter).Pin(0.5f, 0.5f, 0, 0, 880, 40);
            toastBox.gameObject.SetActive(false);
            var top = Ui.Canvas("Tooltips", 50, true);
            Destroy(top.GetComponent<UnityEngine.UI.GraphicRaycaster>());
            tipBox = Ui.Box(top.transform, "Tooltip", new Color32(20, 22, 30, 250)).Pin(0, 0, 0, 0, 100, 40);
            tipText = Ui.Label(tipBox, "", 17, TextAnchor.UpperLeft).Pin(0, 1, 10, -8, 380, 200);
            tipBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            tipBox.gameObject.SetActive(false);
        }

        public void Toast(string s) { toastText.text = s; toastUntil = Time.unscaledTime + 4; toastBox.gameObject.SetActive(true); toastBox.SetAsLastSibling(); }

        // ------------------------------------------------------------ developer panel

        public void ToggleDev() { devPanel.gameObject.SetActive(!devPanel.gameObject.activeSelf); devButton.On = devPanel.gameObject.activeSelf; }

        void StyleChanged() { Content.Cache.Clear(); Workshop.LookChanged(); Comparison.LookChanged(); }

        void BuildDevPanel()
        {
            if (devPanel != null) Destroy(devPanel.gameObject);
            devPanel = Ui.Box(UiRoot, "DevPanel").Pin(1, 1, -12, -80, 400, 852);
            float y = -12; var st = Content.Style;
            void Row(string name, string tip, float min, float max, bool whole, float value, Func<float, string> show, Action<float> set)
            {
                var row = Ui.Node(devPanel, name).Pin(0, 1, 14, y, 372, 28); y -= 31;
                Ui.Label(row, name, 16, TextAnchor.MiddleLeft, Ui.Dim).Pin(0, 0.5f, 0, 0, 130, 28);
                var val = Ui.Label(row, show(value), 16, TextAnchor.MiddleRight).Pin(1, 0.5f, 0, 0, 60, 28);
                Ui.Slider(row, min, max, whole, value, v => { set(v); val.text = show(v); }).Pin(0, 0.5f, 134, 0, 174, 24);
                row.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
                Ui.Tooltip(row, () => tip);
            }
            string N(float v) => v.ToString("0.00"); string I(float v) => v.ToString("0");
            Row("Pixels / metre", "Pixel density of every sprite. A car is about 4.5 m long", 0, 4, true, Array.IndexOf(Densities, st.Density), v => Densities[(int)v].ToString(), v => SetDensity(Densities[(int)v], true));
            Row("Supersampling", "Samples per pixel and axis used to choose each pixel's surface", 1, 4, true, st.Super, I, v => { st.Super = (int)v; StyleChanged(); });
            Row("Shade steps", "Number of tones per material. 0 = continuous", 0, 16, true, st.Steps, I, v => { st.Steps = v; StyleChanged(); });
            Row("Dither", "Ordered pattern between tones", 0, 1, false, st.Dither, N, v => { st.Dither = v; StyleChanged(); });
            Row("Outline", "Strength of the silhouette contour", 0, 1, false, st.Outline, N, v => { st.Outline = v; StyleChanged(); });
            Row("Inner lines", "Strength of lines between modules and overlapping parts", 0, 1, false, st.Inner, N, v => { st.Inner = v; StyleChanged(); });
            Row("Light angle", "Light direction around the camera", -180, 180, true, st.LightAngle, I, v => { st.LightAngle = v; StyleChanged(); });
            Row("Light height", "Low light gives long shadows", 20, 85, true, st.LightHeight, I, v => { st.LightHeight = v; StyleChanged(); });
            Row("Ambient", "Brightness of areas in shade", 0, 1, false, st.Ambient, N, v => { st.Ambient = v; StyleChanged(); });
            Row("Cast shadow", "Opacity of shadows on the ground", 0, 0.9f, false, st.Shadow, N, v => { st.Shadow = v; StyleChanged(); });
            Row("Saturation", "Colour intensity", 0, 1.6f, false, st.Saturation, N, v => { st.Saturation = v; StyleChanged(); });
            Row("Contrast", "Tonal contrast", 0.5f, 1.8f, false, st.Contrast, N, v => { st.Contrast = v; StyleChanged(); });
            Row("Top-down pitch", "Camera angle of the top-down view. 90 = straight down", 35, 75, true, TopView.Pitch, I, v => { TopView = new ViewMode("Angled top-down", 0, v); if (!Isometric) SetView(false); StyleChanged(); });
            Row("Directions", "Sprite headings available to moving vehicles", 0, 3, true, Mathf.Log(Content.Directions / 4, 2), v => (4 << (int)v).ToString(), v => { Content.Directions = 4 << (int)v; Workshop.LookChanged(); });
            Row("Cache budget MB", "Oldest unused sprites are dropped above this size", 16, 512, true, Content.Cache.BudgetBytes >> 20, I, v => Content.Cache.BudgetBytes = (long)v << 20);
            y -= 6; float x = 14;
            void B(string icon, string tip, Action a) { Ui.Button(devPanel, icon, () => tip, a, 48).Root.transform.Pin(0, 1, x, y, 48, 48); x += 54; }
            B("pixels", "Look: crisp (default)", () => Preset(new SpriteStyle()));
            B("compare", "Look: chunky, few tones, strong contour", () => Preset(new SpriteStyle { Density = 24, Steps = 5, Dither = 0, Outline = 1, Inner = 0.8f, Saturation = 1.2f, Contrast = 1.25f }));
            B("cube", "Look: soft pre-rendered, no contour", () => Preset(new SpriteStyle { Density = 48, Steps = 0, Dither = 0, Outline = 0.25f, Inner = 0.25f, Contrast = 1 }));
            B("clock", "Benchmark: 48 random vehicles in 8 directions", () => Benchmark(48));
            B("export", "Save a transparent PNG sheet of the current vehicle", () => ExportSheet());
            B("trash", "Clear the sprite cache", () => Content.Cache.Clear());
            y -= 56;
            devStats = Ui.Label(devPanel, "", 15, TextAnchor.UpperLeft, Ui.Dim).Pin(0, 1, 14, y, 372, 280);
            devPanel.gameObject.SetActive(false);
        }

        void Preset(SpriteStyle s) { float scale = Stage.Scale; Content.Style = s; Stage.Scale = scale; ShowDensity(); BuildDevPanel(); devPanel.gameObject.SetActive(true); devButton.On = true; StyleChanged(); }

        /// <summary>Measures uncached generation, waiting for the GPU at the end.</summary>
        public string Benchmark(int vehicles)
        {
            var rng = new System.Random(1234); var made = new List<PixelSprite>(); long bytes = 0;
            for (int i = 0; i < 8; i++) { var warm = Content.VehicleOnce(Content.Catalog.Randomize(rng), AssemblyState.Finished, 0, Content.View, Content.Style); warm.ReadBack(); warm.Release(); }
            var designs = new List<VehicleDefinition>(); for (int i = 0; i < vehicles; i++) designs.Add(Content.Catalog.Randomize(rng));
            foreach (var d in designs) Content.VehicleItems(d, AssemblyState.Finished, 0); // meshes ready
            var t = System.Diagnostics.Stopwatch.StartNew();
            foreach (var d in designs) for (int k = 0; k < 8; k++) made.Add(Content.VehicleOnce(d, AssemblyState.Finished, k * 45, Content.View, Content.Style));
            double cpu = t.Elapsed.TotalMilliseconds;
            Destroy(made[made.Count - 1].ReadBack());
            double all = t.Elapsed.TotalMilliseconds;
            foreach (var s in made) { bytes += s.Bytes; s.Release(); }
            benchResult = FormattableString.Invariant($"{made.Count} sprites at {Content.Style.Density} px/m, {Content.Style.Super}x samples, {Content.View.Name}: {all:0} ms total, {all / made.Count:0.00} ms each (CPU {cpu / made.Count:0.00}), {bytes / 1024.0 / made.Count:0} KB each");
            Debug.Log("[CarForge] benchmark " + benchResult);
            return benchResult;
        }

        /// <summary>8 directions by 6 assembly states, transparent PNG.</summary>
        public string ExportSheet(string path = null)
        {
            var sprites = new List<PixelSprite>(); int cw = 0, ch = 0;
            for (int s = 0; s < 6; s++) for (int d = 0; d < 8; d++)
            {
                var p = Content.VehicleOnce(Current, (AssemblyState)s, Content.View.Yaw + d * 45, Content.View, Content.Style, 0, true);
                sprites.Add(p); cw = Mathf.Max(cw, p.Width); ch = Mathf.Max(ch, p.Height);
            }
            var sheet = new Texture2D(cw * 8, ch * 6, TextureFormat.RGBA32, false); sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            for (int i = 0; i < sprites.Count; i++)
            {
                var t = sprites[i].ReadBack();
                sheet.SetPixels32((i % 8) * cw + (cw - t.width) / 2, (5 - i / 8) * ch + (ch - t.height) / 2, t.width, t.height, t.GetPixels32());
                Destroy(t); sprites[i].Release();
            }
            path = path ?? Path.Combine(Application.persistentDataPath, "exports", $"vehicle_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                Toast("Saved " + path);
            }
            catch (Exception e) { Toast("Export failed: " + e.Message); }
            Destroy(sheet);
            return path;
        }

        // ------------------------------------------------------------ frame

        void Update()
        {
            smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, 0.05f);
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetMode(Mode.Workshop);
                if (kb.digit2Key.wasPressedThisFrame) SetMode(Mode.Factory);
                if (kb.digit3Key.wasPressedThisFrame) SetMode(Mode.Compare);
                if (kb.tabKey.wasPressedThisFrame) SetView(!Isometric);
                if (kb.pKey.wasPressedThisFrame && ActiveMode != Mode.Compare) SetDensity(Densities[(Array.IndexOf(Densities, Content.Style.Density) + 1) % 4]);
                if (kb.f1Key.wasPressedThisFrame) ToggleDev();
                if (kb.f11Key.wasPressedThisFrame) ToggleFullscreen();
            }
            if (mouse != null && !Ui.PointerOverUi && ActiveMode != Mode.Compare)
            {
                float w = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(w) > 0.01f) StepZoom(w > 0 ? 1 : -1);
            }
            switch (ActiveMode)
            {
                case Mode.Workshop: Workshop.Tick(); break;
                case Mode.Factory: FactoryScreen.Tick(); break;
                case Mode.Compare: Comparison.Tick(); break;
            }
            UpdateTooltip(mouse);
            if (toastBox.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastBox.gameObject.SetActive(false);
            fpsText.text = $"{1 / Mathf.Max(smoothDt, 0.0001f):0} fps";
            if (devPanel.gameObject.activeSelf)
            {
                var c = Content.Cache;
                devStats.text = $"{Content.View.Name}, zoom {Stage.Zoom:0.##}x, canvas {Stage.Width} x {Stage.Height}\n" +
                    $"Cache: {c.Count} sprites, {c.Bytes / 1048576f:0.0} MB, {c.Evictions} evicted\nHits {c.Hits:N0}, generated {c.Misses:N0} (last {c.LastMs:0.00} ms CPU)\n" +
                    $"Drawn this frame: {Content.Forge.PlacedCount}\n" + (benchResult == "" ? "" : "\nBenchmark: " + benchResult);
            }
        }

        public string FactoryTip; // set by the factory view while hovering the floor

        void UpdateTooltip(Mouse mouse)
        {
            string text = Tip.Current != null && Tip.Current.Text != null ? Tip.Current.Text() : ActiveMode == Mode.Factory ? FactoryTip : null;
            bool show = !string.IsNullOrEmpty(text);
            if (tipBox.gameObject.activeSelf != show) tipBox.gameObject.SetActive(show);
            if (!show) return;
            tipText.text = text;
            float w = Mathf.Min(tipText.preferredWidth, 380), h = tipText.preferredHeight;
            tipText.rectTransform.sizeDelta = new Vector2(w + 2, h);
            tipBox.sizeDelta = new Vector2(w + 24, h + 18);
            var canvas = (RectTransform)tipBox.parent; float k = canvas.rect.width / Screen.width;
            Vector2 p = Tip.Current != null && Tip.FromFocus || mouse == null
                ? (Vector2)Tip.Current.transform.position * k + new Vector2(30, -20) : mouse.position.ReadValue() * k + new Vector2(18, -18 - tipBox.sizeDelta.y);
            p.x = Mathf.Clamp(p.x, 4, canvas.rect.width - tipBox.sizeDelta.x - 4);
            if (p.y < 4) p.y += tipBox.sizeDelta.y + 40;
            tipBox.anchoredPosition = p;
        }
    }

    /// <summary>Low-resolution canvas scaled up to the screen. All world art is composed here on one pixel grid.</summary>
    public class Stage
    {
        readonly LabContent content; readonly UnityEngine.UI.RawImage image;
        RenderTexture target, targetZ;
        public float Zoom = 2; // screen pixels per sprite pixel
        /// <summary>Screen pixels per metre.</summary>
        public float Scale { get => Zoom * content.Style.Density; set => Zoom = value / content.Style.Density; }
        public Vector2 Centre; // view-plane metres at the screen centre
        public int Width => target != null ? target.width : 0;
        public int Height => target != null ? target.height : 0;
        Vector2Int origin; float baseDepth;

        public Stage(LabContent c)
        {
            content = c;
            var canvas = Ui.Canvas("World", 0, false);
            UnityEngine.Object.Destroy(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>());
            image = Ui.Picture(canvas.transform, null);
            var shader = Resources.Load<Shader>("CarForge/PixelCanvas");
            if (shader != null && shader.isSupported) image.material = new Material(shader); else Debug.LogWarning("[CarForge] PixelCanvas shader missing: fractional zoom will look uneven");
        }

        public bool Visible { set => image.enabled = value; }

        public void Begin()
        {
            int w = Mathf.Max(8, Mathf.CeilToInt(Screen.width / Zoom - 0.001f)), h = Mathf.Max(8, Mathf.CeilToInt(Screen.height / Zoom - 0.001f));
            if (target == null || target.width != w || target.height != h || !target.IsCreated())
            {
                if (target != null) { target.Release(); UnityEngine.Object.Destroy(target); targetZ.Release(); UnityEngine.Object.Destroy(targetZ); }
                target = new RenderTexture(w, h, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = image.material.shader.name.EndsWith("PixelCanvas") ? FilterMode.Bilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                targetZ = new RenderTexture(w, h, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point }; targetZ.Create();
                target.Create(); image.texture = target;
            }
            // Bottom-left aligned, so canvas pixels always cover whole screen pixels.
            image.Pin(0, 0, 0, 0, w * Zoom, h * Zoom);
            float d = content.Style.Density;
            origin = new Vector2Int(w / 2 - Mathf.RoundToInt(Centre.x * d), h / 2 - Mathf.RoundToInt(Centre.y * d));
            baseDepth = Vector3.Dot(content.View.Unproject(Centre), content.View.Forward);
        }

        public void Draw(PixelSprite s, Vector3 world, Color tint) => Draw(s, world, new Look { Tint = tint });
        public void Draw(PixelSprite s, Vector3 world, Look look = default)
        {
            var v = content.View.Project(world) * content.Style.Density;
            content.Forge.Place(s, origin.x + Mathf.RoundToInt(v.x), origin.y + Mathf.RoundToInt(v.y), Vector3.Dot(world, content.View.Forward) - baseDepth, look);
        }

        /// <summary>Lights up everything within 'radius' metres of a point, for this frame only.</summary>
        public void Glow(Vector3 world, float radius, Color color)
        {
            var v = content.View.Project(world) * content.Style.Density;
            content.Forge.Glow(origin.x + v.x, origin.y + v.y, Vector3.Dot(world, content.View.Forward) - baseDepth, radius, color);
        }

        public void End(Color background) => content.Forge.Compose(target, targetZ, background, content.View, content.Style.Density);

        public Vector3 ScreenToGround(Vector2 screen)
        {
            var p = (screen / Zoom - (Vector2)origin) / content.Style.Density;
            return content.View.Unproject(p);
        }

        public Vector2 WorldToScreen(Vector3 world) => (content.View.Project(world) * content.Style.Density + (Vector2)origin) * Zoom;
    }
}
