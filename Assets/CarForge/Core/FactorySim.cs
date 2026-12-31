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
        // Company game only; the lab leaves these at their defaults.
        public string[] work = Array.Empty<string>();          // operations in order: prep, body, power, wheel, finish, inspect
        public float[] workSeconds = Array.Empty<float>();     // time of each operation with one skilled worker
        public int cost; public float care = 1;                // purchase price; chance of faults relative to a normal station
        public float setup = 1;                                // retooling effort relative to an ordinary shop
        public string tech = ""; public int upkeep, store;     // research it needs; power and maintenance per month; cars it can hold when it is a storage track
        [NonSerialized] public int In, Out; // -1 = none
    }

    [Serializable]
    public class FactoryData { public StationDef[] stations; public MachinePart[] worker, founder; public MachinePart[] carrier; public RigDef[] rigs; public PropDef[] props; public PropSpot[] dressing; }

    /// <summary>A vehicle being built. Keeps its own copy of the design it was started with.</summary>
    public class Unit
    {
        public int Id;
        public VehicleDefinition Design;
        public AssemblyState State;
        public float S;       // distance along the current route
        public bool Moving;
        // Company game: which model it is, what has gone into it and how well it was made.
        public int Model, Line, Fitted; public float Cost, Labour; public bool Checked; public int Defects => Faults.Count;
        /// <summary>Each fault as operation + station * 16, so its origin is never lost. Operation 6 is the engine works.</summary>
        public List<int> Faults = new List<int>();
    }

    [Serializable] public class UnitSave
    {
        public int id, state, model, line, defects, fitted; public float s, cost, labour; public bool moving, inspected; public VehicleDefinition design; public List<int> faults = new List<int>();
        public static UnitSave From(Unit u) => new UnitSave { id = u.Id, state = (int)u.State, model = u.Model, line = u.Line, defects = u.Defects, faults = new List<int>(u.Faults), fitted = u.Fitted, s = u.S, cost = u.Cost, labour = u.Labour, moving = u.Moving, inspected = u.Checked, design = u.Design };
        public Unit Restore() { while (faults.Count < defects) faults.Add(0); return new Unit { Id = id, State = (AssemblyState)state, Model = model, Line = line, Faults = new List<int>(faults), Fitted = fitted, S = s, Cost = cost, Labour = labour, Moving = moving, Checked = inspected, Design = design }; }
    }
    [Serializable] public class StationSave { public int id, x, z, dir, crew, completed, leaving, reserved, line, at = -1, tool, pass = -2, last; public float setup, setupTotal, install; public string def; public float progress, busy, blocked, starved, slack, value; public List<UnitSave> units = new List<UnitSave>(), stored = new List<UnitSave>(); }
    [Serializable] public class RouteSave { public int from, to, line, rank; public bool valid; public int[] cells = Array.Empty<int>(); public List<UnitSave> units = new List<UnitSave>(); }
    [Serializable] public class LineSave { public int width, depth, nextId, produced, scrapped; public float time; public float[] finishes = Array.Empty<float>(); public List<StationSave> stations = new List<StationSave>(); public List<RouteSave> routes = new List<RouteSave>(); public List<ProductionLineSave> lines = new List<ProductionLineSave>(); }

    public enum StationStatus { Stopped, Working, Starved, Blocked, NotConnected, NoWorker, NoParts, NoOrder, Paused, Retooling, Installing }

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
        public ProductionLine Line; public int At = -1, Tool;  // place on a drawn production route; the model it is set up for
        public float Setup, SetupTotal, Install; // days of retooling left, and in all; days until new equipment stands
        public readonly List<Unit> Store = new List<Unit>(); public int Pass = -2, Last; // storage track: cars held, and what it passes on; where the last car came from
        /// <summary>What the station takes and gives. A storage track passes on whatever it receives.</summary>
        public int InState => Def.store > 0 ? Pass : Def.In; public int OutState => Def.store > 0 ? Pass : Def.Out;
        public float Seconds, Rate = -1, Value; // company game: work content, work rate (-1 = from crew size) and book value
        public float CycleSeconds => (Seconds > 0 ? Seconds : Def.seconds) / (Rate >= 0 ? Math.Max(0.001f, Rate) : 1 + 0.6f * (Crew - 1));
        public bool Free => Def.store > 0 ? Unit == null && Reserved == null && Store.Count < Def.store : Unit == null && Leaving == null && Reserved == null; // a storage track takes one in while another leaves
    }

    public class Route
    {
        public Station From, To; public ProductionLine Line; // Line is null for the lab's free connections
        public List<(int x, int z)> Cells;  // null when no path exists
        public List<(float x, float z)> Points = new List<(float, float)>();
        public float Length, Hold, SharedHead; public int Rank; // -1 served first, 1 served last, where routes join or part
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
    public partial class FactorySim
    {
        public const float Cell = 2f, Step = 0.05f, Spacing = 5.6f, StationHold = 6f;
        public const int MaxCrew = 3;
        public float Speed = 2.6f;
        public int Width { get; private set; } public int Depth { get; private set; }
        public readonly List<Station> Stations = new List<Station>();
        public readonly List<Route> Routes = new List<Route>();
        public readonly List<Unit> Finished = new List<Unit>(); // most recent last, trimmed
        public bool Running;
        public float Time;
        public int Produced, Scrapped;
        /// <summary>Supplies the design for each new chassis.</summary>
        public Func<VehicleDefinition> NextDesign;

        // Hooks through which a company controls the line. All are optional.
        public Func<Station, StationStatus> Gate;  // Working when the station may work now, otherwise the reason it may not
        public Func<Station, Unit> NextUnit;       // supplies each new vehicle, after the gate allowed it
        public Action<Station> Worked, Completed;  // after each working step; when a cycle ends (may lower Progress for rework)
        public Action<Unit> Delivered, Discarded;
        public Action Ticked;

        readonly Queue<float> finishTimes = new Queue<float>();
        int nextId = 1;
        float carry;

        public static readonly int[] DX = { 0, 1, 0, -1 }, DZ = { 1, 0, -1, 0 };

        public FactorySim(int width, int depth) { Width = width; Depth = depth; }

        void Discard(Unit u) { Scrapped++; Discarded?.Invoke(u); }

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
            if (s.Unit != null) Discard(s.Unit);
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
                Discard(u);
            }
            r.Units.Clear();
        }

        /// <summary>Clears all vehicles and statistics but keeps the layout.</summary>
        public void ResetProduction()
        {
            foreach (var r in Routes) r.Units.Clear();
            foreach (var s in Stations)
            {
                s.Unit = s.Leaving = s.Reserved = null; s.Store.Clear();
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
            if (r.Cells == null) { r.Points.Clear(); ScrapUnits(r); return; }
            Measure(r); Refit(r, before);
        }

        void Refit(Route r, float before)
        {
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
                    var lost = r.Units[j]; r.Units.RemoveAt(j); Discard(lost);
                }
            }
        }

        static void Measure(Route r)
        {
            r.Points.Clear();
            r.Points.Add(Centre(r.From.X, r.From.Z));
            foreach (var c in r.Cells) r.Points.Add(Centre(c.x, c.z));
            r.Points.Add(Centre(r.To.X, r.To.Z));
            r.Length = 0;
            for (int i = 1; i < r.Points.Count; i++)
                r.Length += Math.Abs(r.Points[i].x - r.Points[i - 1].x) + Math.Abs(r.Points[i].z - r.Points[i - 1].z);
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
            Ticked?.Invoke();
        }

        void TickRoute(Route r)
        {
            float limit = 0;
            for (int i = 0; i < r.Units.Count; i++)
            {
                var u = r.Units[i];
                if (i == 0)
                {
                    if (r.To.Free && u.S >= r.Hold - 0.01f && !Yields(r)) { r.To.Reserved = u; r.To.Last = r.From.Id; }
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

        /// <summary>Where several conveyors end at one station: the preferred one goes first, equals take turns.</summary>
        bool Yields(Route r)
        {
            foreach (var o in Routes) if (o != r && o.To == r.To && o.Valid && o.Units.Count > 0 && o.Units[0].S >= o.Hold - 0.01f && (o.Rank < r.Rank || o.Rank == r.Rank && r.To.Last == r.From.Id)) return true;
            return false;
        }

        /// <summary>A storage track takes a car in as soon as there is room and hands the oldest one on.</summary>
        void TickStore(Station s)
        {
            if (s.Unit != null) { s.Progress = Math.Min(1, s.Progress + Step / 0.6f); if (s.Progress >= 1 && s.Store.Count < s.Def.store) { s.Store.Add(s.Unit); s.Unit = null; s.Progress = 0; } }
            if (s.Store.Count > 0 && s.Leaving == null && Send(s, s.Store[0])) s.Store.RemoveAt(0);
            s.Status = !HasInput(s) || !HasOutput(s) ? StationStatus.NotConnected : s.Store.Count >= s.Def.store ? StationStatus.Blocked : s.Store.Count == 0 && s.Unit == null ? StationStatus.Starved : StationStatus.Working; s.Slack = 1;
        }

        void TickStation(Station s)
        {
            if (s.Def.store > 0) { TickStore(s); return; }
            var hold = Gate == null ? StationStatus.Working : Gate(s);
            if (s.Def.In < 0 && s.Free && hold == StationStatus.Working && HasOutput(s))
            {
                if (NextUnit != null) s.Unit = NextUnit(s); else if (NextDesign != null) s.Unit = new Unit { Design = NextDesign() };
                s.Progress = 0;
                if (s.Unit != null) { s.Unit.Id = nextId++; s.Unit.State = AssemblyState.Rails; if (Gate != null) hold = Gate(s); }
            }
            var status = s.Unit == null && hold != StationStatus.Working ? hold : StationStatus.Starved;
            if (s.Unit != null)
            {
                if (s.Progress < 1)
                {
                    status = hold;
                    if (hold == StationStatus.Working)
                    {
                        s.Progress = Math.Min(1, s.Progress + Step / s.CycleSeconds);
                        Worked?.Invoke(s);
                        if (s.Progress >= 1) Completed?.Invoke(s);
                    }
                }
                if (s.Progress >= 1 && s.Def.Out >= 0) s.Unit.State = (AssemblyState)s.Def.Out; // views show the work in between
                if (s.Progress >= 1) { if (!Release(s)) status = StationStatus.Blocked; }
            }
            else if (s.Leaving != null && !s.Leaving.Moving) status = StationStatus.Blocked;
            if (s.Def.In < 0 && s.Unit == null && s.Leaving == null && !HasOutput(s)) status = StationStatus.NotConnected;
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
                Produced++; s.Completed++; var done = s.Unit; s.Unit = null; Delivered?.Invoke(done);
                return true;
            }
            if (!Send(s, s.Unit)) return false; s.Unit = null; return true;
        }

        /// <summary>Puts a car on the best free conveyor behind a station.</summary>
        bool Send(Station s, Unit car)
        {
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
                load += r.Rank * 1000; if (load < bestLoad) { best = r; bestLoad = load; }
            }
            if (best == null) return false;
            car.S = 0; car.Moving = true;
            best.Units.Add(car);
            s.Leaving = car; s.Completed++;
            return true;
        }

        // ---------------------------------------------------------------- saving

        public LineSave Save()
        {
            var d = new LineSave { width = Width, depth = Depth, nextId = nextId, time = Time, produced = Produced, scrapped = Scrapped, finishes = finishTimes.ToArray() };
            foreach (var s in Stations)
                d.stations.Add(new StationSave { id = s.Id, def = s.Def.id, x = s.X, z = s.Z, dir = s.Dir, crew = s.Crew, completed = s.Completed, progress = s.Progress, busy = s.Busy, blocked = s.Blocked, starved = s.Starved, slack = s.Slack, value = s.Value, line = s.Line?.Id ?? 0, at = s.At, tool = s.Tool, setup = s.Setup, setupTotal = s.SetupTotal, install = s.Install, pass = s.Pass, last = s.Last, stored = s.Store.ConvertAll(UnitSave.From),
                    leaving = s.Leaving?.Id ?? 0, reserved = s.Reserved?.Id ?? 0, units = s.Unit == null ? new List<UnitSave>() : new List<UnitSave> { UnitSave.From(s.Unit) } });
            foreach (var r in Routes) { var e = new RouteSave { from = r.From.Id, to = r.To.Id, line = r.Line?.Id ?? 0, rank = r.Rank, valid = r.Valid }; if (r.Valid) { e.cells = new int[r.Cells.Count * 2]; for (int i = 0; i < r.Cells.Count; i++) { e.cells[i * 2] = r.Cells[i].x; e.cells[i * 2 + 1] = r.Cells[i].z; } } foreach (var u in r.Units) e.units.Add(UnitSave.From(u)); d.routes.Add(e); }
            foreach (var l in Lines) d.lines.Add(l.Save());
            return d;
        }

        /// <summary>Replaces everything with a saved line. Conveyors keep their exact cells.</summary>
        public void Load(LineSave d, Func<string, StationDef> defs)
        {
            Stations.Clear(); Routes.Clear(); Lines.Clear(); Finished.Clear(); finishTimes.Clear(); carry = 0;
            Width = d.width; Depth = d.depth; nextId = d.nextId; Time = d.time; Produced = d.produced; Scrapped = d.scrapped;
            foreach (float t in d.finishes) finishTimes.Enqueue(t);
            foreach (var s in d.stations)
                Stations.Add(new Station { Id = s.id, Def = defs(s.def) ?? throw new FormatException("Unknown station " + s.def), X = s.x, Z = s.z, Dir = s.dir, Crew = s.crew, Completed = s.completed, Progress = s.progress, Busy = s.busy, Blocked = s.blocked, Starved = s.starved, Slack = s.slack, Value = s.value, At = s.at, Tool = s.tool, Setup = s.setup, SetupTotal = s.setupTotal, Install = s.install, Pass = s.pass, Last = s.last,
                    Unit = s.units.Count > 0 ? s.units[0].Restore() : null });
            Station Find(int id) { foreach (var s in Stations) if (s.Id == id) return s; throw new FormatException("Route to a missing station"); }
            foreach (var l in d.lines) Lines.Add(new ProductionLine(l, l.door == 0 ? null : Find(l.door)));
            foreach (var s in d.stations) { var st = Find(s.id); st.Line = LineById(s.line); foreach (var u in s.stored) st.Store.Add(u.Restore()); }
            foreach (var e in d.routes)
            {
                var r = new Route { From = Find(e.from), To = Find(e.to), Line = LineById(e.line), Rank = e.rank }; Routes.Add(r);
                if (e.valid) { r.Cells = new List<(int x, int z)>(); for (int i = 0; i + 1 < e.cells.Length; i += 2) r.Cells.Add((e.cells[i], e.cells[i + 1])); Measure(r); }
                if (r.Valid) foreach (var u in e.units) r.Units.Add(u.Restore());
            }
            foreach (var s in d.stations)
            {
                var st = Find(s.id);
                foreach (var r in Routes) foreach (var u in r.Units) { if (r.From == st && u.Id == s.leaving) st.Leaving = u; if (r.To == st && u.Id == s.reserved) st.Reserved = u; }
            }
            RefreshShared(); var edges = Edges(Lines); foreach (var l in Lines) l.Issues = Inspect(l, edges);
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
        public Station Bottleneck(ProductionLine line = null)
        {
            Station best = null; var group = line == null ? null : Group(line);
            foreach (var s in Stations) if ((line == null || s.Line != null && group.Contains(s.Line)) && s.Slack < (best?.Slack ?? 0.15f)) best = s;
            return best;
        }

        public int InProgress
        {
            get
            {
                int n = 0;
                foreach (var s in Stations) n += s.Store.Count + (s.Unit != null ? 1 : 0);
                foreach (var r in Routes) n += r.Units.Count;
                return n;
            }
        }
    }
}
