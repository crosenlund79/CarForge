using System;
using System.Collections.Generic;
using CarForge.Core;
using UnityEngine;

namespace CarForge.Lab
{
    /// <summary>Draws a production hall from the simulation's state. Shared by the Visual Lab and the game; never changes the simulation.</summary>
    public class FloorPainter
    {
        readonly LabContent content; readonly Stage stage; readonly FactorySim sim;
        public readonly StationShow Show;
        public bool Cars = true, Workers = true, Plan;      // planning hides cars and workers and adds grid and direction arrows
        public Func<Station, int, bool> IsFounder;          // whether a place at a station is taken by the founder
        public Func<Station, Color> PlanColor;              // footprint colour in planning
        public PropSpot[] Dressing; public string Floor = "concrete"; public float StationClear = 2.95f;
        public bool Doorways;                               // the game cuts doorways into the walls; the lab's hall is closed
        public int Stock; // how much lies in the stores: that many piles are drawn along the left wall
        static readonly string[] Piles = { "crates", "cartons", "enginecrates", "pallets", "wheelstack", "crates", "drums", "tyres" };
        public ProductionLine Chosen; public Func<Station, (Color input, Color output)> Ports; // planning: highlighted route, state of the connection points
        readonly Dictionary<(int, int), int> belts = new Dictionary<(int, int), int>(); // cell -> direction, 4 = turntable
        readonly List<Rect> taken = new List<Rect>(); (int x, int z)? ghost;

        public FloorPainter(LabContent content, Stage stage, FactorySim sim) { this.content = content; this.stage = stage; this.sim = sim; Show = new StationShow(content, stage); Dressing = content.Factory.dressing; }

        public static Vector3 At(int cx, int cz) { var c = FactorySim.Centre(cx, cz); return new Vector3(c.x, 0, c.z); }
        public static Vector3 Fwd(int dir) => new Vector3(FactorySim.DX[dir], 0, FactorySim.DZ[dir]);

        public void Draw(Station selected, float anim)
        {
            frame = anim;
            List<int> doors = null; if (Doorways) { doors = new List<int>(); foreach (var s in sim.Stations) if (FactorySim.IsDoor(s)) doors.Add(s.Dir == 0 ? s.X + 1 : -(s.Z + 1)); doors.Sort(); }
            stage.Draw(content.Hall(sim.Width, sim.Depth, Floor, doors), Vector3.zero);
            if (Plan) stage.Draw(content.Grid(sim.Width, sim.Depth), Vector3.zero);
            belts.Clear();
            foreach (var l in sim.Lines) DrawTrack(l);
            foreach (var r in sim.Routes)
            {
                if (!r.Valid || r.Line != null) continue;
                int inDir = r.From.Dir;
                for (int i = 0; i < r.Cells.Count; i++)
                {
                    var c = r.Cells[i]; int outDir = r.To.Dir;
                    if (i + 1 < r.Cells.Count) { var n = r.Cells[i + 1]; for (int k = 0; k < 4; k++) if (c.x + FactorySim.DX[k] == n.x && c.z + FactorySim.DZ[k] == n.z) outDir = k; }
                    int kind = inDir == outDir ? inDir : 4;
                    belts[c] = belts.TryGetValue(c, out int old) && old != kind ? 4 : kind;
                    if (Plan) stage.Draw(content.Arrow(outDir), At(c.x, c.z));
                    inDir = outDir;
                }
            }
            int beltFrame = (int)(anim * 10) % LabContent.BeltFrames;
            foreach (var b in belts) stage.Draw(content.Belt(b.Value, beltFrame), At(b.Key.Item1, b.Key.Item2));

            foreach (var s in sim.Stations)
            {
                var tint = s == selected ? new Color(1, 0.85f, 0.5f, 0.05f) : default; float p = sim.VisualProgress(s);
                DrawStation(s.Def, s.X, s.Z, s.Dir, s.Status == StationStatus.Working, Workers ? s.Crew : 0, tint, beltFrame, s);
                if (s.Def.store > 0) { if (Cars) DrawStore(s); }
                else if (s.Def.Out >= 0) Show.Draw(s.Def, At(s.X, s.Z), s.Dir, p, sim.Arrival(s), s.Unit?.Design, s.Reserved?.Design, anim, tint, Cars);
                else if (s.Unit != null && Cars) DrawVehicle(s.Unit, At(s.X, s.Z) + Fwd(s.Dir) * (Mathf.SmoothStep(0, 1, (p - 0.3f) / 0.7f) * 4.6f), s.Dir * 90);
                if (Plan) stage.Draw(content.Marker(), At(s.X, s.Z), PlanColor?.Invoke(s) ?? new Color(1, 1, 1, 0.5f));
                if (Plan && Ports != null) { var c = Ports(s); if (s.Def.In >= 0) stage.Draw(content.Port(s.Dir, false), At(s.X, s.Z) - Fwd(s.Dir) * (FactorySim.IsDoor(s) ? 4 : 2.3f), c.input); if (s.Def.Out >= 0) stage.Draw(content.Port(s.Dir, true), At(s.X, s.Z) + Fwd(s.Dir) * 2.3f, c.output); }
            }
            DrawProps();
            if (Cars) foreach (var r in sim.Routes)
                foreach (var u in r.Units)
                {
                    var a = r.At(u.S - 1.3f); var b = r.At(u.S + 1.3f);
                    DrawVehicle(u, new Vector3((a.x + b.x) / 2, 0, (a.z + b.z) / 2), Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg);
                }
            if (selected != null) stage.Draw(content.Marker(), At(selected.X, selected.Z));
        }

        /// <summary>The track of a drawn route: every cell that no station covers.</summary>
        void DrawTrack(ProductionLine l)
        {
            var on = sim.StationsOf(l); for (int i = 0; i < l.Cells.Count; i++)
            {
                bool under = false; foreach (var s in on) if (Math.Abs(s.At - i) <= 1) under = true; if (under) continue; int d = l.Dir(i), kind = i > 0 && l.Dir(i - 1) != d ? 4 : d; var c = l.Cells[i];
                belts[c] = belts.TryGetValue(c, out int old) && old != kind ? 4 : kind; if (Plan) stage.Draw(content.Arrow(d), At(c.x, c.z), l == Chosen ? new Color(1, 0.72f, 0.2f, 0.9f) : default);
            }
        }

        /// <summary>A stretch of route about to be drawn.</summary>
        public void Preview(List<(int x, int z)> path, int leave, Color tint) { for (int i = 0; i < path.Count; i++) { int d = i + 1 < path.Count ? FactorySim.Heading(path[i], path[i + 1]) : leave >= 0 ? leave : i > 0 ? FactorySim.Heading(path[i - 1], path[i]) : 1; stage.Draw(content.Belt(d, 0), At(path[i].x, path[i].z), tint); stage.Draw(content.Arrow(d), At(path[i].x, path[i].z), new Color(tint.r, tint.g, tint.b, 0.9f)); } }

        /// <summary>Decoration gives way: anything touching a station, a conveyor or the placement ghost is not drawn.</summary>
        void DrawProps()
        {
            taken.Clear();
            void Block(float x, float z, float half) => taken.Add(new Rect(x - half, z - half, half * 2, half * 2));
            foreach (var s in sim.Stations) { var c = At(s.X, s.Z); Block(c.x, c.z, StationClear); }
            if (Doorways) foreach (var s in sim.Stations) if (FactorySim.IsDoor(s)) { var a = sim.ApronOf(s); var c = At(a.x, a.z); Block(c.x, c.z, 1.9f); }
            foreach (var b in belts.Keys) { var c = At(b.Item1, b.Item2); Block(c.x, c.z, 1.05f); }
            if (ghost.HasValue) { var c = At(ghost.Value.x, ghost.Value.z); Block(c.x, c.z, StationClear); }
            foreach (var s in sim.Stations)
            {
                var f = Fwd(s.Dir); var right = Fwd((s.Dir + 1) & 3); var c = At(s.X, s.Z);
                foreach (var n in s.Def.nearby) { var p = c + right * n.x + f * n.z; DrawProp(n.prop, p.x, p.z, n.turn + s.Dir); }
            }
            for (int i = 0, k = 0; i < Stock && k < sim.Depth - 1; k++) if (DrawProp(Piles[k % Piles.Length], 1.15f, k * 2 + 1.6f, 1)) i++;
            foreach (var n in Dressing) DrawProp(n.prop, n.x, n.z, n.turn);
            ghost = null;
        }

        /// <summary>Cars waiting on a storage track: three lanes, the longest waiting in front.</summary>
        void DrawStore(Station s)
        {
            var c = At(s.X, s.Z); var f = Fwd(s.Dir); var right = Fwd((s.Dir + 1) & 3); if (s.Unit != null) DrawVehicle(s.Unit, c, s.Dir * 90); for (int i = 0; i < s.Store.Count && i < 3; i++) if (i != 0 || s.Unit == null) DrawVehicle(s.Store[i], c + right * (i == 0 ? 0 : i == 1 ? 1.95f : -1.95f), s.Dir * 90);
        }

        bool DrawProp(string id, float x, float z, int turn)
        {
            var d = content.PropInfo(id); bool side = (turn & 1) == 1; float w = side ? d.d : d.w, l = side ? d.w : d.d;
            var area = new Rect(x - w / 2, z - l / 2, w, l);
            if (area.xMin < 0.1f || area.yMin < 0.1f || area.xMax > sim.Width * 2 - 0.05f || area.yMax > sim.Depth * 2 - 0.05f) return false;
            foreach (var t in taken) if (t.Overlaps(area)) return false;
            taken.Add(area);
            stage.Draw(content.Prop(id, turn), new Vector3(x, 0, z)); return true;
        }

        void DrawStation(StationDef d, int x, int z, int dir, bool working, int crew, Color tint, int beltFrame, Station s)
        {
            var p = At(x, z); var f = Fwd(dir);
            for (int i = -1; i <= 1; i++) stage.Draw(content.Belt(dir, beltFrame), p + f * (i * 2), tint);
            stage.Draw(content.Station(d, dir), p, tint);
            var right = Fwd((dir + 1) & 3);
            for (int i = 0; i < crew && i * 2 + 1 < d.crew.Length; i++)
            {
                float side = d.crew[i * 2], along = d.crew[i * 2 + 1];
                stage.Draw(content.Worker(dir * 90 + (side < 0 ? 90 : -90), working ? (int)(frame * 6 + i * 2 + x) & 3 : 0, s != null && IsFounder != null && IsFounder(s, i)), p + right * side + f * along, tint);
            }
        }
        float frame;

        /// <summary>A station about to be placed. Decoration clears out of its way.</summary>
        public void Ghost(StationDef d, int cx, int cz, int dir, Color tint)
        {
            ghost = (cx, cz); DrawStation(d, cx, cz, dir, false, 0, tint, 0, null); Show.Draw(d, At(cx, cz), dir, 0, 0, null, null, 0, tint);
        }

        void DrawVehicle(Unit u, Vector3 p, float heading) => stage.Draw(content.Vehicle(u.Design, u.State, heading, u.State < AssemblyState.Finished), p + Vector3.up * 0.10f);
    }
}
