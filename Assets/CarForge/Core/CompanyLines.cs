using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>Production lines of the company: which model each builds, and the retooling needed to change it.</summary>
    public partial class CompanySim
    {
        // Days one person needs to change a shop's jigs, patterns and gauges for a different part. A different quality of the same part needs a quarter.
        static readonly float[] SlotDays = { 4.0f, 1.5f, 3.5f, 1.2f, 2.5f, 0.6f, 0.4f, 0.4f, 1.2f }; const float FitDays = 0.6f, PaintDays = 0.6f, SetupPrice = 16;

        public class RetoolStep { public Station Station; public float Days, Cost; public List<string> Changes = new List<string>(); }
        public class RetoolPlan { public List<RetoolStep> Steps = new List<RetoolStep>(); public float Days, Wages; public int Cost, Cars; public bool Unstaffed; }

        /// <summary>What differs between two models in the work a station does, in days for one person.</summary>
        float SetupDays(StationDef d, CarModel a, CarModel b, List<string> changes)
        {
            if (a == null || b == null || a.id == b.id) return 0; float days = 0; void Add(float w, string name) { days += w; if (w > 0) changes?.Add(name); }
            foreach (var name in d.work)
            {
                int op = Array.IndexOf(Ops, name);
                foreach (var s in OpSlots[op]) { int i = (int)s, g = GradeGroup(s); Add(a.design.modules[i] != b.design.modules[i] ? SlotDays[i] : a.grades[g] != b.grades[g] ? SlotDays[i] * 0.25f : 0, SlotName(s)); }
                for (int i = 0; i < FitKinds.Length; i++) if (FitOp[i] == op) Add(Fitting(a.design, i) != Fitting(b.design, i) ? FitDays : 0, FitKinds[i]);
                if (name == "finish") Add(a.design.paint != b.design.paint || a.design.paint2 != b.design.paint2 ? PaintDays : 0, "paint");
            }
            return days * d.setup * MethodSetup;
        }
        public static string SlotName(Slot s) => s == Slot.Chassis ? "frame" : s == Slot.Front ? "bonnet" : s == Slot.Cabin ? "coachwork" : s == Slot.Rear ? "rear" : s == Slot.Engine ? "engine" : s == Slot.Grille ? "radiator" : s == Slot.Lamps ? "lamps" : s == Slot.Bumper ? "front bar" : "wheels";
        static float SetupRate(int crew) => crew == 0 ? 0 : 1 + 0.5f * (crew - 1);

        /// <summary>Time, cost and wages of setting a line up for another model.</summary>
        public RetoolPlan PlanRetooling(ProductionLine line, CarModel m)
        {
            var p = new RetoolPlan { Cars = Line.CarsOn(line) };
            foreach (var s in Line.StationsOf(line))
            {
                var step = new RetoolStep { Station = s }; float work = SetupDays(s.Def, Model(s.Tool), m, step.Changes); if (work < 0.05f) continue; if (s.Crew == 0) p.Unstaffed = true;
                step.Days = work / Math.Max(1, SetupRate(s.Crew)); step.Cost = work * SetupPrice; p.Cost += (int)Math.Round(step.Cost); p.Days = Math.Max(p.Days, step.Days); p.Steps.Add(step);
            }
            foreach (var s in Line.StationsOf(line)) foreach (var w in CrewOf(s)) p.Wages += w.wage * p.Days / MonthDays; return p;
        }

        /// <summary>Gives a line another model. Cars already on it are finished first; then the affected stations are set up anew.</summary>
        public string AssignModel(ProductionLine line, CarModel m)
        {
            if (m.status == ModelStatus.Developing) return $"The {m.name} is still being developed"; if (m.status == ModelStatus.Retired) return $"The {m.name} has been withdrawn"; if (line.Retooling) return $"{line.Name} is being retooled. Wait until that is done";
            if (line.Next != 0) CancelChange(line); if (line.Model == m.id) return null; var plan = PlanRetooling(line, m);
            if (plan.Steps.Count == 0) { line.Model = m.id; foreach (var s in Line.StationsOf(line)) s.Tool = m.id; Line.Recheck(); return null; }
            if (S.cash < plan.Cost) return $"Retooling costs ${plan.Cost:N0}"; Pay(plan.Cost); line.Next = m.id; line.NextCost = plan.Cost; if (plan.Cars == 0) BeginRetooling(line); Line.Recheck(); return null;
        }
        void Pay(double cost) { S.cash -= cost; Book.cashRetooling -= cost; }

        /// <summary>Calls off a change that has not begun; the money is returned.</summary>
        public void CancelChange(ProductionLine line) { if (line.Next == 0) return; Pay(-line.NextCost); line.Next = 0; line.NextCost = 0; Line.Recheck(); }

        void BeginRetooling(ProductionLine line)
        {
            var m = Model(line.Next); line.Model = m.id; line.Next = 0; line.NextCost = 0;
            foreach (var s in Line.StationsOf(line)) { float d = SetupDays(s.Def, Model(s.Tool), m, null); if (d < 0.05f) s.Tool = m.id; else { s.Setup = s.SetupTotal = d; line.Retooling = true; } }
        }

        /// <summary>A station that joins a line is set up for its model. New equipment is delivered ready; used equipment may need work.</summary>
        void FitOut(Station s)
        {
            if (s.Line == null || !NeedsCrew(s.Def)) return; var m = Model(s.Line.Model); if (m == null || s.Tool == m.id) return; float d = SetupDays(s.Def, Model(s.Tool), m, null);
            if (d < 0.05f) { s.Tool = m.id; s.Setup = 0; return; } Pay(Math.Round(d * SetupPrice)); s.Setup = s.SetupTotal = d; s.Line.Retooling = true;
        }

        void TickLines()
        {
            float step = 1f / Data.ticksPerDay;
            foreach (var l in Line.Lines)
            {
                if (l.Next != 0 && Line.CarsOn(l) == 0) BeginRetooling(l); if (!l.Retooling) continue; bool left = false; l.DownMonth += step;
                foreach (var s in Line.Stations) if (s.Line == l && s.Setup > 0) { s.Setup -= step * SetupRate(s.Crew); if (s.Setup > 0) left = true; else { s.Setup = 0; s.Tool = l.Model; } }
                if (left) continue; l.Retooling = false; var m = Model(l.Model); if (m != null) Send("tools", "", "The foreman", $"{l.Name} is ready for the {m.name}", $"The jigs are changed and the gauges checked. {l.Name} can start the first {m.name} as soon as its parts are in the stores.", "Factory", false, false, l);
            }
        }

        public bool Builds(CarModel m) { foreach (var l in Line.Lines) if (l.Model == m.id || l.Next == m.id) return true; return false; }

        // ================================================================ building commands

        /// <summary>Lays a drawn route and puts stations it crosses into service.</summary>
        public ProductionLine DrawRoute(ProductionLine extend, List<(int x, int z)> path, Station door) { var l = Line.Draw(extend, path, door); if (extend == null) l.Pace = S.pace; Changed(l); return l; }
        void Changed(ProductionLine l)
        {
            if (l != null && Line.Lines.Contains(l)) { if (l.Model == 0) { var free = Own.Find(m => m.status == ModelStatus.Ready && !Builds(m)) ?? Own.Find(m => m.status == ModelStatus.Ready); if (free != null) l.Model = free.id; } foreach (var s in Line.StationsOf(l)) FitOut(s); }
            RefreshCrew(); Line.Recheck();
        }
        public void EraseRoute(ProductionLine line, int cell) { if (line.Next != 0) CancelChange(line); Line.Erase(line, cell); RefreshCrew(); Line.Recheck(); }
        public string MoveStation(Station s, int x, int z) { if (!Line.Snap(s.Def, x, z, s, out var l, out int at, out var why)) return why; Line.MoveOn(s, l, at); Changed(l); return null; }
        public void PauseLine(ProductionLine l, bool on) { l.Paused = on; Line.Recheck(); }

        /// <summary>The rented garage: one route from the left wall to the doorway on the right, with a used craft bay.</summary>
        void StarterLine()
        {
            int z = 2; var door = Line.PlaceDoor(StationDef("dispatch"), Line.Width - 1, z); var path = new List<(int x, int z)>(); for (int x = 1; x < Line.Width; x++) path.Add((x, z));
            var l = Line.Draw(null, path, door); var bay = Line.PlaceOn(StationDef("craft"), l, 3); S.workers[0].station = bay.Id;
        }

        // ================================================================ companies saved by M001

        /// <summary>
        /// M001 factories had stations anywhere and free doors, which cannot be turned into drawn routes. The company keeps
        /// everything else; its stations are taken back at full book value and cars in work return to the stores as parts.
        /// </summary>
        void Upgrade()
        {
            S.version = 2; S.home = "detroit"; Localise(); Line.Load(S.line, StationDef); double back = 0; foreach (var s in Line.Stations) { back += s.Value; if (s.Unit != null) Dismantle(s.Unit); } foreach (var r in Line.Routes) foreach (var u in r.Units) Dismantle(u);
            foreach (var w in S.workers) w.station = 0; Line.Load(new LineSave { width = Hall.width, depth = Hall.depth, nextId = Math.Max(1, S.line.nextId) }, StationDef); StarterLine(); S.cash += back; Book.cashEquipment += back; Line.Running = true;
            foreach (var t in Data.techs) foreach (var p in t.parts) if (!t.later && Old(p) && !S.techs.Contains(t.id)) S.techs.Add(t.id);
            OpenMarkets(); foreach (var m in S.models) m.Rated = false; for (int i = 0; i < Data.rivals.Length; i++) if (i < S.rivals.Count) SettleRival(i); else StartRival(i); Know(S.home, 0, S.awareness - Market(S.home).aware[0]);
            foreach (var m in Own) if (m.status == ModelStatus.Ready) { Line.Lines[0].Model = m.id; Line.Stations.ForEach(s => s.Tool = m.id); if (m.build) break; }
            RefreshApplicants(); RefreshCrew(); Line.Recheck();
            Send("welcome", "", S.founder, "The works must be laid out anew", $"This company comes from an earlier version of CarForge. Cars, people, money and reputation are as they were. The old floor plan could not be carried over, so every station was taken back at its full value (${back:N0}). A craft bay stands ready; draw new routes in factory planning. The old file is kept beside this one.", "Factory", true, true);
        }
        static bool Old(string part) => part.Length > 3 && part.Substring(2, 2) == "08"; // parts that M001 offered without research
    }
}
