using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>Families of models: variants, generations, what they share with each other, and the memory of what is no longer built.</summary>
    public partial class CompanySim
    {
        /// <summary>Share of a design that is new to the company, 0 to 1, measured by the work its jigs and patterns take. 'like' is the model it has most in common with.</summary>
        public float NewShare(VehicleDefinition v, int[] grades, out CarModel like)
        {
            like = null; float best = 1; foreach (var m in S.models) { if (m.maker != 0) continue; float s = Difference(v, grades, m.design, m.grades); if (s < best) { best = s; like = m; } } return best;
        }
        float Difference(VehicleDefinition a, int[] ga, VehicleDefinition b, int[] gb)
        {
            float diff = 0, all = 0; for (int i = 0; i < Catalog.SlotCount; i++) { int g = GradeGroup((Slot)i); all += SlotDays[i]; diff += PartId(a, i) != PartId(b, i) ? SlotDays[i] : ga[g] != gb[g] ? SlotDays[i] * 0.2f : 0; }
            for (int i = 0; i < FitKinds.Length; i++) { all += FitDays; if (Fitting(a, i) != Fitting(b, i)) diff += FitDays; } return diff / all;
        }
        /// <summary>Cars that share most parts with earlier ones cost less to draw, to try out and to prepare.</summary>
        public int DevCost(VehicleDefinition v, int[] grades, int test) => (int)Math.Round(TestCost(test) * (0.30 + 0.70 * NewShare(v, grades, out _)) / 5) * 5;
        public float DevDays(VehicleDefinition v, int[] grades, int test) => Data.tests[test].days * (0.40f + 0.60f * NewShare(v, grades, out _));

        /// <summary>The first model of a family.</summary>
        public CarModel Root(CarModel m) { int guard = 0; while (m.parent != 0 && guard++ < 50 && Model(m.parent) is CarModel p) m = p; return m; }
        public List<CarModel> Family(CarModel m) { var root = Root(m); var l = S.models.FindAll(x => x.maker == m.maker && Root(x) == root); l.Sort((a, b) => a.id.CompareTo(b.id)); return l; }
        public CarModel Successor(CarModel m) => S.models.Find(x => x.parent == m.id && x.generation > m.generation);
        /// <summary>What a model is within its family, in words.</summary>
        public string Lineage(CarModel m) { var p = Model(m.parent); return p == null ? "Original design" : m.generation > p.generation ? $"Generation {m.generation}, follows the {p.name}" : $"Variant of the {p.name}"; }

        // ---------------------------------------------------------------- who leads the market

        /// <summary>Cars a maker sold last month in all regions.</summary>
        public int SoldLast(int maker) { int n = 0; foreach (var m in S.models) if (m.maker == maker) n += m.soldLast; return n; }
        void MonthlyLeader()
        {
            int best = 0; for (int i = 1; i <= S.rivals.Count; i++) if (!S.rivals[i - 1].closed && SoldLast(i) > SoldLast(best)) best = i; if (SoldLast(best) < 5) return; if (best == S.leader) { S.leadMonths = 0; return; } if (best != S.leadNext) { S.leadNext = best; S.leadMonths = 0; } if (++S.leadMonths < 3) return;
            string was = S.leader < 0 ? "" : S.leader == 0 ? S.company : Data.rivals[S.leader - 1].name, now = best == 0 ? S.company : Data.rivals[best - 1].name; bool first = S.leader < 0; S.leader = best; S.leadMonths = 0; CarModel car = null; foreach (var m in S.models) if (m.maker == best && (car == null || m.soldLast > car.soldLast)) car = m; if (first && best != 0) return;
            Publish("leader", $"{now} sells the most cars", $"For the third month running no maker has sold more. {(was == "" ? "" : $"{was} has lost its place at the top. ")}The {car.name} has done most of the work, with {car.soldLast} cars in a month.", car, best == 0 || S.leadNext == 0);
        }
        /// <summary>An anniversary or a farewell worth remembering.</summary>
        void Farewell(CarModel m) { m.ended = S.day; if (m.maker == 0 && m.sold >= 25) Publish("farewell", $"The last {m.name}", $"After {Math.Max(1, (S.day - m.launched) / 360)} year{((S.day - m.launched) / 360 > 1 ? "s" : "")} and {m.sold:N0} cars {S.company} has ended production of the {m.name}. {(m.record > 0.72f ? "Owners speak of it with affection." : m.record > 0.5f ? "It did its duty." : "Garages will not miss it.")}", m, m.sold >= 400 && S.day - S.lastMajorNews > 20); }
    }
}
