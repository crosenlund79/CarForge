using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>One interchangeable part category. Order is the dependency order used by the solver.</summary>
    public enum Slot { Chassis, Front, Cabin, Rear, Engine, Grille, Lamps, Bumper, Wheels }

    /// <summary>Named attachment point in the owning module's local space (metres, +Z forward, +X right).</summary>
    [Serializable]
    public class Socket
    {
        public string name;
        public float x, y, z;
        public float w = 1, h = 1; // opening size, used by modules with fit = true
        public float tilt;         // degrees around X
        public bool mirror;        // also mounted at -X
        public bool back;          // faces backwards (yaw 180)
    }

    /// <summary>Data definition of a module. Loaded from JSON; holds no rendering objects.</summary>
    [Serializable]
    public class ModuleDef
    {
        public string id, name, slot, era;
        public string mount = "";                        // socket names it plugs into, alternatives separated by '|'
        public string[] provides = Array.Empty<string>(); // extra tags offered to other modules
        public string[] requires = Array.Empty<string>(); // extra tags needed, alternatives separated by '|'
        public Socket[] sockets = Array.Empty<Socket>();
        public float bay;                                 // chassis: cowl to tail plane distance
        public float bayMin, bayMax;                      // cabin: range it can stretch to
        public float radius, maxRadius;                   // wheel radius / largest wheel accepted
        public float length, engineBay;                   // engine length / engine room
        public bool fit;                                  // scale unit-sized geometry to the socket opening
        public string[] shapes = Array.Empty<string>();   // geometry recipe, see MeshKit

        [NonSerialized] public Slot Slot;

        public bool Offers(string tag)
        {
            foreach (var p in provides) if (p == tag) return true;
            foreach (var s in sockets) if (s.name == tag) return true;
            return false;
        }

        public bool OffersAny(string alternatives)
        {
            foreach (var tag in alternatives.Split('|')) if (Offers(tag)) return true;
            return false;
        }
    }

    [Serializable] public class PaintDef { public string id, name, hex, tech = ""; public float work = 1, finish; }

    [Serializable]
    public class PresetDef
    {
        public string name, era, paint, paint2;
        public string[] modules;
    }

    [Serializable]
    public class CatalogData
    {
        public int version;
        public ModuleDef[] modules;
        public PaintDef[] paints;
        public PresetDef[] presets;
    }

    /// <summary>A vehicle design: only stable ids. Independent of any mesh, sprite or scene.</summary>
    [Serializable]
    public class VehicleDefinition
    {
        public string name = "";
        public string[] modules = new string[Catalog.SlotCount];
        public string paint = "", paint2 = "";
        public int engine; // an engine of the company's own that takes the place of the bought one with the same shape, 0 = none
        public string[] fittings = Array.Empty<string>(); // springs, brakes, gearbox: matter to the company, invisible in the picture

        public VehicleDefinition Clone() =>
            new VehicleDefinition { name = name, modules = (string[])modules.Clone(), paint = paint, paint2 = paint2, engine = engine, fittings = (string[])(fittings ?? Array.Empty<string>()).Clone() };

        /// <summary>Deterministic identity used for caching and saves; the name is not part of it.</summary>
        public string Key => string.Join(",", modules) + "|" + paint + "|" + paint2;
    }

    /// <summary>Lookup, compatibility rules and the "keep as much as possible" solver.</summary>
    public class Catalog
    {
        public const int SlotCount = 9;
        public readonly CatalogData Data;
        readonly Dictionary<string, ModuleDef> byId = new Dictionary<string, ModuleDef>();
        readonly List<ModuleDef>[] bySlot = new List<ModuleDef>[SlotCount];
        readonly Dictionary<string, PaintDef> paints = new Dictionary<string, PaintDef>();

        public Catalog(CatalogData data)
        {
            Data = data;
            for (int i = 0; i < SlotCount; i++) bySlot[i] = new List<ModuleDef>();
            foreach (var m in data.modules)
            {
                if (!Enum.TryParse(m.slot, out m.Slot)) throw new FormatException($"Module '{m.id}': unknown slot '{m.slot}'");
                if (byId.ContainsKey(m.id)) throw new FormatException($"Duplicate module id '{m.id}'");
                byId[m.id] = m;
                bySlot[(int)m.Slot].Add(m);
            }
            foreach (var p in data.paints) paints[p.id] = p;
        }

        public ModuleDef Get(string id) => id != null && byId.TryGetValue(id, out var m) ? m : null;
        public PaintDef Paint(string id) => id != null && paints.TryGetValue(id, out var p) ? p : Data.paints[0];
        public IReadOnlyList<ModuleDef> InSlot(Slot s) => bySlot[(int)s];

        /// <summary>Which slot is responsible for a tag family such as "cowl.wide".</summary>
        static Slot Provider(string alternatives)
        {
            int dot = alternatives.IndexOf('.');
            switch (dot < 0 ? alternatives : alternatives.Substring(0, dot))
            {
                case "grille": case "lamp": case "engine": case "bumper": return Slot.Front;
                case "roof": return Slot.Cabin;
                default: return Slot.Chassis; // cowl, tail, axle
            }
        }

        /// <summary>Null when the two modules can be used together, otherwise a player-readable reason.</summary>
        public static string Conflict(ModuleDef a, ModuleDef b) => OneWay(a, b) ?? OneWay(b, a);

        static string OneWay(ModuleDef a, ModuleDef b)
        {
            if (a.mount != "" && Provider(a.mount) == b.Slot && !b.OffersAny(a.mount))
                return $"{b.name} has no matching mount ({a.mount.Replace("|", " / ")})";
            foreach (var r in a.requires)
                if (Provider(r) == b.Slot && !b.OffersAny(r)) return $"needs {r.Replace("|", " / ")}, not on {b.name}";
            if (a.Slot == Slot.Cabin && b.Slot == Slot.Chassis && (b.bay < a.bayMin || b.bay > a.bayMax))
                return $"cabin fits {a.bayMin:0.0#}-{a.bayMax:0.0#} m, {b.name} is {b.bay:0.0#} m";
            if (a.Slot == Slot.Wheels && b.maxRadius > 0 && a.radius > b.maxRadius)
                return $"wheel radius {a.radius:0.00} m exceeds {b.maxRadius:0.00} m on {b.name}";
            if (a.Slot == Slot.Engine && b.Slot == Slot.Front && a.length > b.engineBay)
                return $"engine {a.length:0.0#} m is longer than the {b.engineBay:0.0#} m bay";
            return null;
        }

        /// <summary>All problems in a design; empty means it can be manufactured.</summary>
        public List<string> Validate(VehicleDefinition v)
        {
            var errors = new List<string>();
            for (int i = 0; i < SlotCount; i++)
            {
                var a = Get(v.modules[i]);
                if (a == null || (int)a.Slot != i) { errors.Add($"{(Slot)i}: missing"); continue; }
                for (int j = 0; j < i; j++)
                {
                    var b = Get(v.modules[j]);
                    var c = b == null ? null : Conflict(a, b);
                    if (c != null) errors.Add($"{a.name}: {c}");
                }
            }
            return errors;
        }

        /// <summary>Why a candidate does not fit the current design as it stands (null = fits).</summary>
        public string WhyNot(VehicleDefinition v, ModuleDef candidate)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                var other = Get(v.modules[i]);
                if (other == null || other.Slot == candidate.Slot) continue;
                var c = Conflict(candidate, other);
                if (c != null) return c;
            }
            return null;
        }

        /// <summary>
        /// Installs a module and swaps only what no longer fits, preferring current parts, then parts of the new
        /// module's era. Returns the slots changed besides the requested one, or null if nothing valid exists.
        /// </summary>
        public List<Slot> Install(VehicleDefinition v, ModuleDef wanted)
        {
            var pick = new ModuleDef[SlotCount];
            pick[(int)wanted.Slot] = wanted;
            // Iterative deepening on the number of replaced parts gives the minimal change.
            for (int budget = 0; budget < SlotCount; budget++)
            {
                if (!Search(v, wanted, pick, 0, budget)) continue;
                var changed = new List<Slot>();
                for (int i = 0; i < SlotCount; i++)
                {
                    if (v.modules[i] != pick[i].id && i != (int)wanted.Slot) changed.Add((Slot)i);
                    v.modules[i] = pick[i].id;
                }
                return changed;
            }
            return null;
        }

        bool Search(VehicleDefinition v, ModuleDef wanted, ModuleDef[] pick, int slot, int budget)
        {
            if (slot == SlotCount) return true;
            if (slot == (int)wanted.Slot) return Search(v, wanted, pick, slot + 1, budget);
            var current = Get(v.modules[slot]);
            if (current != null && Fits(current, pick, slot, wanted))
            {
                pick[slot] = current;
                if (Search(v, wanted, pick, slot + 1, budget)) return true;
            }
            if (budget > 0)
                for (int pass = 0; pass < 2; pass++)
                    foreach (var m in bySlot[slot])
                    {
                        if (m == current || (m.era == wanted.era) != (pass == 0) || !Fits(m, pick, slot, wanted)) continue;
                        pick[slot] = m;
                        if (Search(v, wanted, pick, slot + 1, budget - 1)) return true;
                    }
            pick[slot] = null;
            return false;
        }

        static bool Fits(ModuleDef m, ModuleDef[] pick, int slot, ModuleDef wanted)
        {
            if (Conflict(m, wanted) != null) return false;
            for (int i = 0; i < slot; i++) if (pick[i] != null && Conflict(m, pick[i]) != null) return false;
            return true;
        }

        /// <summary>Random valid design. With an era, all parts come from that era whenever possible.</summary>
        public VehicleDefinition Randomize(Random rng, string era = null)
        {
            var v = new VehicleDefinition { name = "Prototype " + rng.Next(100, 1000) };
            var pick = new ModuleDef[SlotCount];
            if (!RandomFill(rng, era, pick, 0)) return FromPreset(Data.presets[0]);
            for (int i = 0; i < SlotCount; i++) v.modules[i] = pick[i].id;
            v.paint = Data.paints[rng.Next(Data.paints.Length)].id;
            v.paint2 = rng.Next(3) == 0 ? v.paint : Data.paints[rng.Next(Data.paints.Length)].id;
            return v;
        }

        bool RandomFill(Random rng, string era, ModuleDef[] pick, int slot)
        {
            if (slot == SlotCount) return true;
            var options = new List<ModuleDef>(bySlot[slot]);
            for (int i = options.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            for (int pass = 0; pass < 2; pass++)
                foreach (var m in options)
                {
                    if (((era == null || m.era == era) ? 0 : 1) != pass) continue;
                    bool ok = true;
                    for (int i = 0; i < slot && ok; i++) ok = Conflict(m, pick[i]) == null;
                    if (!ok) continue;
                    pick[slot] = m;
                    if (RandomFill(rng, era, pick, slot + 1)) return true;
                }
            return false;
        }

        /// <summary>A random valid design from the parts that have a weight above zero; heavier parts are chosen more often. Null when none is found.</summary>
        public VehicleDefinition Compose(Random rng, Func<ModuleDef, float> weight)
        {
            var pick = new ModuleDef[SlotCount];
            for (int slot = 0; slot < SlotCount; slot++)
            {
                float total = 0; var ok = new List<(ModuleDef m, float w)>(); foreach (var m in bySlot[slot]) { float w = weight(m); if (w <= 0) continue; bool fits = true; for (int i = 0; i < slot && fits; i++) fits = Conflict(m, pick[i]) == null; if (fits) { ok.Add((m, w)); total += w; } }
                if (ok.Count == 0) return null; double x = rng.NextDouble() * total; foreach (var o in ok) { pick[slot] = o.m; if ((x -= o.w) < 0) break; }
            }
            var v = new VehicleDefinition(); for (int i = 0; i < SlotCount; i++) v.modules[i] = pick[i].id; return v;
        }

        public VehicleDefinition FromPreset(PresetDef p)
        {
            var v = new VehicleDefinition { name = p.name, paint = p.paint, paint2 = p.paint2 };
            foreach (var id in p.modules)
            {
                var m = Get(id) ?? throw new FormatException($"Preset '{p.name}': unknown module '{id}'");
                v.modules[(int)m.Slot] = id;
            }
            return v;
        }
    }
}
