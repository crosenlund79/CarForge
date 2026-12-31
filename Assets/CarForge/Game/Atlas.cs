using System;
using System.Collections.Generic;
using CarForge.Core;
using CarForge.Lab;
using UnityEngine;

namespace CarForge.Game
{
    [Serializable] public class Ring { public float[] p; }
    [Serializable] public class WorldData { public Ring[] world, america, europe, lakes; }

    /// <summary>
    /// Draws the pages of an original pixel-art atlas in the manner of about 1908: paper land, washed sea, inked coasts with
    /// lining, a graticule and a scale border. Outlines: Natural Earth (public domain). Modern borders are left out on purpose.
    /// </summary>
    public class Atlas
    {
        public class Plate { public string Id, Title; public float West, South, East, North; public int Width, Height; public Vector2 At(float lat, float lon) => new Vector2((lon - West) / (East - West) * Width, -(North - lat) / (North - South) * Height); public bool Has(CityDef c) => c.lon > West && c.lon < East && c.lat > South && c.lat < North; }
        public static readonly Plate America = new Plate { Id = "america", Title = "North America", West = -94, East = -62.7f, South = 28, North = 50, Width = 520, Height = 470 },
            Europe = new Plate { Id = "europe", Title = "Europe", West = -13.5f, East = 33.5f, South = 40, North = 62, Width = 640, Height = 470 }, World = new Plate { Id = "world", Title = "The Atlantic trade", West = -104, East = 30, South = 0, North = 72, Width = 580, Height = 376 };
        const int Pixel = 2; static readonly Color32 Land = new Color32(228, 211, 172, 255), Land2 = new Color32(220, 201, 160, 255), Sea = new Color32(158, 180, 176, 255), Shore = new Color32(126, 152, 152, 255), Ink = new Color32(74, 58, 44, 255), Grid = new Color32(146, 166, 162, 255), GridLand = new Color32(210, 191, 150, 255), Paper = new Color32(236, 224, 194, 255);
        WorldData data; readonly Dictionary<string, Texture2D> done = new Dictionary<string, Texture2D>();

        public Texture2D Draw(Plate p)
        {
            if (done.TryGetValue(p.Id, out var old) && old != null) return old; data ??= LabContent.Load<WorldData>("world"); int w = p.Width / Pixel, h = p.Height / Pixel; var land = new bool[w * h];
            foreach (var r in p.Id == "america" ? data.america : p.Id == "europe" ? data.europe : data.world) Fill(land, w, h, p, r, true); foreach (var r in data.lakes) Fill(land, w, h, p, r, false);
            // distance from the coast, for the lining of the sea
            var far = new int[w * h]; var next = new Queue<int>(); for (int i = 0; i < far.Length; i++) { far[i] = land[i] ? 0 : 99; if (land[i]) next.Enqueue(i); }
            while (next.Count > 0) { int i = next.Dequeue(); if (far[i] >= 7) continue; int x = i % w, y = i / w; void Go(int nx, int ny) { if (nx < 0 || ny < 0 || nx >= w || ny >= h) return; int k = ny * w + nx; if (far[k] > far[i] + 1) { far[k] = far[i] + 1; next.Enqueue(k); } } Go(x - 1, y); Go(x + 1, y); Go(x, y - 1); Go(x, y + 1); }
            var px = new Color32[w * h]; float step = p.Id == "world" ? 15 : 5; const int frame = 5;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; float lon = p.West + (x + 0.5f) / w * (p.East - p.West), lat = p.South + (y + 0.5f) / h * (p.North - p.South), dx = (p.East - p.West) / w, dy = (p.North - p.South) / h; bool grid = Mathf.Repeat(lon, step) < dx || Mathf.Repeat(lat, step) < dy; uint n = (uint)(x * 374761393 + y * 668265263); n = (n ^ n >> 13) * 1274126177; n ^= n >> 16;
                Color32 c = land[i] ? grid ? GridLand : n % 9 == 0 ? Land2 : Land : far[i] == 1 ? Ink : far[i] == 3 || far[i] == 6 && (x + y) % 2 == 0 ? Shore : grid ? Grid : Sea; if (!land[i] && n % 23 == 0) c = Color32.Lerp(c, Paper, 0.25f);
                int e = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y)); if (e < frame) { int run = e == x || e == w - 1 - x ? y : x; c = e == 0 || e == frame - 1 ? Ink : run / 12 % 2 == 0 ? Paper : Ink; } px[i] = c;
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(); return done[p.Id] = t;
        }

        static void Fill(bool[] land, int w, int h, Plate p, Ring r, bool on)
        {
            int n = r.p.Length / 2; var x = new float[n]; var y = new float[n]; float lo = h, hi = 0; for (int i = 0; i < n; i++) { x[i] = (r.p[i * 2] - p.West) / (p.East - p.West) * w; y[i] = (r.p[i * 2 + 1] - p.South) / (p.North - p.South) * h; lo = Mathf.Min(lo, y[i]); hi = Mathf.Max(hi, y[i]); }
            var cuts = new List<float>(); for (int row = Mathf.Max(0, (int)lo - 1); row < Mathf.Min(h, hi + 1); row++)
            {
                float c = row + 0.5f; cuts.Clear(); for (int i = 0, j = n - 1; i < n; j = i++) if (y[i] > c != y[j] > c) cuts.Add(x[i] + (c - y[i]) / (y[j] - y[i]) * (x[j] - x[i])); cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k += 2) for (int q = Mathf.Max(0, Mathf.CeilToInt(cuts[k] - 0.5f)); q < w && q + 0.5f < cuts[k + 1]; q++) land[row * w + q] = on;
            }
        }

        /// <summary>Puts a plate into the interface; pins and lines are added to the returned node in its coordinates.</summary>
        public RectTransform Place(Transform parent, Plate p, float x, float y)
        {
            var i = Ui.Picture(parent, Draw(p)); i.name = p.Title; i.Pin(0, 1, x, -y, p.Width, p.Height); var plate = Ui.Node(i.transform, "Title").Pin(0, 1, 18, -16, p.Title.Length * 9 + 34, 28); plate.gameObject.AddComponent<UnityEngine.UI.Image>().color = Paper; plate.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            var t = Ui.Label(plate, p.Title, 17, TextAnchor.MiddleCenter, Ink); t.font = Gui.Serif; t.fontStyle = FontStyle.Italic; t.Pin(0.5f, 0.5f, 0, 0, p.Title.Length * 9 + 30, 28); return i.rectTransform;
        }

        /// <summary>A straight or bowed sales line between two cities.</summary>
        public static void Route(RectTransform map, Vector2 a, Vector2 b, Color c, float thick, float bow = 0.12f)
        {
            var mid = (a + b) / 2 + new Vector2(0, (b - a).magnitude * bow); const int n = 14; var last = a; for (int i = 1; i <= n; i++) { float t = i / (float)n; var q = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * mid + t * t * b; var s = Gui.Fill(map, 0, 0, (q - last).magnitude + 1, thick, c); s.rectTransform.pivot = new Vector2(0, 0.5f); s.rectTransform.anchoredPosition = last; s.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(q.y - last.y, q.x - last.x) * Mathf.Rad2Deg); last = q; }
        }

        /// <summary>A city on a plate: a button with a name plate.</summary>
        public static IconButton Pin(RectTransform map, Plate p, CityDef c, string icon, string text, Func<string> tip, Action act, Color? frame = null)
        {
            var at = p.At(c.lat, c.lon); var b = Ui.Button(map, icon, tip, act, 34); var r = (RectTransform)b.Root.transform; r.Pin(0, 1, 0, 0, 34, 34); r.pivot = Vector2.one * 0.5f; r.anchoredPosition = at; if (frame != null) b.Frame.color = frame.Value;
            bool left = at.x > p.Width - 150; var t = Ui.Label(map, text, 15, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, Ink); t.font = Gui.Serif; t.fontStyle = FontStyle.Bold; float w = Mathf.Min(150, t.preferredWidth + 2); int lines = text.Split('\n').Length; float tx = left ? at.x - 24 - w : at.x + 24, th = lines * 17 + 4; if (text != "") { var plate = Gui.Fill(map, tx - 4, at.y + th / 2, w + 8, th, new Color(0.925f, 0.88f, 0.76f, 0.82f)); plate.transform.SetSiblingIndex(r.GetSiblingIndex()); } t.Pin(0, 1, tx, at.y + th / 2, w, th); return b;
        }
    }
}
