using System;
using CarForge.Core;
using UnityEngine;
using Section = CarForge.Lab.LabContent.Section;

namespace CarForge.Lab
{
    /// <summary>
    /// Shows the work inside each station. Every position is a pure function of station progress, so pausing, speed and
    /// crew size need no special handling. Only cached sprites are moved; nothing here feeds back into the simulation.
    /// </summary>
    public class StationShow
    {
        readonly Stage stage; readonly LabContent content;
        Vector3 origin; Quaternion turn; float heading, anim; bool manual; Color tint; VehicleDefinition car; LabContent.Facts facts;
        public StationShow(LabContent content, Stage stage) { this.content = content; this.stage = stage; }

        // ------------------------------------------------------------ timing (fractions of the station cycle)

        const float BodyLift = 1.15f, BodySeated = 0.94f;
        const float StandX = -2.15f, StandZ = 1.15f, StandY = 0.75f, EngineHigh = 1.72f, HookRest = 2.32f, HookOver = 0.44f;
        const float WheelOut = 0.62f;
        const float TrimDone = 0.15f, PaintFrom = 0.20f, PaintTo = 0.90f;

        static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        static float Span(float p, float a, float b) => Mathf.Clamp01((p - a) / (b - a));
        static float Move(float p, float a, float b) => Ease(Span(p, a, b));

        static float BodyHeight(float p) => BodyLift * (1 - Mathf.Lerp(Span(p, 0.04f, BodySeated), Move(p, 0.04f, BodySeated), 0.5f));

        static Vector3 EngineAt(float p, LabContent.Facts f)
        {
            var bay = f.Engine + Vector3.up * 0.10f;
            float over = Move(p, 0.30f, 0.54f), y = p < 0.42f ? Mathf.Lerp(StandY, EngineHigh, Move(p, 0.10f, 0.30f)) : Mathf.Lerp(EngineHigh, bay.y, Move(p, 0.54f, 0.78f));
            return new Vector3(Mathf.Lerp(StandX, bay.x, over), y, Mathf.Lerp(StandZ, bay.z, over));
        }

        static Vector3 HookAt(float p, LabContent.Facts f)
        {
            var e = EngineAt(Mathf.Min(p, 0.78f), f) + Vector3.up * HookOver;
            if (p < 0.10f) e.y = Mathf.Lerp(HookRest, e.y, Move(p, 0, 0.09f));
            else if (p > 0.82f)
            {
                float back = Move(p, 0.91f, 1); e.y = Mathf.Lerp(e.y, HookRest, Move(p, 0.82f, 0.91f));
                e.x = Mathf.Lerp(e.x, StandX, back); e.z = Mathf.Lerp(e.z, StandZ, back);
            }
            return e;
        }

        static float WheelOffset(float p) => WheelOut * (1 - Move(p, 0.10f, 0.62f)) - 0.03f * Mathf.Sin(Span(p, 0.62f, 0.72f) * Mathf.PI); // small press home
        static float RunnerOffset(float p) => p < 0.80f ? WheelOffset(p) : WheelOut * Move(p, 0.80f, 0.96f);

        static float PaintLevel(float p, LabContent.Facts f) => Mathf.Lerp(-0.1f, f.Top + 0.2f, Span(p, PaintFrom, PaintTo));
        static Vector3 GunAt(float p, LabContent.Facts f)
        {
            float y = Mathf.Clamp(PaintLevel(p, f), 0.35f, 1.55f);
            if (p < PaintFrom) y = Mathf.Lerp(1.0f, 0.35f, Move(p, TrimDone, PaintFrom)); else if (p > PaintTo) y = Mathf.Lerp(1.55f, 1.0f, Move(p, PaintTo, 1));
            return new Vector3(1.50f, y, -1.9f * Mathf.Cos(Span(p, PaintFrom, PaintTo) * Mathf.PI * 6));
        }

        static readonly Vector3[] RobotBase = { new Vector3(2.15f, 0, 1.05f), new Vector3(-2.15f, 0, 0.75f) };
        static readonly Vector3 TorchTip = new Vector3(-1.55f, 0.64f, 0);
        const float Seam = 0.075f;
        static bool Welds(float mid) => mid > 0.08f && mid < 0.50f || mid > 0.74f && mid < 0.95f;
        /// <summary>Arm angle and whether the arc is lit: each seam is a short swing followed by a weld.</summary>
        static float Torch(float p, int arm, out bool arc)
        {
            float t = p / Seam + arm * 0.45f; int k = Mathf.FloorToInt(t); float u = t - k;
            float Angle(int n) => Welds((n + 0.5f - arm * 0.45f) * Seam) ? ((n * 3 + arm * 2) % 5 - 2) * 11f : 0;
            arc = Welds((k + 0.5f - arm * 0.45f) * Seam) && u > 0.38f && u < 0.94f;
            return Mathf.Round(Mathf.Lerp(Angle(k - 1), Angle(k), Ease(u / 0.35f)) / 5.5f) * 5.5f;
        }

        // ------------------------------------------------------------ machinery

        /// <summary>Emits every moving machine part: id, position relative to the station, yaw. Also used for thumbnails.</summary>
        public static void Rigs(string station, float p, float arrive, LabContent.Facts f, Action<string, Vector3, float> emit)
        {
            void Cable(float x, float z, float from, float to)
            {
                for (float y = to - LabContent.CableStep; y > from - LabContent.CableStep; y -= LabContent.CableStep) emit("cable", new Vector3(x, Mathf.Max(y, from), z), 0);
            }
            switch (station)
            {
                case "prep":
                    for (int i = 0; i < 2; i++) emit("robot", RobotBase[i], Torch(p, i, out _) + i * 180);
                    break;
                case "body":
                {
                    float h = 0.10f + (p < BodySeated ? BodyHeight(p) : BodyLift * Move(p, BodySeated, 1));
                    emit("spreader", new Vector3(0, h, 0), 0);
                    Cable(0, 0.35f, h + 2.14f, 3.66f); Cable(0, -0.35f, h + 2.14f, 3.66f);
                    break;
                }
                case "power":
                {
                    var h = HookAt(p, f);
                    emit("hook", h, 0); emit("trolley", new Vector3(h.x, 0, StandZ), 0); Cable(h.x, h.z, h.y + 0.28f, 2.68f); // the crosshead covers bays ahead of or behind the rail
                    break;
                }
                case "wheel":
                {
                    float near = p > 0.92f ? 1 - Move(p, 0.92f, 1) : p > 0 ? 1 : arrive, x = 0.90f + RunnerOffset(p);
                    foreach (float z in new[] { Mathf.Lerp(1.4f, f.Front, near), Mathf.Lerp(-1.4f, f.Rear, near) }) { emit("runner", new Vector3(x, 0, z), 0); emit("runner", new Vector3(-x, 0, z), 180); }
                    break;
                }
                case "finish":
                {
                    var g = GunAt(p, f);
                    emit("mast", new Vector3(g.x, 0, g.z), 0); emit("gun", g, 0); emit("mast", new Vector3(-g.x, 0, g.z), 180); emit("gun", new Vector3(-g.x, g.y, g.z), 180);
                    break;
                }
            }
        }

        void DrawRig(string id, Vector3 at, float yaw)
        {
            var look = new Look { Tint = tint }; var w = World(at);
            if (id == "cable") { stage.Draw(content.Cable(), w, look); return; }
            if (at.y < 0.001f) { stage.Draw(content.Rig(id, heading + yaw, Layers.Both), w, look); return; }
            stage.Draw(content.Rig(id, heading + yaw, Layers.Solid), w, look);
            stage.Draw(content.Rig(id, heading + yaw, Layers.Shadow), Grounded(at, 0), look);
        }

        Vector3 World(Vector3 local) => origin + turn * local;
        /// <summary>Where the shadow of something raised by 'local' falls, for a shadow drawn at rest height.</summary>
        Vector3 Grounded(Vector3 local, float rest)
        {
            var w = turn * new Vector3(local.x, 0, local.z); var l = SpriteForge.LightDir(content.View, content.Style); float k = local.y / -l.y;
            return origin + w + new Vector3(l.x * k, rest, l.z * k);
        }

        // ------------------------------------------------------------ vehicles under construction

        const float Bed = 0.10f; // carrier height above the floor

        void Whole(AssemblyState s, Look look = default) => stage.Draw(content.Vehicle(car, s, heading, true), World(Vector3.up * Bed), look);
        void Part(AssemblyState s, Section part, Vector3 offset, Look look = default, bool primed = false)
        {
            stage.Draw(content.VehiclePart(car, s, heading, part, Layers.Solid, primed), World(offset + Vector3.up * Bed), look);
            stage.Draw(content.VehiclePart(car, s, heading, part, Layers.Shadow, primed), Grounded(offset, Bed), look);
        }

        /// <summary>
        /// Draws machinery, parts being fitted and the vehicle itself. 'arrive' is how far the next vehicle has rolled in:
        /// its body, engine or wheels are made ready meanwhile.
        /// </summary>
        public void Draw(StationDef d, Vector3 at, int dir, float p, float arrive, VehicleDefinition inside, VehicleDefinition next, float anim, Color tint, bool cars = true)
        {
            origin = at; heading = dir * 90; turn = Quaternion.Euler(0, heading, 0); this.anim = anim; this.tint = tint;
            car = inside ?? next; facts = content.FactsOf(car); if (inside == null) p = 0;
            manual = d.work.Length > 0; string op = d.id; bool later = false;
            if (manual)
            {   // hand-work stations do several operations in turn; the tools of the others hang ready
                int k = CompanySim.OpIndex(d, p, out float part); if (inside == null) part = 0;
                for (int i = 0; i < d.work.Length; i++) Rigs(d.work[i], i == k ? part : 0, i == 0 ? arrive : 0, facts, DrawRig);
                op = d.work[k]; later = k > 0; if (p < 1) p = Mathf.Min(part, 0.999f);
            }
            else Rigs(op, p, arrive, facts, DrawRig);
            if (car == null || !cars) return;
            bool here = inside != null, busy = here && p < 1; var ready = here ? later && p < 0.08f ? Look.In(p / 0.08f) : default : Look.In(arrive / 0.6f);
            if (here && p >= 1) { if (d.Out >= 0) stage.Draw(content.Vehicle(car, (AssemblyState)d.Out, heading, d.Out < (int)AssemblyState.Finished), World(Vector3.up * Bed)); return; }
            switch (op)
            {
                case "prep": if (busy) Prep(p); break;
                case "body":
                    if (p >= BodySeated) { Whole(AssemblyState.Body); break; }
                    if (busy) Whole(AssemblyState.Chassis);
                    Part(AssemblyState.Body, Section.Body, Vector3.up * BodyHeight(p), ready);
                    break;
                case "power":
                    if (p >= 0.78f) { Whole(AssemblyState.Powertrain); break; }
                    if (busy) Whole(AssemblyState.Body);
                    Part(AssemblyState.Powertrain, Section.Engine, EngineAt(p, facts) - facts.Engine - Vector3.up * Bed, ready);
                    break;
                case "wheel":
                    if (p >= 0.72f) { Whole(AssemblyState.Wheels); break; }
                    if (busy) Whole(AssemblyState.Powertrain);
                    Part(AssemblyState.Wheels, Section.WheelsRight, Vector3.right * WheelOffset(p), ready); Part(AssemblyState.Wheels, Section.WheelsLeft, Vector3.left * WheelOffset(p), ready);
                    break;
                case "finish": if (busy) Finish(p); break;
                case "inspect": if (busy) stage.Draw(content.Vehicle(car, AssemblyState.Finished, heading), World(Vector3.up * Bed)); break;
                default: if (busy) Whole((AssemblyState)d.In); break;
            }
        }

        void Prep(float p)
        {
            float jack = Move(p, 0.52f, 0.70f);
            if (jack >= 1) Whole(AssemblyState.Chassis);
            else
            {
                Whole(AssemblyState.Rails, p < 0.05f ? Look.In(p / 0.05f) : default);
                if (p > 0.52f) Part(AssemblyState.Chassis, Section.RunningGear, Vector3.down * (0.24f * (1 - jack)), Look.In(Span(p, 0.52f, 0.60f)));
            }
            for (int i = 0; i < 2; i++)
            {
                float yaw = Torch(p, i, out bool arc) + i * 180;
                if (!arc) continue;
                var tip = RobotBase[i] + Quaternion.Euler(0, yaw, 0) * TorchTip; int f = (int)(anim * 14) + i * 3;
                stage.Draw(content.Sparks(f % LabContent.SparkFrames), World(tip));
                stage.Glow(World(tip + Vector3.up * 0.12f), 1.9f, (manual ? new Color(3.6f, 1.9f, 0.7f) : new Color(1.9f, 3.1f, 5.2f)) * (0.8f + 0.2f * Mathf.Sin(anim * 11 + i * 2)));
            }
        }

        void Finish(float p)
        {
            var bed = World(Vector3.up * Bed); var st = stage;
            st.Draw(content.Carrier(heading), bed, p > PaintTo ? Look.Out(Span(p, PaintTo + 0.02f, 0.98f)) : default);
            if (p < TrimDone)
            {   // glass and hood dissolve in while grille, lamps and bumpers slide on
                float t = Span(p, 0.02f, TrimDone - 0.02f); var off = Vector3.forward * (0.55f * (1 - Ease(t)));
                st.Draw(content.VehiclePart(car, AssemblyState.Wheels, heading, Section.All, Layers.Both), bed, Look.Out(t));
                st.Draw(content.VehiclePart(car, AssemblyState.Finished, heading, Section.WithoutTrim, Layers.Both, true), bed, Look.In(t));
                Part(AssemblyState.Finished, Section.TrimFront, off, Look.In(t * 3), true); Part(AssemblyState.Finished, Section.TrimRear, -off, Look.In(t * 3), true);
                return;
            }
            var painted = content.Vehicle(car, AssemblyState.Finished, heading);
            if (p >= PaintTo) { st.Draw(painted, bed); return; }
            // Same geometry in primer and in colour: only painted surfaces differ, so everything else stays untouched.
            float level = PaintLevel(p, facts);
            st.Draw(painted, bed, Look.Cut(level, true));
            st.Draw(content.VehiclePart(car, AssemblyState.Finished, heading, Section.All, Layers.Both, true), bed, Look.Cut(level, false));
            if (p < PaintFrom || manual) return; // brushes, not spray guns
            var g = GunAt(p, facts); int m = (int)(anim * 12) % LabContent.MistFrames; var c = Palette.Hex(content.Catalog.Paint(car.paint).hex); c = Color.Lerp(c, Color.white, 0.12f); c.a = 1;
            var spray = Look.Out(0.12f).With(c);
            st.Draw(content.Mist(heading, m), World(g), spray); st.Draw(content.Mist(heading + 180, m), World(new Vector3(-g.x, g.y, g.z)), spray);
        }
    }
}
