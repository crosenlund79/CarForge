using System;
using System.Collections.Generic;
using CarForge.Core;
using UnityEngine;

namespace CarForge.Lab
{
    /// <summary>Loads data files and turns definitions into draw lists and cached sprites.</summary>
    public class LabContent
    {
        public const int BeltFrames = 4, SparkFrames = 8, MistFrames = 4;
        public readonly Catalog Catalog;
        public readonly FactoryData Factory;
        public readonly Palette Palette;
        public readonly SpriteForge Forge;
        public readonly SpriteCache Cache = new SpriteCache();
        public SpriteStyle Style = new SpriteStyle();
        public ViewMode View = ViewMode.Isometric;
        public int Directions = 16;

        readonly Dictionary<string, RigDef> rigs = new Dictionary<string, RigDef>();
        readonly Dictionary<string, PropDef> props = new Dictionary<string, PropDef>();
        readonly Palette works; // stations and stock: loose body parts are still in primer
        readonly Dictionary<string, Dictionary<string, Mesh>> meshes = new Dictionary<string, Dictionary<string, Mesh>>();

        /// <summary>True for the pioneering era: timber tracks pushed by hand instead of powered conveyors.</summary>
        public bool Manual { get; private set; }
        /// <summary>Powered conveyors, once a company has them.</summary>
        public bool Powered { set => Manual = !value; }

        public LabContent(string vehicles = "vehicles", string factory = "factory", bool manual = false)
        {
            Manual = manual;
            Palette = new Palette(Load<MaterialFile>("materials").materials);
            Catalog = new Catalog(Load<CatalogData>(vehicles));
            Factory = Load<FactoryData>(factory);
            FactorySim.Prepare(Factory);
            foreach (var r in Factory.rigs) rigs[r.id] = r;
            foreach (var p in Factory.props) props[p.id] = p;
            works = Palette.Clone();
            var primer = (Color)Palette.Color[Palette.Index("primer")]; works.Set("paint", primer); works.Set("paint2", primer * 0.88f); works.Set("glass", (Color)Palette.Color[Palette.Index("dark")], 0);
            Forge = new SpriteForge(Palette.Index("catcher"));
        }

        public static T Load<T>(string name)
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

        public Palette VehiclePalette(VehicleDefinition v, AssemblyState state, bool primed = false)
        {
            var p = Palette.Clone();
            p.Set("wpaint", Palette.Hex(Catalog.Paint(v.paint).hex)); p.Set("wpaint2", Palette.Hex(Catalog.Paint(v.paint2).hex)); // wheels arrive finished
            if (primed) { p.Set("paint", works.Color[Palette.Index("paint")]); p.Set("paint2", works.Color[Palette.Index("paint2")]); return p; }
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

        /// <summary>Groups of modules that a station moves on their own.</summary>
        public enum Section { All, Body, Engine, WheelsLeft, WheelsRight, RunningGear, TrimFront, TrimRear, WithoutTrim }

        static bool In(Section s, PlacedPart p, string group)
        {
            var slot = p.Module.Slot; bool trim = slot == Slot.Grille || slot == Slot.Lamps || slot == Slot.Bumper;
            switch (s)
            {
                case Section.Body: return slot == Slot.Front || slot == Slot.Cabin || slot == Slot.Rear;
                case Section.Engine: return slot == Slot.Engine;
                case Section.WheelsLeft: return slot == Slot.Wheels && p.X < 0;
                case Section.WheelsRight: return slot == Slot.Wheels && p.X > 0;
                case Section.RunningGear: return slot == Slot.Chassis && group == MeshKit.Fit;
                case Section.TrimFront: return trim && p.Z > 0;
                case Section.TrimRear: return trim && p.Z < 0;
                case Section.WithoutTrim: return !trim;
                default: return true;
            }
        }

        /// <summary>Measurements the stations need to line parts up with a design.</summary>
        public class Facts { public Vector3 Engine = new Vector3(0, 0.5f, 1.15f); public float Front = 1.4f, Rear = -1.4f, Top = 1.6f; }
        public static readonly Facts Typical = new Facts();
        readonly Dictionary<string, Facts> facts = new Dictionary<string, Facts>();
        public Facts FactsOf(VehicleDefinition v)
        {
            if (v == null) return Typical;
            if (facts.TryGetValue(v.Key, out var f)) return f;
            if (facts.Count > 200) facts.Clear();
            f = facts[v.Key] = new Facts();
            foreach (var p in VehicleAssembly.Build(Catalog, v, AssemblyState.Finished))
                if (p.Module.Slot == Slot.Engine) f.Engine = new Vector3(p.X, p.Y, p.Z);
                else if (p.Module.Slot == Slot.Wheels) { if (p.Z > 0) f.Front = p.Z; else f.Rear = p.Z; }
            f.Top = 0;
            foreach (var it in VehicleItems(v, AssemblyState.Finished, 0)) f.Top = Mathf.Max(f.Top, it.Matrix.MultiplyPoint3x4(it.Mesh.bounds.max).y);
            return f;
        }

        public List<DrawItem> VehicleItems(VehicleDefinition v, AssemblyState state, float heading, bool carrier = false, float explode = 0, Section section = Section.All)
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
                    if (!In(section, p, g.Key)) continue;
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

        /// <summary>Cached part of a vehicle, optionally still in primer. Solid and shadow can be separate so raised parts cast correct shadows.</summary>
        public PixelSprite VehiclePart(VehicleDefinition v, AssemblyState state, float heading, Section section, Layers layers, bool primed = false)
        {
            heading = Snap(heading);
            return Cache.Get($"p|{v.Key}|{(int)state}|{heading:0.#}|{(int)section}|{(int)layers}|{primed}|{LookKey}", () =>
                Forge.Render(VehicleItems(v, state, heading, false, 0, section), VehiclePalette(v, state, primed), View, Style, layers));
        }

        /// <summary>Uncached render for thumbnails, comparisons and free rotation. The caller owns the result.</summary>
        public PixelSprite VehicleOnce(VehicleDefinition v, AssemblyState state, float heading, ViewMode view, SpriteStyle style, float explode = 0, bool shadow = true) =>
            Forge.Render(VehicleItems(v, state, heading, false, explode), VehiclePalette(v, state), view, style, shadow ? Layers.Both : Layers.Solid);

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
            return Forge.Render(items, p, view, st, Layers.Solid);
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
                AddModules(items, p.modules, m);
            }
        }

        void AddModules(List<DrawItem> items, ModuleRef[] list, Matrix4x4 root)
        {
            for (int i = 0; i < list.Length; i++)
            {
                var r = list[i]; var def = Catalog.Get(r.id);
                if (def == null) { Debug.LogWarning("[CarForge] unknown stock module " + r.id); continue; }
                var m = root * Matrix4x4.TRS(new Vector3(r.x, r.y, r.z), Quaternion.Euler(0, r.yaw, 0), new Vector3(1, 1, r.sz));
                foreach (var g in Meshes(def.id, def.shapes)) if (g.Key != MeshKit.Closed) items.Add(new DrawItem(g.Value, m, 12 + i % 28));
            }
        }

        // ------------------------------------------------------------ moving machinery, effects and decoration

        public void AddRig(List<DrawItem> items, string id, Matrix4x4 m, int part)
        {
            foreach (var g in Meshes("rig_" + id, rigs[id].shapes)) items.Add(new DrawItem(g.Value, m, part));
        }

        public PixelSprite Rig(string id, float heading, Layers layers) => Cache.Get($"r|{id}|{Mathf.Repeat(heading, 360):0.#}|{(int)layers}|{LookKey}", () =>
        {
            var items = new List<DrawItem>();
            AddRig(items, id, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), 1);
            return Forge.Render(items, works, View, Style, layers);
        });

        public PixelSprite Carrier(float heading) => Cache.Get($"c|{heading:0.#}|{LookKey}", () =>
        {
            var items = new List<DrawItem>(); AddParts(items, "carrier", Factory.carrier, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), 0, 20);
            return Forge.Render(items, Palette, View, Style);
        });

        public const float CableStep = 0.25f;
        /// <summary>One stretch of hoist cable, always at least a pixel wide.</summary>
        public PixelSprite Cable() => Cache.Get("cable|" + LookKey, () => Effect("cable", new[] { FormattableString.Invariant($"beam trim a=0,0,0 to=0,{CableStep},0 s={Mathf.Max(0.045f, 1.1f / Style.Density)}") }));

        PixelSprite Effect(string id, IEnumerable<string> shapes)
        {
            var items = new List<DrawItem>(); var st = Style.Clone(); st.Outline = st.Inner = 0; st.Dither = 0;
            foreach (var g in Meshes($"fx_{id}_{Style.Density}", shapes)) items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            return Forge.Render(items, Palette, View, st, Layers.Solid);
        }

        /// <summary>Welding sparks: white at the arc, cooling to orange along ballistic paths. A short loop of cached frames.</summary>
        public PixelSprite Sparks(int frame) => Cache.Get($"spark|{frame}|{LookKey}", () =>
        {
            var rng = new System.Random(41); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float px = Mathf.Max(0.04f, 1.15f / Style.Density);
            var s = new List<string> { FormattableString.Invariant($"box weld s={px * 2.2f},{px * 2.2f},{px * 2.2f} rot=45,45,0") };
            for (int i = 0; i < 26; i++)
            {
                float age = Mathf.Repeat(frame / (float)SparkFrames + (float)i / 26, 1), t = age * 0.42f, turn = R(0, 6.283f), sp = R(0.5f, 2.0f);
                var v = new Vector3(Mathf.Cos(turn) * sp, R(0.4f, 2.6f), Mathf.Sin(turn) * sp);
                Vector3 At(float k) => v * k + Vector3.down * (4.9f * k * k);
                Vector3 a = At(t), b = At(t + 0.035f); if (a.y < -0.5f) continue;
                if ((b - a).magnitude < px) b = a + (b - a).normalized * px;
                s.Add(FormattableString.Invariant($"beam {(age < 0.16f ? "weld" : age < 0.34f ? "spark" : "ember")} a={a.x:0.###},{a.y:0.###},{a.z:0.###} to={b.x:0.###},{b.y:0.###},{b.z:0.###} s={px:0.###}"));
            }
            return Effect("spark" + frame, s);
        });

        /// <summary>Paint mist leaving a gun towards the vehicle (local -X). Tinted with the paint colour when drawn.</summary>
        public PixelSprite Mist(float heading, int frame) => Cache.Get($"mist|{heading:0}|{frame}|{LookKey}", () =>
        {
            var rng = new System.Random(7 + frame); float px = Mathf.Max(0.05f, 1.2f / Style.Density); var s = new List<string>(); var turn = Quaternion.Euler(0, heading, 0);
            for (int i = 0; i < 30; i++)
            {
                float d = (float)rng.NextDouble(); var c = new Vector3(-0.42f - d * 0.24f, ((float)rng.NextDouble() - 0.5f) * (0.08f + d * 0.42f), ((float)rng.NextDouble() - 0.5f) * (0.08f + d * 0.5f)); c = turn * c;
                s.Add(FormattableString.Invariant($"box light s={px:0.###},{px:0.###},{px:0.###} at={c.x:0.###},{c.y:0.###},{c.z:0.###}"));
            }
            return Effect($"mist{heading:0}_{frame}", s);
        });

        public PropDef PropInfo(string id) => props[id];

        public PixelSprite Prop(string id, int turn) => Cache.Get($"d|{id}|{turn & 3}|{LookKey}", () =>
        {
            var items = new List<DrawItem>(); var d = props[id]; var root = Matrix4x4.Rotate(Quaternion.Euler(0, turn * 90, 0));
            foreach (var g in Meshes("prop_" + id, d.shapes)) items.Add(new DrawItem(g.Value, root, 1));
            AddModules(items, d.modules, root);
            return Forge.Render(items, works, View, Style);
        });

        // ------------------------------------------------------------ stations

        /// <summary>The fixed structure of a station. Everything that moves is a rig placed by StationShow.</summary>
        public PixelSprite Station(StationDef d, int dir) =>
            Cache.Get($"s|{d.id}|{dir}|{LookKey}", () => Forge.Render(StationItems(d, dir * 90), works, View, Style));

        public List<DrawItem> StationItems(StationDef d, float heading)
        {
            var items = new List<DrawItem>();
            AddParts(items, "st_" + d.id, d.parts, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), 0, 1);
            return items;
        }

        /// <summary>Palette picture: the station on its belt with a vehicle as it looks when the step is done.</summary>
        public PixelSprite StationThumb(StationDef d, VehicleDefinition v, int size)
        {
            var state = d.Out < 0 ? AssemblyState.Finished : (AssemblyState)d.Out;
            var items = StationItems(d, 270); var turn = Matrix4x4.Rotate(Quaternion.Euler(0, 270, 0));
            foreach (var op in d.work.Length > 0 ? d.work : new[] { d.id }) StationShow.Rigs(op, 0, 0, Typical, (id, at, yaw) => { if (id != "cable") AddRig(items, id, turn * Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one), 29); });
            foreach (var g in Meshes("belt3", new[] { "box belt s=1.92,0.08,6 at=0,0.04,0", "box steel s=0.10,0.16,6 at=0.98,0.08,0 mirror" }))
                items.Add(new DrawItem(g.Value, Matrix4x4.Rotate(Quaternion.Euler(0, 270, 0)), 30));
            foreach (var it in VehicleItems(v, state, 270)) items.Add(new DrawItem(it.Mesh, Matrix4x4.Translate(Vector3.up * 0.1f) * it.Matrix, it.Part + 30));
            return Fitted(items, VehiclePalette(v, state), ViewMode.Isometric, size);
        }

        public PixelSprite Worker(float heading, int frame, bool founder = false) => Cache.Get($"w|{heading:0}|{frame}|{founder}|{LookKey}", () =>
        {
            var items = new List<DrawItem>();
            AddParts(items, founder ? "founder" : "worker", founder ? Factory.founder : Factory.worker, Matrix4x4.Rotate(Quaternion.Euler(0, heading, 0)), frame / 4f, 1);
            return Forge.Render(items, Palette, View, Style);
        });

        static readonly string[] BeltShapes =
        {
            "box belt s=1.92,0.08,2.06 at=0,0.04,0", "box steel s=0.10,0.16,2.06 at=0.98,0.08,0 mirror",
            "beam hazard a=-0.40,0.105,-0.08 to=0,0.105,0.12 s=0.10,0.02 mirror"
        };
        static readonly string[] TrackShapes = { "box oak s=1.50,0.05,0.22 at=0,0.025,-0.75 rep=4,0,0,0.5", "box iron s=0.09,0.09,2.02 at=0.40,0.075,0 mirror" };
        static readonly string[] TrackTurn = { "lathe wood p=0.0,0.98;0.07,0.98;0.07,0 seg=20 rot=0,0,90", "lathe iron p=0.071,0.95;0.09,0.95;0.09,0.88;0.071,0.88 seg=20 rot=0,0,90", "box iron s=0.09,0.05,1.7 at=0.40,0.09,0 mirror", "box iron s=1.7,0.05,0.09 at=0,0.09,0.40 rep=2,0,0,-0.80" };

        /// <summary>Planning overlay: direction of travel.</summary>
        public PixelSprite Arrow(int dir) => Cache.Get($"arrow|{dir}|{LookKey}", () =>
        {
            var items = new List<DrawItem>(); foreach (var g in Meshes("arrow", new[] { "beam light a=-0.50,0.30,-0.30 to=0,0.30,0.30 s=0.20,0.03 mirror" })) items.Add(new DrawItem(g.Value, Matrix4x4.Rotate(Quaternion.Euler(0, dir * 90, 0)), 1));
            return Forge.Render(items, Palette, View, Style, Layers.Solid);
        });

        /// <summary>Planning overlay: where cars enter a station (an open frame) and where they leave it (a solid arrow head).</summary>
        public PixelSprite Port(int dir, bool output) => Cache.Get($"port|{dir}|{output}|{LookKey}", () =>
        {
            var shapes = output ? new[] { "beam light a=-0.62,0.34,-0.42 to=0,0.34,0.42 s=0.26,0.03 mirror", "beam light a=-0.62,0.34,-0.42 to=0.62,0.34,-0.42 s=0.26,0.03", "beam light a=-0.30,0.34,-0.18 to=0.30,0.34,-0.18 s=0.26,0.03" } : new[] { "box light s=0.20,0.03,1.10 at=0.62,0.34,0 mirror", "box light s=1.44,0.03,0.20 at=0,0.34,0.46" };
            var items = new List<DrawItem>(); foreach (var g in Meshes("port" + output, shapes)) items.Add(new DrawItem(g.Value, Matrix4x4.Rotate(Quaternion.Euler(0, dir * 90, 0)), 1));
            return Forge.Render(items, Palette, View, Style, Layers.Solid);
        });

        /// <summary>Planning overlay: the 2 m building grid.</summary>
        public PixelSprite Grid(int width, int depth) => Cache.Get($"grid|{width}x{depth}|{LookKey}", () =>
        {
            float w = width * 2, d = depth * 2, t = Mathf.Max(0.03f, 0.8f / Style.Density); var items = new List<DrawItem>();
            foreach (var g in Meshes($"grid{width}x{depth}_{Style.Density}", new[] { FormattableString.Invariant($"box white s={w},0.01,{t} at={w / 2},0.012,0 rep={depth + 1},0,0,2"), FormattableString.Invariant($"box white s={t},0.01,{d} at=0,0.012,{d / 2} rep={width + 1},2,0,0") })) items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            var st = Style.Clone(); st.Outline = st.Inner = 0; return Forge.Render(items, Palette, View, st, Layers.Solid, 2);
        });

        static readonly string[] SlatShapes = { "box slat s=1.80,0.02,0.07 at=0,0.085,-0.90 rep=4,0,0,0.5" };
        static readonly string[] TurnShapes = { "box belt s=2.0,0.08,2.0 at=0,0.04,0", "lathe slat p=0.05,0.86;0.10,0.84;0.10,0.70;0.09,0.68;0.09,0 seg=24 rot=0,0,90", "box belt s=0.10,0.02,1.4 at=-0.35,0.10,0 rep=3,0.35,0,0", "box hazard s=0.14,0.12,0.14 at=0.90,0.06,0.90 mirror", "box hazard s=0.14,0.12,0.14 at=0.90,0.06,-0.90 mirror" };

        /// <summary>dir 0-3 = straight belt, 4 = turntable used at corners, merges and splits.</summary>
        public PixelSprite Belt(int dir, int frame) => Cache.Get($"b|{dir}|{Manual}|{(dir == 4 || Manual ? 0 : frame)}|{LookKey}", () =>
        {
            var items = new List<DrawItem>();
            var root = Matrix4x4.Rotate(Quaternion.Euler(0, dir == 4 ? 0 : dir * 90, 0));
            if (dir == 4) foreach (var g in Meshes("turn" + Manual, Manual ? TrackTurn : TurnShapes)) items.Add(new DrawItem(g.Value, root, 1));
            else
            {
                foreach (var g in Meshes("belt" + Manual, Manual ? TrackShapes : BeltShapes)) items.Add(new DrawItem(g.Value, root, 1));
                if (Manual) return Forge.Render(items, Palette, View, Style, Layers.Solid);
                var slide = Matrix4x4.Translate(new Vector3(0, 0, frame * 0.5f / BeltFrames));
                foreach (var g in Meshes("slat", SlatShapes)) items.Add(new DrawItem(g.Value, root * slide, 1));
            }
            return Forge.Render(items, Palette, View, Style, Layers.Solid);
        });

        /// <summary>Flat frame marking a station footprint.</summary>
        public PixelSprite Marker() => Cache.Get("marker|" + LookKey, () =>
        {
            var items = new List<DrawItem>();
            foreach (var g in Meshes("marker", new[] { "box light s=0.14,0.03,6.1 at=2.98,0.03,0 mirror", "box light s=6.1,0.03,0.14 at=0,0.03,-2.98 rep=2,0,0,5.96" }))
                items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            return Forge.Render(items, Palette, View, Style, Layers.Solid);
        });

        /// <summary>Whole hall as one sprite, anchored at the grid origin. Only the walls away from the camera are drawn.</summary>
        /// <param name="doors">Doorways as cells along the far wall (positive, cell + 1) and the right-hand wall (negative). Null for the lab's closed hall.</param>
        public PixelSprite Hall(int width, int depth, string floor = "concrete", List<int> doors = null) => Cache.Get($"hall|{width}x{depth}|{floor}|{(doors == null ? "-" : string.Join(",", doors))}|{LookKey}", () =>
        {
            float w = width * 2, d = depth * 2;
            string seam = floor == "concrete" ? "joint" : "oak", b1 = floor == "wood" ? "wood" : floor, b2 = floor == "concrete" ? "concrete2" : floor == "wood" ? "crate" : floor;
            var s = new List<string> { FormattableString.Invariant($"box {seam} s={w},0.1,{d} at={w / 2},-0.09,{d / 2}") };
            for (int x = 0; x < width; x++)
            {
                s.Add(FormattableString.Invariant($"box {b1} s=1.95,0.1,1.95 at={x * 2 + 1},-0.05,{(x & 1) * 2 + 1} rep={depth / 2},0,0,4"));
                s.Add(FormattableString.Invariant($"box {b2} s=1.95,0.1,1.95 at={x * 2 + 1},-0.05,{3 - (x & 1) * 2} rep={depth / 2},0,0,4"));
            }
            void Wall(float length, float ox, float oz, bool alongX)
            {
                const float half = 1.58f, high = 3.08f; var open = new List<float>(); if (doors != null) foreach (int k in doors) if (k > 0 == alongX) open.Add((Mathf.Abs(k) - 1) * 2 + 1); open.Sort();
                bool Clear(float a, float r) { foreach (float o in open) if (Mathf.Abs(o - a) < r + half) return false; return true; }
                string Size(float along, float h, float t) => alongX ? FormattableString.Invariant($"{along},{h},{t}") : FormattableString.Invariant($"{t},{h},{along}");
                string At(float along, float y, float inward) => FormattableString.Invariant($"{ox + (alongX ? along : -inward)},{y},{oz + (alongX ? -inward : along)}");
                float from = 0; for (int k = 0; k <= open.Count; k++)
                {   // wall between doorways, and the piece above each doorway with a strip of yard outside
                    float to = k < open.Count ? open[k] - half : length, run = to - from; if (run > 0.01f) { s.Add($"box brick s={Size(run, 4.4f, 0.4f)} at={At(from + run / 2, 2.2f, -0.2f)}"); s.Add($"box brick2 s={Size(run, 0.9f, 0.08f)} at={At(from + run / 2, 0.45f, 0.02f)}"); }
                    if (k == open.Count) break; float c = open[k]; s.Add($"box brick s={Size(half * 2, 4.4f - high, 0.4f)} at={At(c, (4.4f + high) / 2, -0.2f)}"); s.Add($"box joint s={Size(5.2f, 0.08f, 6.4f)} at={At(c, -0.05f, -3.4f)}"); s.Add($"box concrete2 s={Size(3.6f, 0.08f, 6.2f)} at={At(c, -0.03f, -3.4f)}"); from = c + half;
                }
                s.Add($"box brick2 s={Size(length + 0.2f, 0.22f, 0.6f)} at={At(length / 2, 4.45f, -0.15f)}");
                for (float a = 0; a <= length + 0.1f; a += 4) if (Clear(a, 0.2f)) s.Add($"box brick2 s={Size(0.36f, 4.4f, 0.3f)} at={At(a, 2.2f, 0.05f)} b=0.04");
                for (float a = 2; a < length; a += 4)
                {
                    if (!Clear(a, 1.35f)) continue;
                    s.Add($"box trim s={Size(2.6f, 1.9f, 0.08f)} at={At(a, 2.75f, 0.02f)}");
                    for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j += 2)
                        s.Add($"box window s={Size(0.74f, 0.80f, 0.06f)} at={At(a + i * 0.82f, 2.75f + j * 0.44f, 0.05f)}");
                }
            }
            Wall(w, 0, d, true);
            if (View.Yaw > 1 || doors != null) Wall(d, w, 0, false);
            var items = new List<DrawItem>();
            foreach (var g in MeshKit.Build(s, Palette.Index, "hall")) items.Add(new DrawItem(g.Value, Matrix4x4.identity, 1));
            var sprite = Forge.Render(items, Palette, View, Style, Layers.Solid, 2);
            foreach (var it in items) UnityEngine.Object.Destroy(it.Mesh);
            return sprite;
        });
    }
}
