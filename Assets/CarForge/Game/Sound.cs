using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    /// <summary>
    /// All sound of the game, calculated in code from noise and simple tones, so nothing is imported and nothing needs a
    /// licence. Tools are heard while stations really work; the factory falls silent when the clock stands still.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        const int Rate = 22050, Voices = 10; GameApp app; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly List<AudioSource> voices = new List<AudioSource>(); AudioSource hall, office, face; readonly Dictionary<string, float> due = new Dictionary<string, float>(); readonly HashSet<int> leaving = new HashSet<int>(); System.Random rng = new System.Random(5); int last;
        public static Sound One { get; private set; }

        static float Get(string k, float d) => PlayerPrefs.GetFloat("sound." + k, d); static void Set(string k, float v) => PlayerPrefs.SetFloat("sound." + k, v);
        public static float Master { get => Get("master", 0.8f); set => Set("master", value); }
        public static float Works { get => Get("works", 0.7f); set => Set("works", value); }
        public static float Notices { get => Get("notices", 0.8f); set => Set("notices", value); }
        public static float Clicks { get => Get("clicks", 0.5f); set => Set("clicks", value); }

        public static Sound Attach(GameApp app)
        {
            var s = app.gameObject.AddComponent<Sound>(); s.app = app; One = s; s.Make(); for (int i = 0; i < Voices; i++) s.voices.Add(s.Source()); s.face = s.Source(); s.face.ignoreListenerPause = true;
            s.hall = s.Source(); s.hall.clip = s.clips["hall"][0]; s.hall.loop = true; s.hall.volume = 0; s.hall.Play(); s.office = s.Source(); s.office.clip = s.clips["office"][0]; s.office.loop = true; s.office.volume = 0; s.office.Play(); Ui.Clicked = () => Say("click"); return s;
        }
        AudioSource Source() { var a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; return a; }
        void OnDestroy() { if (One == this) { One = null; Ui.Clicked = null; } foreach (var l in clips.Values) foreach (var c in l) Destroy(c); }

        /// <summary>A sound of the interface: click, page, bell, press, register, stamp.</summary>
        public static void Say(string id, float volume = 1) { if (One == null || !One.clips.TryGetValue(id, out var c)) return; float v = Master * (id == "click" ? Clicks : Notices) * volume; if (v > 0.001f) One.face.PlayOneShot(c[One.rng.Next(c.Length)], v); }

        void Tool(string id, float volume, float pan)
        {
            if (!clips.TryGetValue(id, out var c)) return; foreach (var v in voices) { if (v.isPlaying) continue; int k = rng.Next(c.Length); if (c.Length > 1 && k == last) k = (k + 1) % c.Length; last = k; v.clip = c[k]; v.pitch = 0.92f + 0.16f * (float)rng.NextDouble(); v.panStereo = pan; v.volume = volume * Master * Works; v.Play(); return; }
        }

        static readonly Dictionary<string, (string id, float every)[]> Heard = new Dictionary<string, (string, float)[]> { ["prep"] = new[] { ("hammer", 2.2f), ("weld", 5f) }, ["body"] = new[] { ("saw", 5f), ("mallet", 2.6f) }, ["power"] = new[] { ("chain", 5f), ("ratchet", 3.2f) }, ["wheel"] = new[] { ("ratchet", 2.4f), ("mallet", 5f) }, ["finish"] = new[] { ("spray", 3.4f) }, ["inspect"] = new[] { ("engine", 8f), ("ratchet", 6f) } };

        /// <summary>Called every frame. 'run' is whether the clock is moving.</summary>
        public void Tick(bool run)
        {
            float step = Time.unscaledDeltaTime * 1.6f; bool playing = app.Playing && app.Current != Page.Menu; int busy = 0; if (playing) foreach (var s in app.Sim.Line.Stations) if (s.Status == StationStatus.Working && CompanySim.NeedsCrew(s.Def)) busy++;
            bool at = app.Current == Page.Factory, desk = app.Current == Page.Offices; float near = at ? app.Floor.Planning ? 0.55f : 1 : desk ? 0.12f : 0.28f;
            hall.volume = Mathf.MoveTowards(hall.volume, run ? near * Mathf.Min(1, 0.15f + busy * 0.09f) * 0.5f * Master * Works : 0, step); office.volume = Mathf.MoveTowards(office.volume, run && desk ? Mathf.Min(1, app.Sim.OfficeStaff * 0.16f) * 0.45f * Master * Works : 0, step);
            if (!run) { foreach (var v in voices) if (v.isPlaying) v.volume = Mathf.MoveTowards(v.volume, 0, step * 2); return; } if (desk || Works * Master < 0.01f) return;

            // one timer for every kind of tool, however many stations use it: more work sounds denser, never deafening
            float now = Time.unscaledTime, tempo = 1 + 0.18f * Mathf.Log(Mathf.Max(1, app.Speed), 2); var kinds = new Dictionary<string, List<Station>>();
            foreach (var s in app.Sim.Line.Stations) if (s.Status == StationStatus.Working && s.Def.work.Length > 0) { string op = s.Def.work[Mathf.Min(s.Def.work.Length - 1, (int)(s.Progress * s.Def.work.Length))]; if (!kinds.TryGetValue(op, out var l)) kinds[op] = l = new List<Station>(); l.Add(s); }
            foreach (var k in kinds) if (Heard.TryGetValue(k.Key, out var sounds)) foreach (var h in sounds)
            {
                string id = k.Key + h.id; if (!due.TryGetValue(id, out float t)) { due[id] = now + (float)rng.NextDouble() * h.every; continue; } if (now < t) continue; due[id] = now + h.every * (0.6f + 0.9f * (float)rng.NextDouble()) / Mathf.Min(2.2f, Mathf.Sqrt(k.Value.Count)) / tempo;
                var s = k.Value[rng.Next(k.Value.Count)]; Place(s, at, out float loud, out float pan); Tool(h.id, near * loud * 0.55f, pan);
            }
            foreach (var s in app.Sim.Line.Stations) { if (!FactorySim.IsDoor(s)) continue; if (s.Unit == null) leaving.Remove(s.Id); else if (leaving.Add(s.Id) && now > Due("leave")) { due["leave"] = now + 3.5f; Place(s, at, out float loud, out float pan); Tool("drive", near * loud * 0.6f, pan); } }
        }
        float Due(string k) => due.TryGetValue(k, out float t) ? t : 0;
        void Place(Station s, bool seen, out float loud, out float pan)
        {
            loud = 0.8f; pan = 0; if (!seen) return; var p = app.Stage.WorldToScreen(FloorPainter.At(s.X, s.Z)); float x = p.x / Screen.width * 2 - 1, y = p.y / Screen.height * 2 - 1; pan = Mathf.Clamp(x * 0.6f, -0.7f, 0.7f); float far = Mathf.Max(0, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 0.8f); loud = Mathf.Clamp01(0.55f + app.Stage.Zoom * 0.14f) / (1 + far * 2.5f);
        }

        // ------------------------------------------------------------ making the sounds

        void Make()
        {
            void Add(string id, int n, Func<System.Random, float[]> f, float level = 0.8f) { var l = new AudioClip[n]; for (int i = 0; i < n; i++) { var d = f(new System.Random(id.Length * 31 + i * 7 + id[0])); float m = 0.001f; foreach (float v in d) m = Mathf.Max(m, Mathf.Abs(v)); for (int k = 0; k < d.Length; k++) d[k] *= level / m; l[i] = AudioClip.Create(id + i, d.Length, 1, Rate, false); l[i].SetData(d, 0); } clips[id] = l; }
            Add("click", 2, r => Ring(0.05f, r, 90, 0.35f, 1500, 2350), 0.35f); Add("page", 3, r => Paper(r, 0.38f)); Add("bell", 1, r => Ring(1.5f, r, 3.2f, 0.01f, 1046, 2093, 2637, 4186), 0.5f); Add("press", 1, Press); Add("register", 1, Register, 0.6f); Add("stamp", 2, r => Mix(Ring(0.25f, r, 24, 0.5f, 120, 190), Paper(r, 0.2f), 0.3f));
            Add("hammer", 4, r => Ring(0.45f, r, 13 + r.Next(5), 0.35f, 620 + r.Next(260), 1710 + r.Next(300), 2900 + r.Next(500), 4300)); Add("mallet", 3, r => Ring(0.2f, r, 30, 0.5f, 170 + r.Next(60), 390 + r.Next(80))); Add("ratchet", 3, Ratchet, 0.55f); Add("weld", 2, Weld, 0.5f); Add("saw", 2, Saw, 0.5f); Add("chain", 2, Chain, 0.5f); Add("spray", 3, Spray, 0.4f); Add("engine", 2, r => Motor(r, 2.4f, false), 0.6f); Add("drive", 2, r => Motor(r, 3.0f, true), 0.6f);
            Add("hall", 1, Hall, 0.5f); Add("office", 1, Office, 0.5f);
        }
        static float N(System.Random r) => (float)r.NextDouble() * 2 - 1;
        static float[] New(float seconds) => new float[(int)(seconds * Rate)];
        static float[] Mix(float[] a, float[] b, float k) { var d = new float[Mathf.Max(a.Length, b.Length)]; for (int i = 0; i < d.Length; i++) d[i] = (i < a.Length ? a[i] : 0) + (i < b.Length ? b[i] * k : 0); return d; }
        static void Put(float[] d, float at, float[] s, float k, bool wrap = false) { int o = (int)(at * Rate); for (int i = 0; i < s.Length; i++) { int j = o + i; if (j >= d.Length) { if (!wrap) return; j %= d.Length; } d[j] += s[i] * k; } }
        /// <summary>A struck object: partials that die away, with a short burst of noise at the blow.</summary>
        static float[] Ring(float length, System.Random r, float decay, float noise, params float[] tones)
        {
            var d = New(length); for (int i = 0; i < d.Length; i++) { float t = (float)i / Rate, v = 0; for (int k = 0; k < tones.Length; k++) v += Mathf.Sin(6.2832f * tones[k] * t) * Mathf.Exp(-t * decay * (1 + k * 0.6f)) / (1 + k * 0.7f); v += N(r) * noise * Mathf.Exp(-t * 190); d[i] = v * Mathf.Min(1, i / 12f) * Mathf.Min(1, (d.Length - i) / 200f); } return d;
        }
        static float[] Paper(System.Random r, float length) { var d = New(length); float low = 0; for (int i = 0; i < d.Length; i++) { float t = (float)i / d.Length, n = N(r); low += (n - low) * 0.35f; float grain = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 23 + Mathf.Sin(t * 61) * 2)); d[i] = (n - low) * grain * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)); } return d; }
        static float[] Press(System.Random r) { var d = New(1.35f); float a = 0; for (int i = 0; i < d.Length; i++) { float t = (float)i / Rate; if (t < 0.95f) { float k = 0.03f + 0.25f * t * t; a += (N(r) - a) * k; d[i] = a * Mathf.Sin(t / 0.95f * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * t * 60)); } } Put(d, 0.93f, Ring(0.35f, r, 16, 0.6f, 85, 140), 0.9f); Put(d, 0.95f, Paper(r, 0.3f), 0.35f); return d; }
        static float[] Register(System.Random r) { var d = New(1.1f); Put(d, 0, Ring(0.12f, r, 40, 0.8f, 300, 700), 0.6f); Put(d, 0.09f, Ring(0.9f, r, 5, 0.02f, 1760, 3520, 5274), 0.8f); Put(d, 0.2f, Ring(0.15f, r, 35, 0.7f, 220, 510), 0.5f); return d; }
        static float[] Ratchet(System.Random r) { var d = New(0.75f); int n = 7 + r.Next(4); for (int i = 0; i < n; i++) Put(d, 0.02f + i * 0.066f, Ring(0.05f, r, 95, 0.9f, 2100 + r.Next(300), 3300), 0.5f + 0.5f * i / n); return d; }
        static float[] Weld(System.Random r) { var d = New(1.1f); float g = 0; for (int i = 0; i < d.Length; i++) { float t = (float)i / Rate; if (i % 60 == 0) g = r.NextDouble() < 0.45 ? 0.2f + (float)r.NextDouble() : 0.12f; d[i] = (N(r) * g + 0.25f * Mathf.Sign(Mathf.Sin(6.2832f * 100 * t)) * g) * Mathf.Min(1, t * 30) * Mathf.Min(1, (1.1f - t) * 12); } return d; }
        static float[] Saw(System.Random r) { var d = New(1.5f); float a = 0; for (int i = 0; i < d.Length; i++) { float t = (float)i / Rate, stroke = Mathf.Repeat(t * 2.1f, 1), e = Mathf.Sin(stroke * Mathf.PI); a += (N(r) - a) * (0.25f + 0.25f * e); d[i] = a * e * (0.6f + 0.4f * Mathf.Sin(6.2832f * (180 + 120 * stroke) * t)) * Mathf.Min(1, (1.5f - t) * 6); } return d; }
        static float[] Chain(System.Random r) { var d = New(1.3f); for (float t = 0; t < 1.15f; t += 0.045f + 0.02f * (float)r.NextDouble()) Put(d, t, Ring(0.06f, r, 70, 0.4f, 1300 + r.Next(900), 2900 + r.Next(800)), 0.35f + 0.4f * (float)r.NextDouble()); return d; }
        static float[] Spray(System.Random r) { float len = 0.9f + 0.5f * (float)r.NextDouble(); var d = New(len); float a = 0; for (int i = 0; i < d.Length; i++) { float t = (float)i / Rate, n = N(r); a += (n - a) * 0.3f; d[i] = (n - a) * Mathf.Min(1, t * 14) * Mathf.Min(1, (len - t) * 8) * (0.85f + 0.15f * Mathf.Sin(t * 31)); } return d; }
        /// <summary>A slow early engine: one soft thump for every firing, catching first when it is started, fading when it drives away.</summary>
        static float[] Motor(System.Random r, float length, bool away)
        {
            var d = New(length); float t = 0.02f, low = 0; while (t < length - 0.12f) { float p = t / length, hz = away ? 15 + 9 * p : p < 0.25f ? 6 + 30 * p : 13 + 2 * Mathf.Sin(t * 5); Put(d, t, Ring(0.085f, r, 34, 0.5f, 62 + r.Next(9), 118 + r.Next(14), 240), (away ? 1 - 0.85f * p : Mathf.Min(1, 0.4f + p * 3) * Mathf.Min(1, (1 - p) * 5)) * (0.8f + 0.2f * (float)r.NextDouble())); t += 1 / hz; }
            for (int i = 0; i < d.Length; i++) { low += (d[i] - low) * 0.45f; d[i] = low; } return d;
        }
        /// <summary>Eight seconds that repeat without a seam: line shafts, a low murmur and a few far blows.</summary>
        static float[] Hall(System.Random r)
        {
            var d = New(8); int n = d.Length; float a = 0, b = 0; for (int pass = 0; pass < 2; pass++) { var q = new System.Random(3); for (int i = 0; i < n; i++) { a += (N(q) - a) * 0.02f; b += (N(q) - b) * 0.12f; if (pass == 1) { float t = (float)i / n * 6.2832f; d[i] = a * 1.6f * (1 + 0.25f * Mathf.Sin(t * 5)) + b * 0.12f * (1 + 0.6f * Mathf.Sin(t * 24)) + 0.035f * Mathf.Sin(t * 8 * 50) + 0.02f * Mathf.Sin(t * 8 * 75); } } }
            for (int i = 0; i < 9; i++) Put(d, (float)r.NextDouble() * 8, Ring(0.5f, r, 11, 0.1f, 480 + r.Next(500), 1300 + r.Next(600)), 0.018f, true); return d;
        }
        /// <summary>Typewriters and a clock.</summary>
        static float[] Office(System.Random r)
        {
            var d = New(12); for (float t = 0.2f; t < 11.4f;) { int word = 2 + r.Next(7); for (int i = 0; i < word && t < 11.6f; i++) { Put(d, t, Ring(0.05f, r, 85, 0.9f, 900 + r.Next(300), 2300 + r.Next(500)), 0.35f + 0.3f * (float)r.NextDouble(), true); t += 0.09f + 0.06f * (float)r.NextDouble(); } t += r.Next(5) == 0 ? 1.3f : 0.18f; if (r.Next(9) == 0) Put(d, t, Ring(0.7f, r, 7, 0.02f, 2093, 4186), 0.12f, true); }
            for (int i = 0; i < 12; i++) Put(d, i + 0.01f, Ring(0.03f, r, 160, 0.4f, 1900), 0.12f, true); return d;
        }
    }
}
