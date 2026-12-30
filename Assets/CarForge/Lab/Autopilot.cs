using System;
using System.Collections;
using System.IO;
using System.Text;
using CarForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CarForge.Lab
{
    /// <summary>
    /// Developer self-check. Run the player with "-cfshots folder" to walk through every screen, save screenshots and
    /// write report.txt with compatibility, sprite and factory measurements, then quit. Never touches saved designs.
    /// </summary>
    public class Autopilot : MonoBehaviour
    {
        public LabApp App;
        static string Arg { get { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-cfshots"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; } }
        public static bool Requested => Arg != null;
        string dir; int errors; readonly StringBuilder log = new StringBuilder();

        IEnumerator Start()
        {
            dir = Arg; Directory.CreateDirectory(dir);
            Application.logMessageReceived += (m, s, t) => { if (t != LogType.Log) { errors++; log.AppendLine($"{t}: {m}\n{s}"); } };
            log.AppendLine($"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
            Rules(); FactoryCheck();
            yield return Wait(20);

            for (int i = 0; i < App.Garage.Count; i++) { App.Current = App.Garage[i].Clone(); App.Workshop.DesignChanged(); yield return Shot("vehicle_" + i); }
            App.Current = App.Garage[1].Clone(); App.Workshop.DesignChanged();
            App.Workshop.Explode = 0.8f; yield return Shot("exploded"); App.Workshop.Explode = 0;
            App.Workshop.Smooth = true; yield return Shot("smooth"); App.Workshop.Smooth = false;
            App.SetView(false); yield return Shot("vehicle_topdown"); App.SetView(true);
            App.Workshop.State = AssemblyState.Powertrain; yield return Shot("state_powertrain"); App.Workshop.State = AssemblyState.Finished;
            App.Workshop.Randomize(null); yield return Shot("random");
            App.Current = App.Garage[1].Clone(); App.Workshop.DesignChanged();
            App.SetMode(LabApp.Mode.Compare); yield return Shot("compare");
            App.ExportSheet(Path.Combine(dir, "sheet.png"));

            yield return Hands();
            App.SetMode(LabApp.Mode.Factory);
            var sim = App.FactoryScreen.Sim; sim.Running = true;
            for (int i = 0; i < 20 * 150; i++) sim.Tick();
            yield return Shot("factory_iso");
            App.SetZoom(3); App.FactoryScreen.Select(sim.Stations[4]); yield return Shot("factory_iso_close"); App.SetZoom(2); App.FactoryScreen.Select(null);
            App.SetView(false); yield return Shot("factory_topdown");
            App.SetZoom(1); yield return Shot("factory_topdown_far");
            App.SetView(true); yield return Shot("factory_iso_far"); App.SetZoom(2);
            yield return Refinements();
            App.ToggleDev(); yield return Shot("dev");
            App.ToggleDev();

            for (float w = Time.realtimeSinceStartup; Time.realtimeSinceStartup - w < 12;) yield return null; // every sprite of the line in use
            int missesBefore = App.Content.Cache.Misses;
            float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; QualitySettings.vSyncCount = 0;
            while (Time.realtimeSinceStartup - t0 < 4) yield return null;
            log.AppendLine($"Factory frame rate, no vsync: {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} fps; cache {App.Content.Cache.Count} sprites, {App.Content.Cache.Bytes / 1048576f:0.0} MB, hits {App.Content.Cache.Hits}, generated {App.Content.Cache.Misses}, new in the last 4 s {App.Content.Cache.Misses - missesBefore}, mean {App.Content.Cache.TotalMs / Mathf.Max(1, App.Content.Cache.Misses):0.00} ms CPU");
            foreach (int d in new[] { 16, 32, 64 }) { App.SetDensity(d); log.AppendLine(App.Benchmark(24)); }
            log.AppendLine($"Warnings and errors: {errors}");
            File.WriteAllText(Path.Combine(dir, "report.txt"), log.ToString());
            Application.Quit(errors > 0 ? 1 : 0);
        }

        /// <summary>Freezes the line at set points of every station's cycle, and switches density without disturbing anything.</summary>
        IEnumerator Refinements()
        {
            var f = App.FactoryScreen; var sim = f.Sim;
            while (true) { bool full = true; foreach (var s in sim.Stations) full &= s.Unit != null; if (full) break; sim.Tick(); }
            sim.Running = false; App.SetZoom(3);
            foreach (bool iso in new[] { true, false })
            {
                App.SetView(iso);
                foreach (float p in new[] { 0.09f, 0.2f, 0.35f, 0.5f, 0.65f, 0.8f, 0.93f })
                {
                    foreach (var s in sim.Stations) { s.Progress = p; if (s.Def.Out >= 0) s.Unit.State = (AssemblyState)Mathf.Max(0, s.Def.In); }
                    foreach (int k in new[] { 0, 1, 2, 3, 4 }) { f.LookAt(sim.Stations[k]); yield return Crop($"step_{(iso ? "iso" : "top")}_{sim.Stations[k].Def.id}_{Mathf.RoundToInt(p * 100):00}"); }
                }
            }
            App.SetView(true); App.SetZoom(2); f.LookAt(sim.Stations[1]); yield return Wait(3);
            string State() { var b = new StringBuilder(App.Current.Key + App.Stage.Scale.ToString("0.00") + (App.Stage.Centre * 100).ToString("0") + sim.Time + "/" + sim.Produced); foreach (var s in sim.Stations) b.Append($"|{s.X},{s.Z},{s.Dir},{s.Progress},{s.Unit?.Id}"); return b.ToString(); }
            string before = State(); var clock = new System.Diagnostics.Stopwatch();
            foreach (int d in new[] { 16, 24, 48, 32 })
            {
                clock.Restart(); App.SetDensity(d); yield return null; yield return null; float ms = (float)clock.Elapsed.TotalMilliseconds;
                yield return Shot("density_" + d); Expect(State() == before, $"density {d} leaves design, layout, camera, zoom and production alone");
                log.AppendLine($"Density {d}: factory redrawn in {ms:0} ms, cache {App.Content.Cache.Bytes / 1048576f:0} MB");
            }
            App.SetMode(LabApp.Mode.Workshop); foreach (int d in new[] { 16, 24, 48, 32 }) { App.SetDensity(d); yield return Shot("workshop_density_" + d); }
            App.SetMode(LabApp.Mode.Factory); sim.Running = true;
        }

        // ------------------------------------------------------------ real input through a virtual mouse and keyboard

        Mouse mouse; Keyboard keys;

        IEnumerator Click(Vector2 at)
        {
            foreach (bool down in new[] { false, true, false })
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at, buttons = (ushort)(down ? 1 : 0) });
                yield return Wait(3);
            }
        }
        IEnumerator Press(Key k) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return Wait(3); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Wait(3); }
        static Vector2 OnScreen(Transform t) { var c = new Vector3[4]; ((RectTransform)t).GetWorldCorners(c); return (c[0] + c[2]) / 2; }
        Vector2 Floor(int x, int z) { var c = FactorySim.Centre(x, z); return App.Stage.WorldToScreen(new Vector3(c.x, 0, c.z)); }

        IEnumerator Hands()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>(); keys = InputSystem.AddDevice<Keyboard>(); mouse.MakeCurrent(); keys.MakeCurrent();
            yield return Press(Key.Digit1); Expect(App.ActiveMode == LabApp.Mode.Workshop, "key 1 opens the workshop");
            var options = App.UiRoot.Find("Workshop/Options"); var before = App.Current.modules[1];
            Transform first = null; foreach (Transform t in options) if (t.gameObject.activeSelf && t.name.StartsWith("Button")) { first = t; break; }
            InputSystem.QueueStateEvent(mouse, new MouseState { position = OnScreen(first) }); yield return Shot("tooltip");
            yield return Click(OnScreen(first));
            Expect(App.Current.modules[1] != before && App.Content.Catalog.Validate(App.Current).Count == 0, "clicking an incompatible front converts the design");
            yield return Shot("converted");

            yield return Press(Key.Digit2); Expect(App.ActiveMode == LabApp.Mode.Factory, "key 2 opens the factory");
            App.SetZoom(1); var sim = App.FactoryScreen.Sim; yield return Wait(3);
            var side = App.UiRoot.Find("Factory/Stations");
            yield return Click(OnScreen(side.GetChild(4)));
            yield return Press(Key.R); yield return Press(Key.R);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Floor(8, 6) }); yield return Shot("place_blocked");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Floor(7, 2) }); yield return Shot("place_ok");
            yield return Click(Floor(7, 2)); Expect(sim.Stations.Count == 7, "station placed with the mouse");
            yield return Click(Floor(12, 6)); yield return Click(Floor(7, 2)); yield return Click(Floor(7, 2)); yield return Click(Floor(3, 6));
            Expect(sim.Routes.Count == 7, $"parallel station connected with the mouse ({sim.Routes.Count} routes)");
            yield return Press(Key.Escape); yield return Press(Key.Space); Expect(sim.Running, "space starts production");
            for (int i = 0; i < 20 * 200; i++) sim.Tick();
            yield return Shot("parallel");
            yield return Click(Floor(7, 2)); yield return Press(Key.Delete); Expect(sim.Stations.Count == 6 && sim.Routes.Count == 5, "station removed with Delete");
            InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keys);
            App.FactoryScreen.DefaultLayout(); App.SetZoom(2);
        }

        /// <summary>Compatibility rules: every module can be installed on any design, and results are always valid.</summary>
        void Rules()
        {
            var c = App.Content.Catalog; var rng = new System.Random(7); int bad = 0, installs = 0, swaps = 0, mixed = 0; var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var p in c.Data.presets) if (c.Validate(c.FromPreset(p)).Count > 0) { bad++; log.AppendLine($"Preset {p.name}: {string.Join("; ", c.Validate(c.FromPreset(p)))}"); }
            for (int i = 0; i < 400; i++)
            {
                var v = c.Randomize(rng, i % 4 == 0 ? null : new[] { "", "1930s", "1950s", "1970s" }[i % 4]);
                if (c.Validate(v).Count > 0) bad++;
                var eras = new System.Collections.Generic.HashSet<string>(); foreach (var id in v.modules) eras.Add(c.Get(id).era); if (eras.Count > 1) mixed++;
                seen.Add(string.Join(",", v.modules));
                var m = c.Data.modules[rng.Next(c.Data.modules.Length)]; var changed = c.Install(v, m); installs++;
                if (changed == null || c.Validate(v).Count > 0 || v.modules[(int)m.Slot] != m.id) { bad++; log.AppendLine("Install failed: " + m.id); } else swaps += changed.Count;
                App.Content.VehicleItems(v, AssemblyState.Finished, 0); // builds every mesh, reports bad recipes
            }
            long valid = 0; Count(c, new ModuleDef[Catalog.SlotCount], 0, ref valid);
            log.AppendLine($"Modules {c.Data.modules.Length}, valid combinations without paint {valid:N0}; 400 random designs, {seen.Count} distinct, {mixed} mixed-era; {installs} installs, {(float)swaps / installs:0.0} automatic swaps on average; rule failures {bad}");
            errors += bad;
        }

        static void Count(Catalog c, ModuleDef[] pick, int slot, ref long n)
        {
            if (slot == Catalog.SlotCount) { n++; return; }
            foreach (var m in c.InSlot((Slot)slot))
            {
                bool ok = true; for (int i = 0; i < slot && ok; i++) ok = Catalog.Conflict(m, pick[i]) == null;
                if (ok) { pick[slot] = m; Count(c, pick, slot + 1, ref n); }
            }
        }

        /// <summary>Runs the example line headlessly: throughput, bottleneck, parallel station, relocation, determinism.</summary>
        void FactoryCheck()
        {
            var d = App.Content.Factory.stations;
            FactorySim Line(bool parallel)
            {
                var s = new FactorySim(FactoryView.Width, FactoryView.Depth) { Running = true, NextDesign = () => App.Garage[0] };
                var st = FactoryView.BuildExample(s, d); Expect(s.Routes.Count == 5, "example line connected");
                if (parallel)
                {
                    var f = s.Place(d[4], 7, 2, 3); Expect(f != null, "place parallel");
                    var a = s.Connect(st[3], f); var b = s.Connect(f, st[5]); Expect(a == null && b == null, $"connect parallel: {a} / {b}");
                }
                return s;
            }
            void Run(FactorySim s, int seconds) { for (int i = 0; i < seconds * 20; i++) s.Tick(); }
            var one = Line(false); Run(one, 600); var again = Line(false); Run(again, 600); var two = Line(true); Run(two, 600);
            Expect(one.Produced == again.Produced, "deterministic");
            Expect(one.Bottleneck()?.Def.id == "finish", "bottleneck is " + one.Bottleneck()?.Def.id);
            Expect(two.Produced > one.Produced, "parallel station helps");
            Expect(two.Bottleneck()?.Def.id == "body", "next bottleneck is " + two.Bottleneck()?.Def.id);
            Expect(one.Connect(one.Stations[0], one.Stations[3]) != null, "wrong order refused");
            Expect(one.PlacementProblem(8, 11) != null, "overlap refused");
            int before = one.Produced; Expect(one.Move(one.Stations[5], 3, 3, 2), "move dispatch"); Run(one, 300);
            Expect(one.Produced > before, "line recovers after a move");
            log.AppendLine($"Factory, 10 min: one finishing station {again.Produced} vehicles ({again.OutputPerMinute:0.0}/min, bottleneck {again.Bottleneck()?.Def.name}); two in parallel {two.Produced} ({two.OutputPerMinute:0.0}/min, bottleneck {two.Bottleneck()?.Def.name}); after moving dispatch +{one.Produced - before} in 5 min, {one.Scrapped} scrapped");
        }

        void Expect(bool ok, string what) { if (ok) return; errors++; log.AppendLine("FAILED: " + what); }

        IEnumerator Wait(int frames) { for (int i = 0; i < frames; i++) yield return null; }

        /// <summary>Middle of the screen only, as a small file.</summary>
        IEnumerator Crop(string name)
        {
            yield return Wait(2); yield return new WaitForEndOfFrame();
            int w = Mathf.Min(720, Screen.width), h = Mathf.Min(640, Screen.height); var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h), 0, 0); t.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(92)); Destroy(t);
        }

        IEnumerator Shot(string name)
        {
            yield return Wait(4); yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Destroy(t);
        }
    }
}
