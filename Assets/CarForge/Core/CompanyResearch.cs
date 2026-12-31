using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    public enum PartAccess { Available, NeedsResearch, LaterEra }

    /// <summary>The drawing office: what the company knows, what it is working on and who does the work.</summary>
    public partial class CompanySim
    {
        static readonly int[] DrawingBoards = { 1, 2, 4, 6 }; // engineers that fit into each size of premises
        public int EngineerRoom => DrawingBoards[Math.Min(S.hall, DrawingBoards.Length - 1)];
        public int Engineers { get { int n = 0; foreach (var w in S.workers) if (w.engineer) n++; return n; } }

        public TechDef Tech(string id) { foreach (var t in Data.techs) if (t.id == id) return t; return null; }
        public bool Knows(string tech) => S.techs.Contains(tech);
        /// <summary>The research that unlocks a part, or null when it was always on offer.</summary>
        public TechDef TechFor(string part) { foreach (var t in Data.techs) if (Array.IndexOf(t.parts, part) >= 0) return t; return null; }
        public PartAccess Access(string part) { var t = TechFor(part); return t == null || Knows(t.id) ? PartAccess.Available : t.later ? PartAccess.LaterEra : PartAccess.NeedsResearch; }
        /// <summary>Parts of a drawing the company cannot make yet.</summary>
        public List<string> Locked(VehicleDefinition v) { var l = new List<string>(); foreach (var id in v.modules) if (Access(id) != PartAccess.Available) l.Add(id); for (int i = 0; i < FitKinds.Length; i++) { var f = Fitting(v, i); if (Access(f) != PartAccess.Available) l.Add(f); } return l; }

        /// <summary>Days of research done per day.</summary>
        public float ResearchSpeed { get { float v = S.founderResearch && Founder.station == 0 ? 1 : 0; foreach (var w in S.workers) if (w.engineer) v += 0.5f + 0.5f * w.skill; return v; } }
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
            S.techs.Add(t.id); S.progress.Remove(p); S.project = ""; RefreshCrew(); string use = t.parts.Length > 0 ? $"New in the catalogue: {string.Join(", ", Array.ConvertAll(t.parts, x => PartName(x).ToLowerInvariant()))}. A new model is needed to use it." : "It takes effect in the works from today.";
            Send("research", "", "The drawing office", $"{t.name}: finished", $"{t.benefit}. {use}", t.parts.Length > 0 ? "Design" : "Research", false, true); if (t.parts.Length > 0 && S.day - S.lastMajorNews > 40) Publish("company", $"{S.company} at the drawing board", $"The firm is said to have mastered something new: {t.name.ToLowerInvariant()}. {t.tip}.", null, false);
        }

        void RefreshEngineers()
        {
            S.engineers.Clear(); int n = Rnd() < 0.6f ? 2 : 1; for (int i = 0; i < n; i++)
            {
                string name; int guard = 0; do name = Data.people[Rnd(Data.people.Length)]; while (++guard < 40 && (S.workers.Exists(w => w.name == name) || S.engineers.Exists(w => w.name == name))); float skill = Clamp(0.4f + Home.skill + 0.5f * Rnd(), 0.2f, 0.95f);
                S.engineers.Add(new Worker { name = name, skill = skill, engineer = true, wage = (int)Math.Round((62 + skill * 48 + Rnd() * 8) * Home.wages / 2) * 2 });
            }
        }
        public string HireEngineer(Worker w) { if (Engineers >= EngineerRoom) return $"The {Hall.name.ToLowerInvariant()} has room for {EngineerRoom} drawing board{(EngineerRoom > 1 ? "s" : "")}. Larger premises have more"; if (!S.engineers.Remove(w)) return "No longer available"; w.id = S.nextId++; w.hired = S.day; S.workers.Add(w); return null; }

        // ---------------------------------------------------------------- manufacturing methods

        float Method(Func<TechDef, float> f) { float v = 1; foreach (var t in Data.techs) if (Knows(t.id)) v *= f(t); return v; }
        public float MethodFaults => Method(t => t.faults); public float MethodSetup => Method(t => t.setup);
        /// <summary>Speed gained at a station from improved equipment, averaged over its operations.</summary>
        public float MethodSpeed(StationDef d) { if (d.work.Length == 0) return 1; float time = 0, all = 0; for (int i = 0; i < d.work.Length; i++) { string op = d.work[i]; all += d.workSeconds[i]; time += d.workSeconds[i] / Method(t => Array.IndexOf(t.ops, op) >= 0 ? t.speed : 1); } return all / time; }
    }
}
