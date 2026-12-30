using System;
using System.Collections.Generic;
using CarForge.Core;
using UnityEngine;

namespace CarForge.Lab
{
    /// <summary>Loads data files and turns definitions into draw lists and cached sprites.</summary>
    public class LabContent
    {
        public const int StationFrames = 8, BeltFrames = 4;
        public readonly Catalog Catalog;
        public readonly FactoryData Factory;
        public readonly Palette Palette;
        public readonly SpriteForge Forge;
        public readonly SpriteCache Cache = new SpriteCache();
        public SpriteStyle Style = new SpriteStyle();
        public ViewMode View = ViewMode.Isometric;
        public int Directions = 16;

        readonly Dictionary<string, Dictionary<string, Mesh>> meshes = new Dictionary<string, Dictionary<string, Mesh>>();

        public LabContent()
        {
            Palette = new Palette(Load<MaterialFile>("materials").materials);
            Catalog = new Catalog(Load<CatalogData>("vehicles"));
            Factory = Load<FactoryData>("factory");
            FactorySim.Prepare(Factory);
            Forge = new SpriteForge(Palette.Index("catcher"));
        }

        static T Load<T>(string name)
        {
            var text = Resources.Load<TextAsset>("CarForge/" + name);
            if (text == null) throw new InvalidOperationException("Missing content file " + name);
            return JsonUtility.FromJson<T>(text.text);
        }

        /// <summary>Changes whenever any already generated sprite would look different.</summary>
        public string LookKey => View.Key + "|" + Style.Key;

        public Dictionary<string, Mesh> Meshes(string key, IEnumerable<string> recipe)
        {
            if (!meshes.TryGetValue(key, out var m)) meshes[key] = m = MeshKit.Build(recipe, Palette.Index, key);
            return m;
        }

        // ------------------------------------------------------------ vehicles

        public Palette VehiclePalette(VehicleDefinition v, AssemblyState state)
        {
            var p = Palette.Clone();
            if (state >= AssemblyState.Finished)
            {
                p.Set("paint", Palette.Hex(Catalog.Paint(v.paint).hex)); p.Set("paint2", Palette.Hex(Catalog.Paint(v.paint2).hex));
            }
            else
            {   // bare primer and open window apertures until the finishing station
                var primer = (Color)Palette.Color[Palette.Index("primer")];
                p.Set("paint", primer); p.Set("paint2", primer * 0.88f); p.Set("glass", (Color)Palette.Color[Palette.Index("dark")], 0);
            }
            return p;
        }

        static readonly Vector3[] Explode =
        { // direction each slot moves in the exploded view
            new Vector3(0, -0.5f, 0), new Vector3(0, 0.25f, 0.9f), new Vector3(0, 1.0f, 0), new Vector3(0, 0.25f, -0.9f), new Vector3(0, 1.25f, 1.0f),
            new Vector3(0, 0.1f, 1.6f), new Vector3(0.25f, 0.6f, 1.6f), new Vector3(0, -0.2f, 1.7f), new Vector3(0.75f, 0, 0)
        };

        public List<DrawItem> VehicleItems(VehicleDefinition v, AssemblyState state, float heading, bool carrier = false, float explode = 0)
        {
            var items = new List<DrawItem>();
            var root = Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0));
            foreach (var p in VehicleAssembly.Build(Catalog, v, state))
            {
                var pos = new Vector3(p.X, p.Y, p.Z);
                if (explode > 0)
                {
                    var e = Explode[(int)p.Module.Slot];
                    if (p.X < 0) e.x = -e.x;
                    if (p.Module.Slot == Slot.Bumper && p.Z < 0) e.z = -e.z;
                    if (p.Module.Slot == Slot.Engine) e.y += 0.2f;
                    pos += (e + Vector3.up * 0.5f) * explode;
                }
                var m = root * Matrix4x4.TRS(pos, Quaternion.Euler(0, p.Yaw, 0) * Quaternion.Euler(p.Tilt, 0, 0), new Vector3(p.ScaleX, p.ScaleY, p.ScaleZ));
                foreach (var g in Meshes(p.Module.id, p.Module.shapes))
                {
                    if (g.Key == MeshKit.Closed && state < AssemblyState.Finished) continue;
                    if (g.Key == MeshKit.Open && state >= AssemblyState.Finished) continue;
                    if (g.Key == MeshKit.Fit && state < AssemblyState.Chassis) continue;
                    items.Add(new DrawItem(g.Value, m, p.PartId));
                }
            }
            if (carrier) AddParts(items, "carrier", Factory.carrier, root, 0, 20);
            return items;
        }

        public float Snap(float heading) { float step = 360f / Directions; return Mathf.Repeat(Mathf.Round(heading / step) * step, 360); }

        /// <summary>Cached vehicle sprite for the current look. The heading is snapped to the available directions.</summary>
        public PixelSprite Vehicle(VehicleDefinition v, AssemblyState state, float heading, bool carrier = false)
        {
            heading = Snap(heading);
            return Cache.Get($"v|{v.Key}|{(int)state}|{heading:0.#}|{(carrier ? 1 : 0)}|{LookKey}", () =>
                Forge.Render(VehicleItems(v, state, heading, carrier), VehiclePalette(v, state), View, Style));
        }

        /// <summary>Uncached render for thumbnails, comparisons and free rotation. The caller owns the result.</summary>
        public PixelSprite VehicleOnce(VehicleDefinition v, AssemblyState state, float heading, ViewMode view, SpriteStyle style, float explode = 0, bool shadow = true) =>
            Forge.Render(VehicleItems(v, state, heading, false, explode), VehiclePalette(v, state), view, style, shadow);

        /// <summary>A module on its own, scaled to fill about 'size' pixels.</summary>
        public PixelSprite ModuleThumb(ModuleDef m, VehicleDefinition v, int size)
        {
            float rel = m.Slot == Slot.Wheels ? 122 : m.Slot == Slot.Rear ? -45 : 135;
            var view = ViewMode.Isometric;
            var root = Matrix4x4.Rotate(Quaternion.Euler(0, view.Yaw + rel, 0));
            var scale = m.Slot == Slot.Cabin ? new Vector3(1, 1, (m.bayMin + m.bayMax) / 2) : m.Slot == Slot.Bumper ? new Vector3(1.7f, 1, 1)
                : m.Slot == Slot.Grille ? (m.mount == "grille.tall" ? new Vector3(0.6f, 0.64f, 1) : new Vector3(1.1f, 0.26f, 1)) : Vector3.one;
            var items = new List<DrawItem>();
            foreach (var g in Meshes(m.id, m.shapes)) if (g.Key != MeshKit.Open) items.Add(new DrawItem(g.Value, root * Matrix4x4.Scale(scale), 1));
            return Fitted(items, VehiclePalette(v, AssemblyState.Finished), view, size);
        }

        public PixelSprite Fitted(List<DrawItem> items, Palette p, ViewMode view, int size)
        {
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (var it in items)
                for (int c = 0; c < 8; c++)
                {
                    var b = it.Mesh.bounds;
                    var s = view.Project(it.Matrix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c >> 2) * 2 - 1))));
                    min = Vector2.Min(min, s); max = Vector2.Max(max, s);
                }
            var st = new SpriteStyle { Density = Mathf.Clamp(Mathf.FloorToInt((size - 4) / Mathf.Max(max.x - min.x, max.y - min.y)), 8, 220) };
            return Forge.Render(items, p, view, st, false);
        }

        // ------------------------------------------------------------ factory props

        public void AddParts(List<DrawItem> items, string key, MachinePart[] parts, Matrix4x4 root, float phase, int partBase, bool active = true)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                float t = phase + p.phase, w = Mathf.Sin(t * Mathf.PI * 2) * p.amp;
                var move = Vector3.zero; var rot = Quaternion.identity;
                switch (p.motion)
                {
                    case "rotY": rot = Quaternion.Euler(0, w, 0); break;
                    case "rotX": rot = Quaternion.Euler(w, 0, 0); break;
                    case "slideX": move.x = w; break;
                    case "slideY": move.y = w; break;
                    case "slideZ": move.z = w; break;
                    case "flash": if (!active || Mathf.Repeat(t * 4, 1) >= 0.5f) continue; break;
                }
                var m = root * Matrix4x4.TRS(new Vector3(p.px, p.py, p.pz) + move, rot, Vector3.one);
                foreach (var g in Meshes(key + i, p.shapes)) items.Add(new DrawItem(g.Value, m, partBase + i));
            }
        }

        public PixelSprite Station(StationDef d, int dir, int frame, bool active) =>
            Cache.Get($"s|{d.id}|{dir}|{frame}|{active}|{LookKey}", () => Forge.Render(StationItems(d, dir * 90, frame, active), Palette, View, Style));

        public List<DrawItem> StationItems(StationDef d, float heading, int frame, bool active)
        {
            var items = new List<DrawItem>();
            AddParts(items, "st_" + d.id, d.parts, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), frame / (float)StationFrames, 1, active);
            return items;
        }

        /// <summary>Palette picture: the station on its belt with a vehicle as it looks when the step is done.</summary>
        public PixelSprite StationThumb(StationDef d, VehicleDefinition v, int size)
        {
            var state = d.Out < 0 ? AssemblyState.Finished : (AssemblyState)d.Out;
            var items = StationItems(d, 270, 0, false);
            foreach (var g in Meshes("belt3", new[] { "box belt s=1.92,0.08,6 at=0,0.04,0", "box steel s=0.10,0.16,6 at=0.98,0.08,0 mirror" }))
                items.Add(new DrawItem(g.Value, Matrix4x4.Rotate(Quaternion.Euler(0, 270, 0)), 30));
            foreach (var it in VehicleItems(v, state, 270)) items.Add(new DrawItem(it.Mesh, Matrix4x4.Translate(Vector3.up * 0.1f) * it.Matrix, it.Part + 30));
            return Fitted(items, VehiclePalette(v, state), ViewMode.Isometric, size);
        }

        public PixelSprite Worker(float heading, int frame) => Cache.Get($"w|{heading:0}|{frame}|{LookKey}", () =>
        {
            var items = new List<DrawItem>();
            AddParts(items, "worker", Factory.worker, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), frame / 4f, 1);
            return Forge.Render(items, Palette, View, Style);
        });

        static readonly string[] BeltShapes =
        {
            "box belt s=1.92,0.08,2.06 at=0,0.04,0", "box steel s=0.10,0.16,2.06 at=0.98,0.08,0 mirror",
            "beam hazard a=-0.40,0.105,-0.08 to=0,0.105,0.12 s=0.10,0.02 mirror"
        };
        static readonly string[] SlatShapes = { "box slat s=1.80,0.02,0.07 at=0,0.085,-0.90 rep=4,0,0,0.5" };
        static readonly string[] TurnShapes = { "box belt s=2.0,0.08,2.0 at=0,0.04,0", "lathe slat p=0.05,0.86;0.10,0.84;0.10,0.70;0.09,0.68;0.09,0 seg=24 rot=0,0,90", "box belt s=0.10,0.02,1.4 at=-0.35,0.10,0 rep=3,0.35,0,0", "box hazard s=0.14,0.12,0.14 at=0.90,0.06,0.90 mirror", "box hazard s=0.14,0.12,0.14 at=0.90,0.06,-0.90 mirror" };

        /// <summary>dir 0-3 = straight belt, 4 = turntable used at corners, merges and splits.</summary>
        public PixelSprite Belt(int dir, int frame) => Cache.Get($"b|{dir}|{(dir == 4 ? 0 : frame)}|{LookKey}", () =>
        {
            var items = new List<DrawItem>();
            var root = Matrix4x4.Rotate(Quaternion.Euler(0, dir == 4 ? 0 : dir * 90, 0));
            if (dir == 4) foreach (var g in Meshes("turn", TurnShapes)) items.Add(new DrawItem(g.Value, root, 1));
            else
            {
                foreach (var g in Meshes("belt", BeltShapes)) items.Add(new DrawItem(g.Value, root, 1));
                var slide = Matrix4x4.Translate(new Vector3(0, 0, frame * 0.5f / BeltFrames));
                foreach (var g in Meshes("slat", SlatShapes)) items.Add(new DrawItem(g.Value, root * slide, 1));
            }
            return Forge.Render(items, Palette, View, Style, false);
        });

        /// <summary>Flat frame marking a station footprint.</summary>
        public PixelSprite Marker() => Cache.Get("marker|" + LookKey, () =>
        {
            var items = new List<DrawItem>();
            foreach (var g in Meshes("marker", new[] { "box light s=0.14,0.03,6.1 at=2.98,0.03,0 mirror", "box light s=6.1,0.03,0.14 at=0,0.03,-2.98 rep=2,0,0,5.96" }))
                items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            return Forge.Render(items, Palette, View, Style, false);
        });

        /// <summary>Whole hall as one sprite, anchored at the grid origin. Only the walls away from the camera are drawn.</summary>
        public PixelSprite Hall(int width, int depth) => Cache.Get($"hall|{width}x{depth}|{LookKey}", () =>
        {
            float w = width * 2, d = depth * 2;
            var s = new List<string> { FormattableString.Invariant($"box joint s={w},0.1,{d} at={w / 2},-0.09,{d / 2}") };
            for (int x = 0; x < width; x++)
            {
                s.Add(FormattableString.Invariant($"box concrete s=1.95,0.1,1.95 at={x * 2 + 1},-0.05,{(x & 1) * 2 + 1} rep={depth / 2},0,0,4"));
                s.Add(FormattableString.Invariant($"box concrete2 s=1.95,0.1,1.95 at={x * 2 + 1},-0.05,{3 - (x & 1) * 2} rep={depth / 2},0,0,4"));
            }
            void Wall(float length, float ox, float oz, bool alongX)
            {
                string Size(float along, float h, float t) => alongX ? FormattableString.Invariant($"{along},{h},{t}") : FormattableString.Invariant($"{t},{h},{along}");
                string At(float along, float y, float inward) => FormattableString.Invariant($"{ox + (alongX ? along : -inward)},{y},{oz + (alongX ? -inward : along)}");
                s.Add($"box brick s={Size(length, 4.4f, 0.4f)} at={At(length / 2, 2.2f, -0.2f)}");
                s.Add($"box brick2 s={Size(length, 0.9f, 0.08f)} at={At(length / 2, 0.45f, 0.02f)}");
                s.Add($"box brick2 s={Size(length + 0.2f, 0.22f, 0.6f)} at={At(length / 2, 4.45f, -0.15f)}");
                for (float a = 0; a <= length + 0.1f; a += 4) s.Add($"box brick2 s={Size(0.36f, 4.4f, 0.3f)} at={At(a, 2.2f, 0.05f)} b=0.04");
                for (float a = 2; a < length; a += 4)
                {
                    s.Add($"box trim s={Size(2.6f, 1.9f, 0.08f)} at={At(a, 2.75f, 0.02f)}");
                    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j += 2)
                        s.Add($"box window s={Size(0.74f, 0.80f, 0.06f)} at={At(a + i * 0.82f, 2.75f + j * 0.44f, 0.05f)}");
                }
            }
            Wall(w, 0, d, true);
            if (View.Yaw > 1) Wall(d, w, 0, false);
            var items = new List<DrawItem>();
            foreach (var g in MeshKit.Build(s, Palette.Index, "hall")) items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            var sprite = Forge.Render(items, Palette, View, Style, false, 2);
            foreach (var it in items) UnityEngine.Object.Destroy(it.Mesh);
            return sprite;
        });
    }
}
