using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    [Serializable]
    public class MachinePart
    {
        public string motion = "";       // "", rotY, slideX, slideY, slideZ, flash
        public float amp, phase;
        public float px, py, pz;         // pivot
        public string[] shapes = Array.Empty<string>();
        public ModuleRef[] modules = Array.Empty<ModuleRef>();
    }

    /// <summary>A real vehicle module used as visible stock. sz stretches cabins, which are authored one metre long.</summary>
    [Serializable] public class ModuleRef { public string id; public float x, y, z, yaw, sz = 1; }

    /// <summary>Moving machine component. Drawn as its own sprite and positioned from station progress.</summary>
    [Serializable] public class RigDef { public string id; public string[] shapes = Array.Empty<string>(); }

    /// <summary>Decorative object; w and d are its floor size in metres. No inventory meaning.</summary>
    [Serializable]
    public class PropDef
    {
        public string id; public float w, d;
        public string[] shapes = Array.Empty<string>();
        public ModuleRef[] modules = Array.Empty<ModuleRef>();
    }
    [Serializable] public class PropSpot { public string prop; public float x, z; public int turn; } // metres, quarter turns

    [Serializable]
    public class StationDef
    {
        public string id, name, tip;
        public string input, output;     // AssemblyState names; empty input = source, empty output = sink
        public float seconds;            // cycle time with one worker
        public MachinePart[] parts = Array.Empty<MachinePart>();
        public float[] crew = Array.Empty<float>();            // x,z of each worker, relative to the station
        public PropSpot[] nearby = Array.Empty<PropSpot>();    // supplies beside the station, relative to it
        [NonSerialized] public int In, Out; // -1 = none
    }

    [Serializable]
    public class FactoryData { public StationDef[] stations; public MachinePart[] worker; public MachinePart[] carrier; public RigDef[] rigs; public PropDef[] props; public PropSpot[] dressing; }

    /// <summary>A vehicle being built. Keeps its own copy of the design it was started with.</summary>
    public class Unit
    {
        public int Id;
        public VehicleDefinition Design;
        public AssemblyState State;
        public float S;       // distance along the current route
        public bool Moving;
    }

    public enum StationStatus { Stopped, Working, Starved, Blocked, NotConnected }

    public class Station
    {
        public int Id;
        public StationDef Def;
        public int X, Z, Dir; // centre cell and flow direction (0:+Z 1:+X 2:-Z 3:-X)
        public int Crew = 1;
        public Unit Unit;     // being processed or finished and waiting
        public Unit Leaving;  // still clearing the station on an outgoing route
        public Unit Reserved; // on its way in
        public float Progress;
        public float Busy, Blocked, Starved; // smoothed time shares
        public float Slack = 0.6f;            // smoothed share of time it could have done more: nothing arriving, or blocked
        public int Completed;
        public StationStatus Status;
        public float CycleSeconds => Def.seconds / (1 + 0.6f * (Crew - 1));
        public bool Free => Unit == null && Leaving == null && Reserved == null;
    }

    public class Route
    {
        public Station From, To;
        public List<(int x, int z)> Cells;  // null when no path exists
        public List<(float x, float z)> Points = new List<(float, float)>();
        public float Length, Hold, SharedHead;
        public readonly List<Unit> Units = new List<Unit>(); // first = furthest along
        public bool Valid => Cells != null;
        public int Capacity => Valid ? 1 + (int)Math.Max(0, Hold / FactorySim.Spacing) : 0;

        public (float x, float z) At(float s)
        {
            int n = Points.Count;
            float walked = 0;
            for (int i = 0; i < n - 1; i++)
            {
                var a = Points[i]; var b = Points[i + 1];
                float len = Math.Abs(a.x - b.x) + Math.Abs(a.z - b.z);
                if (s <= walked + len || i == n - 2)
                {
                    float t = (s - walked) / len; // extrapolates before the start and past the end
                    return (a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t);
                }
                walked += len;
            }
            return Points[0];
        }
    }

    /// <summary>
    /// Deterministic fixed-step production line. Knows nothing about rendering: views read positions and states.
    /// </summary>
    public class FactorySim
    {
        public const float Cell = 2f, Step = 0.05f, Speed = 2.6f, Spacing = 5.6f, StationHold = 6f;
        public const int MaxCrew = 3;
        public readonly int Width, Depth;
        public readonly List<Station> Stations = new List<Station>();
        public readonly List<Route> Routes = new List<Route>();
        public readonly List<Unit> Finished = new List<Unit>(); // most recent last, trimmed
        public bool Running;
        public float Time;
        public int Produced, Scrapped;
        /// <summary>Supplies the design for each new chassis.</summary>
        public Func<VehicleDefinition> NextDesign;

        readonly Queue<float> finishTimes = new Queue<float>();
        int nextId = 1;
        float carry;

        public static readonly int[] DX = { 0, 1, 0, -1 }, DZ = { 1, 0, -1, 0 };

        public FactorySim(int width, int depth) { Width = width; Depth = depth; }

        public static void Prepare(FactoryData data)
        {
            foreach (var d in data.stations)
            {
                d.In = string.IsNullOrEmpty(d.input) ? -1 : (int)Enum.Parse(typeof(AssemblyState), d.input);
                d.Out = string.IsNullOrEmpty(d.output) ? -1 : (int)Enum.Parse(typeof(AssemblyState), d.output);
            }
        }

        public static (float x, float z) Centre(int cx, int cz) => ((cx + 0.5f) * Cell, (cz + 0.5f) * Cell);

        // ---------------------------------------------------------------- layout commands

        public Station StationAt(int cx, int cz)
        {
            foreach (var s in Stations) if (Math.Abs(s.X - cx) <= 1 && Math.Abs(s.Z - cz) <= 1) return s;
            return null;
        }

        /// <summary>Null when the 3x3 footprint fits, otherwise the reason.</summary>
        public string PlacementProblem(int cx, int cz, Station moving = null)
        {
            if (cx < 1 || cz < 1 || cx >= Width - 1 || cz >= Depth - 1) return "Outside the factory floor";
            foreach (var s in Stations)
                if (s != moving && Math.Abs(s.X - cx) < 3 && Math.Abs(s.Z - cz) < 3) return $"Overlaps {s.Def.name}";
            foreach (var r in Routes)
            {
                if (!r.Valid || r.From == moving || r.To == moving) continue;
                foreach (var c in r.Cells)
                    if (Math.Abs(c.x - cx) <= 1 && Math.Abs(c.z - cz) <= 1) return "A conveyor is in the way";
            }
            return null;
        }

        public Station Place(StationDef def, int cx, int cz, int dir, int crew = 1)
        {
            if (PlacementProblem(cx, cz) != null) return null;
            var s = new Station { Id = nextId++, Def = def, X = cx, Z = cz, Dir = dir & 3, Crew = crew };
            Stations.Add(s);
            return s;
        }

        public bool Move(Station s, int cx, int cz, int dir)
        {
            if (PlacementProblem(cx, cz, s) != null) return false;
            s.X = cx; s.Z = cz; s.Dir = dir & 3;
            foreach (var r in Routes) if (r.From == s || r.To == s) r.Cells = null;
            foreach (var r in Routes) if (r.From == s || r.To == s) Lay(r);
            RefreshShared();
            return true;
        }

        public void Remove(Station s)
        {
            for (int i = Routes.Count - 1; i >= 0; i--)
                if (Routes[i].From == s || Routes[i].To == s) Disconnect(Routes[i]);
            if (s.Unit != null) Scrapped++;
            Stations.Remove(s);
        }

        /// <summary>Null when the connection was made, otherwise the reason it cannot be.</summary>
        public string Connect(Station a, Station b)
        {
            if (a == b) return "Pick a different station";
            if (a.Def.Out < 0) return $"{a.Def.name} is the end of the line";
            if (b.Def.In < 0) return $"{b.Def.name} is the start of the line";
            if (a.Def.Out != b.Def.In) return $"{b.Def.name} cannot follow {a.Def.name}";
            foreach (var e in Routes) if (e.From == a && e.To == b) return "Already connected";
            var r = new Route { From = a, To = b };
            Lay(r);
            if (!r.Valid) return "No free path for a conveyor";
            Routes.Add(r);
            RefreshShared();
            return null;
        }

        public void Disconnect(Route r)
        {
            ScrapUnits(r);
            Routes.Remove(r);
            RefreshShared();
        }

        void ScrapUnits(Route r)
        {
            foreach (var u in r.Units)
            {
                if (r.From.Leaving == u) r.From.Leaving = null;
                if (r.To.Reserved == u) r.To.Reserved = null;
                Scrapped++;
            }
            r.Units.Clear();
        }

        /// <summary>Clears all vehicles and statistics but keeps the layout.</summary>
        public void ResetProduction()
        {
            foreach (var r in Routes) r.Units.Clear();
            foreach (var s in Stations)
            {
                s.Unit = s.Leaving = s.Reserved = null;
                s.Progress = s.Busy = s.Blocked = s.Starved = 0; s.Slack = 0.6f; s.Completed = 0;
            }
            Finished.Clear(); finishTimes.Clear();
            Time = 0; Produced = Scrapped = 0;
        }

        // ---------------------------------------------------------------- conveyor routing

        void Lay(Route r)
        {
            float before = r.Length;
            r.Cells = FindPath(r);
            r.Points.Clear();
            if (r.Cells == null) { ScrapUnits(r); return; }
            r.Points.Add(Centre(r.From.X, r.From.Z));
            foreach (var c in r.Cells) r.Points.Add(Centre(c.x, c.z));
            r.Points.Add(Centre(r.To.X, r.To.Z));
            r.Length = 0;
            for (int i = 1; i < r.Points.Count; i++)
                r.Length += Math.Abs(r.Points[i].x - r.Points[i - 1].x) + Math.Abs(r.Points[i].z - r.Points[i - 1].z);
            // Vehicles already travelling keep their relative progress; those that no longer fit are scrapped.
            float limit = r.Length;
            for (int i = 0; i < r.Units.Count; i++)
            {
                var u = r.Units[i];
                u.S = Math.Min(limit, before > 0 ? u.S / before * r.Length : 0);
                limit = u.S - Spacing;
                if (u.S >= 0) continue;
                for (int j = r.Units.Count - 1; j >= i; j--)
                {
                    if (r.From.Leaving == r.Units[j]) r.From.Leaving = null;
                    if (r.To.Reserved == r.Units[j]) r.To.Reserved = null;
                    r.Units.RemoveAt(j); Scrapped++;
                }
            }
        }

        List<(int x, int z)> FindPath(Route r)
        {
            Station a = r.From, b = r.To;
            if (a.Dir == b.Dir && b.X == a.X + 3 * DX[a.Dir] && b.Z == a.Z + 3 * DZ[a.Dir]) return new List<(int, int)>();
            int sx = a.X + 2 * DX[a.Dir], sz = a.Z + 2 * DZ[a.Dir];
            int gx = b.X - 2 * DX[b.Dir], gz = b.Z - 2 * DZ[b.Dir];
            var blocked = new bool[Width, Depth];
            foreach (var s in Stations)
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) blocked[s.X + i, s.Z + j] = true;
            foreach (var o in Routes)
                if (o != r && o.Valid && o.From != a && o.To != b)
                    foreach (var c in o.Cells) blocked[c.x, c.z] = true;
            bool Open(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth && !blocked[x, z];
            if (!Open(sx, sz) || !Open(gx, gz)) return null;

            // Dijkstra over (cell, heading) with a turn penalty, so belts stay straight.
            int n = Width * Depth * 4;
            var cost = new int[n]; var prev = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { cost[i] = int.MaxValue; prev[i] = -1; }
            int Id(int x, int z, int d) => (z * Width + x) * 4 + d;
            var open = new SortedSet<(int c, int id)>();
            int start = Id(sx, sz, a.Dir);
            cost[start] = 0; open.Add((0, start));
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top);
                int id = top.id, d = id & 3, x = (id >> 2) % Width, z = (id >> 2) / Width;
                if (done[id]) continue;
                done[id] = true;
                if (x == gx && z == gz && d != ((b.Dir + 2) & 3))
                {
                    var path = new List<(int, int)>();
                    for (int k = id; k >= 0; k = prev[k]) path.Add(((k >> 2) % Width, (k >> 2) / Width));
                    path.Reverse();
                    return path;
                }
                for (int nd = 0; nd < 4; nd++)
                {
                    if (nd == ((d + 2) & 3)) continue;
                    int nx = x + DX[nd], nz = z + DZ[nd];
                    if (!Open(nx, nz)) continue;
                    int ni = Id(nx, nz, nd), nc = top.c + 10 + (nd == d ? 0 : 14);
                    if (nc >= cost[ni]) continue;
                    cost[ni] = nc; prev[ni] = id; open.Add((nc, ni));
                }
            }
            return null;
        }

        /// <summary>Where conveyors merge or split, queues wait outside the shared stretch.</summary>
        void RefreshShared()
        {
            foreach (var r in Routes)
            {
                if (!r.Valid) continue;
                int head = 0, tail = 0;
                foreach (var o in Routes)
                {
                    if (o == r || !o.Valid) continue;
                    int k = 0, m = Math.Min(r.Cells.Count, o.Cells.Count);
                    if (o.From == r.From) { while (k < m && r.Cells[k] == o.Cells[k]) k++; head = Math.Max(head, k); }
                    k = 0;
                    if (o.To == r.To) { while (k < m && r.Cells[r.Cells.Count - 1 - k] == o.Cells[o.Cells.Count - 1 - k]) k++; tail = Math.Max(tail, k); }
                }
                r.SharedHead = head == 0 ? 0 : (head + 1) * Cell;
                r.Hold = Math.Max(0, r.Length - Math.Max(StationHold, tail == 0 ? 0 : (tail + 1) * Cell + 3.5f));
            }
        }

        // ---------------------------------------------------------------- simulation

        /// <summary>Station progress including the unfinished part of the current step, so motion is smooth on screen.</summary>
        public float VisualProgress(Station s) => s.Status == StationStatus.Working ? Math.Min(1, s.Progress + carry / s.CycleSeconds) : s.Progress;

        /// <summary>How far the next vehicle has rolled in, 0 when none is on its way.</summary>
        public float Arrival(Station s)
        {
            if (s.Reserved != null)
                foreach (var r in Routes)
                    if (r.To == s && r.Units.Count > 0 && r.Units[0] == s.Reserved)
                        return Math.Max(0, Math.Min(1, (r.Units[0].S - r.Hold) / Math.Max(0.1f, r.Length - r.Hold)));
            return 0;
        }

        /// <summary>Advances by real time in fixed steps; results do not depend on frame rate.</summary>
        public void Advance(float dt)
        {
            if (!Running) { foreach (var s in Stations) s.Status = StationStatus.Stopped; return; }
            carry += dt;
            while (carry >= Step) { carry -= Step; Tick(); }
        }

        public void Tick()
        {
            Time += Step;
            foreach (var r in Routes) if (r.Valid) TickRoute(r);
            foreach (var s in Stations) TickStation(s);
        }

        void TickRoute(Route r)
        {
            float limit = 0;
            for (int i = 0; i < r.Units.Count; i++)
            {
                var u = r.Units[i];
                if (i == 0)
                {
                    if (r.To.Free && u.S >= r.Hold - 0.01f) r.To.Reserved = u;
                    limit = r.To.Reserved == u ? r.Length : r.Hold;
                }
                float s = Math.Max(u.S, Math.Min(limit, u.S + Speed * Step));
                u.Moving = s > u.S;
                u.S = s;
                limit = s - Spacing;
                if (r.From.Leaving == u && s >= Math.Min(Spacing, r.Length)) r.From.Leaving = null;
            }
            if (r.Units.Count > 0 && r.Units[0].S >= r.Length - 0.001f && r.To.Reserved == r.Units[0])
            {
                r.To.Unit = r.Units[0]; r.To.Reserved = null; r.To.Progress = 0;
                r.Units.RemoveAt(0);
            }
        }

        void TickStation(Station s)
        {
            if (s.Def.In < 0 && s.Free && NextDesign != null && HasOutput(s))
            {
                s.Unit = new Unit { Id = nextId++, Design = NextDesign(), State = AssemblyState.Rails };
                s.Progress = 0;
            }
            var status = StationStatus.Starved;
            if (s.Unit != null)
            {
                if (s.Progress < 1)
                {
                    status = StationStatus.Working;
                    s.Progress = Math.Min(1, s.Progress + Step / s.CycleSeconds);
                }
                if (s.Progress >= 1 && s.Def.Out >= 0) s.Unit.State = (AssemblyState)s.Def.Out; // views show the work in between
                if (s.Progress >= 1) { if (!Release(s)) status = StationStatus.Blocked; }
            }
            else if (s.Leaving != null && !s.Leaving.Moving) status = StationStatus.Blocked;
            if (status == StationStatus.Starved && !HasInput(s) || status == StationStatus.Blocked && !HasOutput(s))
                status = StationStatus.NotConnected;
            s.Status = status;
            const float k = Step / 45f;
            s.Busy += ((status == StationStatus.Working ? 1 : 0) - s.Busy) * k;
            s.Blocked += ((status == StationStatus.Blocked ? 1 : 0) - s.Blocked) * k;
            s.Starved += ((status == StationStatus.Starved ? 1 : 0) - s.Starved) * k;
            bool changingOver = status == StationStatus.Starved && (s.Reserved != null || s.Leaving != null); // vehicles swapping places
            s.Slack += ((status == StationStatus.Working || changingOver ? 0 : 1) - s.Slack) * k;
        }

        public bool HasInput(Station s)
        {
            if (s.Def.In < 0) return true;
            foreach (var r in Routes) if (r.To == s && r.Valid) return true;
            return false;
        }

        public bool HasOutput(Station s)
        {
            if (s.Def.Out < 0) return true;
            foreach (var r in Routes) if (r.From == s && r.Valid) return true;
            return false;
        }

        bool Release(Station s)
        {
            if (s.Def.Out < 0)
            {
                Finished.Add(s.Unit);
                if (Finished.Count > 24) Finished.RemoveAt(0);
                finishTimes.Enqueue(Time);
                Produced++; s.Completed++; s.Unit = null;
                return true;
            }
            Route best = null;
            float bestLoad = float.MaxValue;
            foreach (var r in Routes)
            {
                if (r.From != s || !r.Valid) continue;
                int n = r.Units.Count;
                if (n > 0 && r.Units[n - 1].S < Spacing) continue;
                float stop = r.Hold - n * Spacing;           // where the vehicle would end up waiting
                if (n > 0 && stop < r.SharedHead) continue;  // would block the split for its siblings
                if (stop < 0) continue;
                bool clear = true;
                foreach (var o in Routes)
                    if (o != r && o.From == s && o.Valid && o.Units.Count > 0 && o.Units[o.Units.Count - 1].S < Math.Max(Spacing, o.SharedHead)) clear = false;
                if (!clear) continue;
                float load = n + (r.To.Free ? 0 : 1);
                if (load < bestLoad) { best = r; bestLoad = load; }
            }
            if (best == null) return false;
            s.Unit.S = 0; s.Unit.Moving = true;
            best.Units.Add(s.Unit);
            s.Leaving = s.Unit; s.Unit = null; s.Completed++;
            return true;
        }

        // ---------------------------------------------------------------- analysis

        /// <summary>Finished vehicles per minute over the last two simulated minutes.</summary>
        public float OutputPerMinute
        {
            get
            {
                while (finishTimes.Count > 0 && finishTimes.Peek() < Time - 120) finishTimes.Dequeue();
                float window = Math.Min(120, Time);
                return window < 1 ? 0 : finishTimes.Count * 60f / window;
            }
        }

        public int Queue(Station s)
        {
            int n = 0;
            foreach (var r in Routes) if (r.To == s) n += r.Units.Count;
            return n;
        }

        /// <summary>
        /// The step limiting the line: the one that never waits for vehicles and is never blocked by the next step.
        /// Null until there is enough evidence, so a line that is merely warming up is not blamed.
        /// </summary>
        public Station Bottleneck()
        {
            Station best = null;
            foreach (var s in Stations) if (s.Slack < (best?.Slack ?? 0.15f)) best = s;
            return best;
        }

        public int InProgress
        {
            get
            {
                int n = 0;
                foreach (var s in Stations) if (s.Unit != null) n++;
                foreach (var r in Routes) n += r.Units.Count;
                return n;
            }
        }
    }
}
