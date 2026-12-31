using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    [Serializable]
    public class ProductionLineSave { public int id, door, into, from, rank, model, next, pace = 1, built, builtMonth, builtLast, started; public string name = ""; public int[] cells = Array.Empty<int>(); public bool paused, retooling; public double nextCost; public float downMonth, downLast; }

    /// <summary>What stops a drawn line from producing complete cars. Station is where the problem shows; Need is the step that is missing.</summary>
    public class LineIssue { public string Kind, Text; public Station Station; public AssemblyState? Need; }

    /// <summary>
    /// A production route drawn by the player: directed cells across the floor, the stations standing on it, the doorway
    /// it ends at and the model it is set up for. The conveyors between stations are derived from it.
    /// </summary>
    public class ProductionLine
    {
        public int Id, Model, Next, Pace = 1; public string Name = ""; public bool Paused, Retooling; public double NextCost;
        public List<(int x, int z)> Cells = new List<(int x, int z)>(); public Station Door;
        public int Built, BuiltMonth, BuiltLast, Started; public float DownMonth, DownLast; // cars delivered; days lost to retooling
        public int Into, From, Rank; // the route it runs into at its end, the one it parts from at its start; -1 = its cars go first, 1 = last
        public List<LineIssue> Issues = new List<LineIssue>(); public bool Sound => Issues.Count == 0;

        public ProductionLine() { }
        public ProductionLine(ProductionLineSave s, Station door)
        {
            Id = s.id; Name = s.name; Model = s.model; Next = s.next; Pace = s.pace; Paused = s.paused; Retooling = s.retooling; NextCost = s.nextCost; Built = s.built; BuiltMonth = s.builtMonth; BuiltLast = s.builtLast; Started = s.started; DownMonth = s.downMonth; DownLast = s.downLast; Into = s.into; From = s.from; Rank = s.rank; Door = door;
            for (int i = 0; i + 1 < s.cells.Length; i += 2) Cells.Add((s.cells[i], s.cells[i + 1]));
        }
        public ProductionLineSave Save()
        {
            var s = new ProductionLineSave { id = Id, name = Name, model = Model, next = Next, pace = Pace, paused = Paused, retooling = Retooling, nextCost = NextCost, built = Built, builtMonth = BuiltMonth, builtLast = BuiltLast, started = Started, downMonth = DownMonth, downLast = DownLast, into = Into, from = From, rank = Rank, door = Door?.Id ?? 0, cells = new int[Cells.Count * 2] };
            for (int i = 0; i < Cells.Count; i++) { s.cells[i * 2] = Cells[i].x; s.cells[i * 2 + 1] = Cells[i].z; } return s;
        }

        /// <summary>Direction of travel when leaving a cell.</summary>
        public int Dir(int i)
        {
            if (i >= Cells.Count - 1) { if (Door != null) return Door.Dir; i = Cells.Count - 2; if (i < 0) return 1; }
            return FactorySim.Heading(Cells[i], Cells[i + 1]);
        }
        public bool Straight(int i) => i > 0 && i < Cells.Count - 1 && FactorySim.Heading(Cells[i - 1], Cells[i]) == FactorySim.Heading(Cells[i], Cells[i + 1]);
        public (int x, int z) End => Cells[Cells.Count - 1];
    }

    /// <summary>Route-first construction. The lab does not use it: there, Lines stays empty.</summary>
    public partial class FactorySim
    {
        public readonly List<ProductionLine> Lines = new List<ProductionLine>();
        public Func<Station, StationStatus> Peek; // like Gate, but must not change anything

        public static readonly string[] StateNames = { "bare rails", "frame on its axles", "frame with a body", "car with an engine", "car on its wheels", "finished car" };
        static readonly string[] StepNames = { "", "the frame", "the body", "the engine", "the wheels", "trim and paint" };

        public static int Heading((int x, int z) a, (int x, int z) b) => b.z > a.z ? 0 : b.x > a.x ? 1 : b.z < a.z ? 2 : 3;
        public ProductionLine LineById(int id) { foreach (var l in Lines) if (l.Id == id) return l; return null; }
        public List<Station> StationsOf(ProductionLine line) { var l = Stations.FindAll(s => s.Line == line && s != line.Door); l.Sort((a, b) => a.At.CompareTo(b.At)); return l; }
        public ProductionLine LineAt(int x, int z, out int index) { foreach (var l in Lines) { index = l.Cells.IndexOf((x, z)); if (index >= 0) return l; } index = -1; return null; }
        public static bool IsDoor(Station s) => s.Def.Out < 0;
        /// <summary>All routes joined to this one, directly or through others. They build one model together.</summary>
        public List<ProductionLine> Group(ProductionLine line)
        {
            var l = new List<ProductionLine> { line }; for (int i = 0; i < l.Count; i++) foreach (var o in Lines) if (!l.Contains(o) && (o.Into == l[i].Id || o.From == l[i].Id || l[i].Into == o.Id || l[i].From == o.Id)) l.Add(o); l.Sort((a, b) => a.Id.CompareTo(b.Id)); return l;
        }
        static (int x, int z) Apron(Station door) => (door.X - 2 * DX[door.Dir], door.Z - 2 * DZ[door.Dir]);
        public (int x, int z) ApronOf(Station door) => Apron(door);
        static bool Covers(Station s, int x, int z) => Math.Abs(s.X - x) <= 1 && Math.Abs(s.Z - z) <= 1;
        public int CarsOn(ProductionLine line) { int n = 0; foreach (var s in Stations) { if (s.Unit != null && s.Unit.Line == line.Id && !IsDoor(s)) n++; foreach (var u in s.Store) if (u.Line == line.Id) n++; } foreach (var r in Routes) foreach (var u in r.Units) if (u.Line == line.Id) n++; return n; }

        // ---------------------------------------------------------------- drawing

        /// <summary>
        /// Shortest path with few turns from one cell to another round everything in the way. Stations without a route may
        /// be crossed straight through the middle, which puts them on the new route. Null with a reason when there is none.
        /// </summary>
        /// <param name="heading">Direction the route already has at the start, or -1.</param>
        /// <param name="leave">Direction in which it continues after the goal (a doorway or the head of a route), or -1.</param>
        public List<(int x, int z)> Trace((int x, int z) from, int heading, (int x, int z) to, int leave, bool sharedGoal, out string why)
        {
            why = null; bool In((int x, int z) c) => c.x >= 0 && c.z >= 0 && c.x < Width && c.z < Depth;
            if (!In(from) || !In(to)) { why = "Outside the factory floor"; return null; } if (from == to) return new List<(int, int)> { from };
            var blocked = new bool[Width, Depth]; var loose = new Station[Width, Depth];
            foreach (var s in Stations)
            {
                if (IsDoor(s)) { var a = Apron(s); if (In(a) && a != to) blocked[a.x, a.z] = true; continue; }
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (s.Line != null) blocked[s.X + i, s.Z + j] = true; else loose[s.X + i, s.Z + j] = s;
            }
            foreach (var l in Lines) foreach (var c in l.Cells) if (c != from && !(sharedGoal && c == to)) blocked[c.x, c.z] = true;
            if (blocked[from.x, from.z]) { why = "Start on free floor, or at the end of a route"; return null; } if (blocked[to.x, to.z]) { why = "Something already stands here"; return null; }
            if (loose[to.x, to.z] != null) { why = $"Draw straight through the middle of the {loose[to.x, to.z].Def.name.ToLowerInvariant()} to its far side"; return null; }
            int n = Width * Depth * 4; var cost = new int[n]; var prev = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { cost[i] = int.MaxValue; prev[i] = -1; }
            var open = new SortedSet<(int c, int id)>(); int Id(int x, int z, int d) => (z * Width + x) * 4 + d;
            for (int d = 0; d < 4; d++) if (heading < 0 || d == heading) { cost[Id(from.x, from.z, d)] = 0; open.Add((0, Id(from.x, from.z, d))); }
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top); int id = top.id, d = id & 3, x = (id >> 2) % Width, z = (id >> 2) / Width; if (done[id]) continue; done[id] = true;
                if ((x, z) == to && (leave < 0 || d != ((leave + 2) & 3)))
                {
                    var path = new List<(int x, int z)>(); for (int k = id; k >= 0; k = prev[k]) path.Add(((k >> 2) % Width, (k >> 2) / Width)); path.Reverse(); return path;
                }
                for (int nd = 0; nd < 4; nd++)
                {
                    if (nd == ((d + 2) & 3) || nd != d && loose[x, z] != null) continue; int nx = x + DX[nd], nz = z + DZ[nd]; if (!In((nx, nz)) || blocked[nx, nz]) continue;
                    var s = loose[nx, nz]; if (s != null && ((nd & 1) == 0 ? s.X != nx : s.Z != nz)) continue;
                    int ni = Id(nx, nz, nd), nc = top.c + 10 + (nd == d ? 0 : 25); if (nc >= cost[ni]) continue; cost[ni] = nc; prev[ni] = id; open.Add((nc, ni));
                }
            }
            why = "There is no way through"; return null;
        }

        /// <summary>
        /// Lays a drawn path: a new line, or a continuation when 'extend' is given and the path starts at its end. Ending at
        /// the head of another line joins the two; ending before a doorway completes the route.
        /// </summary>
        public ProductionLine Draw(ProductionLine extend, List<(int x, int z)> path, Station door)
        {
            var line = extend; if (line == null) { line = new ProductionLine { Id = nextId++ }; int n = 1; while (Lines.Exists(l => l.Name == "Line " + n)) n++; line.Name = "Line " + n; Lines.Add(line); }
            var after = Lines.Find(l => l != line && l.Cells.Count > 0 && l.Cells[0] == path[path.Count - 1]);
            if (extend == null) { var source = Lines.Find(l => l != line && l != after && l.Cells.Contains(path[0])); if (source != null) line.From = source.Id; }
            for (int i = extend == null ? 0 : 1; i < path.Count; i++) line.Cells.Add(path[i]); if (door != null) line.Door = door;
            if (door == null && after == null) { var goal = Lines.Find(l => l != line && l.Cells.Contains(path[path.Count - 1])); if (goal != null && path.Count > 1) line.Into = goal.Id; }
            if (after != null)
            {
                int offset = line.Cells.Count - 1; for (int i = 1; i < after.Cells.Count; i++) line.Cells.Add(after.Cells[i]); line.Door = after.Door; line.Into = after.Into; foreach (var o in Lines) { if (o.Into == after.Id) o.Into = line.Id; if (o.From == after.Id) o.From = line.Id; }
                foreach (var s in Stations) if (s.Line == after) { s.Line = line; s.At += offset; }
                foreach (var r in Routes) { if (r.Line == after) r.Line = line; foreach (var u in r.Units) if (u.Line == after.Id) u.Line = line.Id; } foreach (var s in Stations) { if (s.Unit?.Line == after.Id) s.Unit.Line = line.Id; foreach (var u in s.Store) if (u.Line == after.Id) u.Line = line.Id; }
                if (line.Model == 0) { line.Model = after.Model; line.Next = after.Next; line.NextCost = after.NextCost; line.Retooling = after.Retooling; } line.Built += after.Built; line.BuiltMonth += after.BuiltMonth; line.BuiltLast += after.BuiltLast; line.Started += after.Started; Lines.Remove(after);
            }
            foreach (var s in Stations)
            {   // stations without a route that the path runs straight through
                if (s.Line != null || IsDoor(s)) continue; int i = line.Cells.IndexOf((s.X, s.Z)); if (i >= 0 && line.Straight(i)) { s.Line = line; s.At = i; s.Dir = line.Dir(i); if (s.Unit != null) s.Unit.Line = line.Id; }
            }
            Rebuild(line); return line;
        }

        /// <summary>Takes up the track from a cell onwards, or before it when only empty track lies there. Stations stay on the floor without a route.</summary>
        public void Erase(ProductionLine line, int index)
        {
            var list = StationsOf(line); bool head = list.Count > 0 && index < list[0].At - 1;
            if (head) { line.Cells.RemoveRange(0, index + 1); line.From = 0; foreach (var s in list) s.At -= index + 1; }
            else { line.Cells.RemoveRange(index, line.Cells.Count - index); line.Door = null; line.Into = 0; foreach (var s in list) if (s.At + 1 >= index) { s.Line = null; s.At = -1; } }
            if (line.Cells.Count < 2) { foreach (var s in StationsOf(line)) { s.Line = null; s.At = -1; } Lines.Remove(line); }
            Rebuild(line);
        }

        /// <summary>The free place on a route nearest to a cell. False with a reason when the station cannot stand there.</summary>
        public bool Snap(StationDef def, int cx, int cz, Station moving, out ProductionLine line, out int at, out string why)
        {
            line = null; at = -1; why = Lines.Count == 0 ? "Draw a production route first" : "Stations stand on a production route. Point at one"; int best = 4, near = 4; bool fits = false;
            foreach (var l in Lines)
                for (int i = 0; i < l.Cells.Count; i++)
                {
                    var c = l.Cells[i]; int d = Math.Abs(c.x - cx) + Math.Abs(c.z - cz); if (d >= 4) continue; string p = SpotProblem(l, i, moving);
                    if (p == null ? d < best || !fits : !fits && d < near) { line = l; at = i; if (p == null) { best = d; fits = true; why = null; } else { near = d; why = p; } }
                }
            return fits;
        }

        string SpotProblem(ProductionLine l, int i, Station moving)
        {
            var c = l.Cells[i]; if (!l.Straight(i)) return i == 0 || i == l.Cells.Count - 1 ? "The route must continue on both sides of a station" : "A station needs three straight cells of track"; if (c.x < 1 || c.z < 1 || c.x >= Width - 1 || c.z >= Depth - 1) return "Too close to the wall: leave one free row beside the route";
            foreach (var s in Stations)
            {
                if (s == moving) continue; if (IsDoor(s)) { var a = Apron(s); if (Math.Abs(a.x - c.x) <= 1 && Math.Abs(a.z - c.z) <= 1) return "Keep the space before the doorway free"; continue; }
                if (Math.Abs(s.X - c.x) < 3 && Math.Abs(s.Z - c.z) < 3) return $"The {s.Def.name.ToLowerInvariant()} is in the way";
            }
            foreach (var o in Lines) for (int k = 0; k < o.Cells.Count; k++) if (!(o == l && Math.Abs(k - i) <= 1) && Math.Abs(o.Cells[k].x - c.x) <= 1 && Math.Abs(o.Cells[k].z - c.z) <= 1) return o == l ? "The route bends too close to this place" : $"{o.Name} runs too close";
            return null;
        }

        public Station PlaceOn(StationDef def, ProductionLine line, int at, int crew = 0)
        {
            if (SpotProblem(line, at, null) != null) return null; var s = new Station { Id = nextId++, Def = def, X = line.Cells[at].x, Z = line.Cells[at].z, Dir = line.Dir(at), Crew = crew, Line = line, At = at }; Stations.Add(s); Rebuild(line); return s;
        }
        public bool MoveOn(Station s, ProductionLine line, int at)
        {
            if (SpotProblem(line, at, s) != null) return false; var old = s.Line; s.Line = line; s.At = at; s.X = line.Cells[at].x; s.Z = line.Cells[at].z; s.Dir = line.Dir(at);
            if (!Group(line).Contains(old)) { if (s.Unit != null) s.Unit.Line = line.Id; foreach (var u in s.Store) u.Line = line.Id; }
            if (old != null && old != line) Rebuild(old); Rebuild(line); return true;
        }
        /// <summary>Removes a station or doorway; a car inside is discarded.</summary>
        public void TakeOut(Station s)
        {
            Stations.Remove(s); foreach (var l in Lines.ToArray()) if (l.Door == s || s.Line == l) { if (l.Door == s) l.Door = null; Rebuild(l); } if (s.Unit != null) { var u = s.Unit; s.Unit = null; Discard(u); } foreach (var u in s.Store) Discard(u); s.Store.Clear();
        }

        /// <summary>Doorways are cut into the two outer walls that are drawn: the far wall and the right-hand wall.</summary>
        public string DoorSpot(int cx, int cz, out int x, out int z, out int dir)
        {
            bool side = Width - 1 - cx < Depth - 1 - cz; dir = side ? 1 : 0; int ax = side ? Width - 1 : Math.Max(1, Math.Min(Width - 2, cx)), az = side ? Math.Max(1, Math.Min(Depth - 2, cz)) : Depth - 1; x = ax + 2 * DX[dir]; z = az + 2 * DZ[dir];
            foreach (var s in Stations) if (IsDoor(s)) { if (s.Dir == dir && Math.Abs(s.X - x) + Math.Abs(s.Z - z) < 3) return "Too close to another doorway"; } else if (Covers(s, ax, az)) return $"The {s.Def.name.ToLowerInvariant()} stands in front of this wall";
            foreach (var l in Lines) { int i = l.Cells.IndexOf((ax, az)); if (i >= 0 && (i < l.Cells.Count - 1 || l.Door != null)) return $"{l.Name} runs along the wall here"; } return null;
        }
        public Station PlaceDoor(StationDef def, int cx, int cz)
        {
            if (DoorSpot(cx, cz, out int x, out int z, out int dir) != null) return null; var s = new Station { Id = nextId++, Def = def, X = x, Z = z, Dir = dir, Crew = 0 }; Stations.Add(s);
            foreach (var l in Lines) if (l.Door == null && l.Cells.Count > 1 && l.End == Apron(s) && Heading(l.Cells[l.Cells.Count - 2], l.End) != ((dir + 2) & 3)) { l.Door = s; Rebuild(l); } return s;
        }

        /// <summary>Larger premises are added on the near and left side, so everything keeps its place at the walls.</summary>
        public void Grow(int width, int depth)
        {
            int dx = width - Width, dz = depth - Depth; Width = width; Depth = depth; foreach (var s in Stations) { s.X += dx; s.Z += dz; }
            foreach (var l in Lines) for (int i = 0; i < l.Cells.Count; i++) l.Cells[i] = (l.Cells[i].x + dx, l.Cells[i].z + dz);
            foreach (var r in Routes) if (r.Valid) { for (int i = 0; i < r.Cells.Count; i++) r.Cells[i] = (r.Cells[i].x + dx, r.Cells[i].z + dz); Measure(r); }
        }

        // ---------------------------------------------------------------- conveyors and checks derived from the route

        /// <summary>Whether one kind of station can stand directly behind another.</summary>
        public static bool Follows(StationDef a, StationDef b) => a.store > 0 ? b.In >= 0 : b.store > 0 ? a.Out >= 0 : a.Out >= 0 && a.Out == b.In;
        public static bool Follows(Station a, Station b) => a.OutState >= 0 && a.OutState == b.InState;

        /// <summary>A stretch of track from one station to the next, whether or not the two fit together.</summary>
        public class Edge { public Station From, To; public ProductionLine Line; public List<(int x, int z)> Cells; public int Rank; }

        /// <summary>Follows every route from every station to the next one, through the places where routes join and part.</summary>
        List<Edge> Edges(List<ProductionLine> lines)
        {
            var l = new List<Edge>(); foreach (var line in lines) foreach (var s in StationsOf(line)) Walk(line, s.At + 2, s, new List<(int x, int z)>(), 0, 0, l);
            for (int pass = 0; pass < 8; pass++) { bool more = false; foreach (var e in l) if (e.To.Def.store > 0 && e.To.Pass != e.From.OutState && e.From.OutState >= 0) { e.To.Pass = e.From.OutState; more = true; } if (!more) break; }
            return l;
        }
        void Walk(ProductionLine line, int at, Station from, List<(int x, int z)> done, int rank, int depth, List<Edge> l)
        {
            if (depth > 12) return; Station next = null; foreach (var s in Stations) if (s.Line == line && s != line.Door && s.At >= at && (next == null || s.At < next.At)) next = s; int stop = next == null ? line.Cells.Count : next.At - 1;
            List<(int x, int z)> Until(int end) { var c = new List<(int x, int z)>(done); for (int i = at; i < end && i < line.Cells.Count; i++) c.Add(line.Cells[i]); return c; }
            foreach (var o in Lines) if (o.From == line.Id && o.Cells.Count > 0) { int j = line.Cells.IndexOf(o.Cells[0]); if (j >= at && j < stop) Walk(o, 1, from, Until(j + 1), o.Rank != 0 ? o.Rank : rank, depth + 1, l); }
            if (next != null) { l.Add(new Edge { From = from, To = next, Line = from.Line, Cells = Until(next.At - 1), Rank = rank }); return; }
            if (line.Door != null) { l.Add(new Edge { From = from, To = line.Door, Line = from.Line, Cells = Until(line.Cells.Count), Rank = rank }); return; }
            var goal = line.Into == 0 ? null : LineById(line.Into); if (goal == null) return; int k = goal.Cells.IndexOf(line.End); if (k >= 0) Walk(goal, k, from, Until(line.Cells.Count - 1), line.Rank != 0 ? line.Rank : rank, depth + 1, l);
        }

        /// <summary>Forgets connections whose place no longer exists.</summary>
        void CheckJoins()
        {
            foreach (var l in Lines)
            {
                if (l.Into != 0) { var t = LineById(l.Into); if (t == null || l.Cells.Count == 0 || !t.Cells.Contains(l.End) || l.Door != null) l.Into = 0; }
                if (l.From != 0) { var t = LineById(l.From); if (t == null || l.Cells.Count == 0 || !t.Cells.Contains(l.Cells[0])) l.From = 0; }
            }
        }

        /// <summary>Derives the conveyors again for a route and all it is joined to. Cars under way keep their place where it still exists; the rest are discarded.</summary>
        void Rebuild(ProductionLine line)
        {
            var group = new HashSet<ProductionLine>(); void Join(ProductionLine l) { if (l != null && Lines.Contains(l)) group.UnionWith(Group(l)); }
            Join(line); foreach (var o in Lines) if (o.Into == line.Id || o.From == line.Id) Join(o); Join(LineById(line.Into)); Join(LineById(line.From)); CheckJoins(); group.Add(line);
            var ordered = new List<ProductionLine>(group); ordered.Sort((a, b) => a.Id.CompareTo(b.Id)); var live = ordered.FindAll(Lines.Contains);
            var old = Routes.FindAll(r => group.Contains(r.Line) || r.Line != null && !Lines.Contains(r.Line)); Routes.RemoveAll(old.Contains); var fresh = new List<Route>(); var edges = Edges(live);
            foreach (var e in edges)
            {
                if (!Follows(e.From, e.To)) continue; var r = old.Find(o => o.From == e.From && o.To == e.To); bool kept = r != null; if (kept) old.Remove(r); else r = new Route { From = e.From, To = e.To };
                float before = r.Length; r.Line = e.Line; r.Rank = e.Rank; r.Cells = e.Cells; Measure(r); if (kept) Refit(r, before); Routes.Add(r); fresh.Add(r);
            }
            RefreshShared();
            foreach (var o in old) foreach (var u in o.Units)
            {
                if (o.From.Leaving == u) o.From.Leaving = null; if (o.To.Reserved == u) o.To.Reserved = null; bool placed = false;
                foreach (var r in fresh)
                {
                    if (r.To.InState != (int)u.State || placed) continue; int n = r.Units.Count; float s = n == 0 ? r.Hold : Math.Min(r.Hold, r.Units[n - 1].S - Spacing), clear = Math.Min(Spacing, r.Length); if (s < 0 || s < clear && (r.From.Unit != null || r.From.Leaving != null)) continue;
                    u.S = s; u.Moving = false; if (LineById(u.Line) == null) u.Line = r.Line.Id; r.Units.Add(u); if (s < clear) r.From.Leaving = u; placed = true;
                }
                if (!placed) Discard(u);
            }
            foreach (var l in ordered) l.Issues = Inspect(l, edges);
        }

        string Makers(AssemblyState state, StationDef[] defs) { var l = new List<string>(); if (defs != null) foreach (var d in defs) if (d.Out == (int)state && d.In != d.Out) l.Add(d.name.ToLowerInvariant()); return l.Count == 0 ? "station" : string.Join(" or ", l); }
        public StationDef[] KnownStations; // used to name the stations that would close a gap

        static string Steps(int from, int to) { var l = new List<string>(); for (int i = from + 1; i <= to && i < StepNames.Length; i++) l.Add(StepNames[i]); return l.Count == 0 ? "nothing" : l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1)) + " and " + l[l.Count - 1]; }

        public void Refresh(ProductionLine line) => Rebuild(line);

        /// <summary>Everything that keeps a route from turning parts into finished cars. Depends on the layout only, never on time.</summary>
        List<LineIssue> Inspect(ProductionLine line, List<Edge> edges)
        {
            var l = new List<LineIssue>(); void Add(string kind, Station s, AssemblyState? need, string text) => l.Add(new LineIssue { Kind = kind, Station = s, Need = need, Text = text }); var seq = StationsOf(line); bool joined = line.Into != 0 || line.From != 0;
            if (seq.Count == 0 && !joined && Lines.TrueForAll(o => o.Into != line.Id)) Add("start", null, AssemblyState.Rails, "No station yet. A craft bay builds a whole car; a frame shop begins a line of specialists");
            foreach (var s in seq)
            {
                var into = edges.FindAll(e => e.To == s); string bn = s.Def.name.ToLowerInvariant();
                if (into.Count == 0 && s.Def.store > 0) Add("start", s, null, "Nothing arrives at the storage track. It stands between two stations");
                else if (into.Count == 0 && s.InState >= 0) Add("start", s, null, $"The {bn} waits for a {StateNames[s.InState]}. Put a {Makers((AssemblyState)s.InState, KnownStations)} before it");
                foreach (var e in into)
                {
                    if (Follows(e.From, s)) continue; int a = e.From.OutState, b = s.InState; string an = e.From.Def.name.ToLowerInvariant(); if (a < 0) continue;
                    if (s.Def.In < 0) Add("order", s, null, $"The {bn} begins a new car, so it must be the first station on its route");
                    else if (s.Def.store > 0) Add("order", s, null, "Two routes bring different things to the storage track");
                    else if (a > b) Add("order", s, null, $"The {bn} comes too late: {StepNames[Math.Min(5, s.OutState)]} is already done in the {an}");
                    else Add("gap", s, (AssemblyState)a, $"Between {an} and {bn}: {Steps(a, b)} still missing");
                }
                foreach (var e in edges) if (e.From == s && IsDoor(e.To) && s.OutState < (int)AssemblyState.Finished && s.OutState >= 0) { Add("end", s, (AssemblyState)s.OutState, $"After the {bn} the car still needs {Steps(s.OutState, 5)}"); break; }
                if (line.Door == null && line.Into == 0 && s == seq[seq.Count - 1] && s.OutState >= 0 && s.OutState < (int)AssemblyState.Finished && !edges.Exists(e => e.From == s)) Add("end", s, (AssemblyState)s.OutState, $"After the {bn} the car still needs {Steps(s.OutState, 5)}");
            }
            foreach (var a in edges) { if (a.Line != line) continue; if (edges.Exists(b => b.From != a.From && b.To != a.To && a.Cells.Exists(b.Cells.Contains))) { Add("join", a.From, null, "Routes join and part on the same stretch. Put a station or a storage track between the two places"); break; } }
            if (line.Door == null && line.Into == 0) Add("door", null, null, "The route must end at a doorway in an outer wall, or in another route"); return l;
        }

        /// <summary>Brings the shown status of every station up to date without letting time pass, for building while paused.</summary>
        public void Recheck()
        {
            foreach (var s in Stations)
            {
                var hold = Peek == null ? StationStatus.Working : Peek(s); var status = s.Unit == null ? hold == StationStatus.Working ? StationStatus.Starved : hold : s.Progress >= 1 ? StationStatus.Blocked : hold;
                if (s.Def.store > 0) { s.Status = !HasInput(s) || !HasOutput(s) ? StationStatus.NotConnected : s.Store.Count > 0 ? StationStatus.Working : StationStatus.Starved; continue; }
                if ((status == StationStatus.Starved || status == StationStatus.Blocked) && (!HasInput(s) || !HasOutput(s))) status = StationStatus.NotConnected; s.Status = status;
            }
        }
    }
}
