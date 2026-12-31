using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    public enum PartAccess { Available, NeedsResearch, LaterEra }

    /// <summary>The drawing office: what the company knows, what it is working on and who does the work.</summary>
    public partial class CompanySim
    {
        public int Engineers { get { int n = 0; foreach (var w in S.workers) if (w.engineer) n++; return n; } }

        public TechDef Tech(string id) { foreach (var t in Data.techs) if (t.id == id) return t; return null; }
        public bool Knows(string tech) => S.techs.Contains(tech);
        /// <summary>The research that unlocks a part, or null when it was always on offer.</summary>
        public TechDef TechFor(string part) => partTech.TryGetValue(part, out var t) ? t : null;
        public bool PaintKnown(string paint) { var p = Catalog.Paint(paint); return p.tech == "" || Knows(p.tech); }
        /// <summary>What a project brings, in a few words.</summary>
        public string Yields(TechDef t)
        {
            var l = new List<string>(); foreach (var p in t.parts) l.Add(PartName(p)); foreach (var s in t.stations) l.Add(StationDef(s).name); if (t.paints) { int n = 0; foreach (var p in Catalog.Data.paints) if (p.tech == t.id) n++; l.Add($"{n} colours"); }
            return string.Join(", ", l);
        }
        public PartAccess Access(string part) { var t = TechFor(part); return t == null || Knows(t.id) ? PartAccess.Available : t.later ? PartAccess.LaterEra : PartAccess.NeedsResearch; }
        /// <summary>Parts of a drawing the company cannot make yet.</summary>
        public List<string> Locked(VehicleDefinition v) { var l = new List<string>(); foreach (var id in v.modules) if ((v.engine == 0 || id != v.modules[(int)Slot.Engine]) && Access(id) != PartAccess.Available) l.Add(id); for (int i = 0; i < FitKinds.Length; i++) { var f = Fitting(v, i); if (Access(f) != PartAccess.Available) l.Add(f); } return l; }

        /// <summary>Days of research done per day.</summary>
        public float ResearchSpeed { get { float v = S.founderResearch && Founder.station == 0 ? 1 : 0; foreach (var w in S.workers) if (w.engineer) v += (0.5f + 0.5f * w.skill) * (Developing != null ? 0.6f : 1); return v; } }
        public float DoneDays(TechDef t) { foreach (var p in S.progress) if (p.id == t.id) return p.days; return 0; }

        /// <summary>Null when the work can begin, otherwise what stands in the way.</summary>
        public string ResearchProblem(TechDef t)
        {
            if (Knows(t.id)) return "Already known"; if (t.later) return $"Belongs to a later era, about {t.year}"; if (Year < t.year) return $"Not before {t.year}";
            foreach (var n in t.needs) if (!Knows(n)) return $"First: {Tech(n).name}"; return null;
        }
        public string StartResearch(TechDef t) { var p = ResearchProblem(t); if (p != null) return p; S.project = t.id; return null; }
        public void StopResearch() => S.project = "";
        public void FounderTo(bool research) { Assign(Founder, null); S.founderResearch = research; }

        /// <summary>Work is paid for as it is done, so a project can be put aside without losing anything.</summary>
        void ResearchDay()
        {
            var t = Tech(S.project); float speed = ResearchSpeed; if (t == null || speed <= 0) return; var p = S.progress.Find(x => x.id == t.id); if (p == null) S.progress.Add(p = new TechProgress { id = t.id });
            float d = Math.Min(speed, t.days - p.days); double cost = (double)t.cost * d / t.days; if (S.cash < cost) return; S.cash -= cost; Book.cashResearch -= cost; p.days += d; if (p.days < t.days - 0.001f) return;
            S.techs.Add(t.id); S.progress.Remove(p); S.project = ""; RefreshCrew(); string got = Yields(t).ToLowerInvariant(), use = t.parts.Length > 0 || t.paints ? $"New in the catalogue: {got}. A new model is needed to use it." : t.stations.Length > 0 ? $"New equipment for the factory: {got}." : "It takes effect in the works from today."; string page = t.parts.Length > 0 || t.paints ? "Design" : t.stations.Length > 0 ? "Factory" : "Research";
            Send("research", "", "The drawing office", $"{t.name}: finished", $"{t.benefit}. {use}", page, false, true); if (t.parts.Length > 0 && S.day - S.lastMajorNews > 40) Publish("company", $"{S.company} at the drawing board", $"The firm is said to have mastered something new: {t.name.ToLowerInvariant()}. {t.tip}.", null, false);
        }

        // ---------------------------------------------------------------- manufacturing methods

        float Method(Func<TechDef, float> f) { float v = 1; foreach (var t in Data.techs) if (Knows(t.id)) v *= f(t); return v; }
        public float MethodFaults => Method(t => t.faults); public float MethodSetup => Method(t => t.setup) * PlannerSetup;
        /// <summary>Speed gained at a station from improved equipment, averaged over its operations.</summary>
        public float MethodSpeed(StationDef d) { if (d.work.Length == 0) return 1; float time = 0, all = 0; for (int i = 0; i < d.work.Length; i++) { string op = d.work[i]; all += d.workSeconds[i]; time += d.workSeconds[i] / Method(t => Array.IndexOf(t.ops, op) >= 0 ? t.speed : 1); } return all / time; }
    }
}
