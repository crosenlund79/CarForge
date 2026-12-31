using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// The departments behind the works. Each has work to do that follows from the size of the company, and people who can
    /// do so much of it. How far the two match decides how strong the department's one effect is.
    /// </summary>
    public partial class CompanySim
    {
        public OfficeDef Office => Data.offices[S.office]; public int Desks => Office.desks;
        public DeptDef Dept(string id) { foreach (var d in Data.departments) if (d.id == id) return d; return null; }
        public static bool InOffice(Worker w) => w.engineer || w.role != "";
        public static string RoleOf(Worker w) => w.engineer ? "engineer" : w.role;
        public List<Worker> StaffOf(string dept) => S.workers.FindAll(w => !w.founder && RoleOf(w) == dept);
        public int OfficeStaff { get { int n = 0; foreach (var w in S.workers) if (InOffice(w)) n++; return n; } }

        /// <summary>Work waiting for a department, in people of average skill.</summary>
        public float Load(string dept)
        {
            int agencies = 0, sold = 0, built = 0; foreach (var o in S.outlets) if (o.maker == 0 && !o.home) agencies++; if (S.books.Count > 1) { sold = S.books[S.books.Count - 2].sold; built = S.books[S.books.Count - 2].built; }
            switch (dept)
            {
                case "admin": return Math.Max(0, (S.workers.Count - 6) / 14f + agencies * 0.12f);
                case "buyer": return 0.4f + built / 35f;
                case "planner": return 0.4f + Math.Max(0, Line.Stations.Count - 2) / 11f;
                case "sales": return 0.4f + sold / 35f + agencies * 0.2f;
                default: return (S.project != "" ? 1.5f : 0) + (Developing != null ? 1.5f : 0) + S.inquiries.Count * 0.6f + (Own.Exists(m => m.status == ModelStatus.Developing) ? 1 : 0);
            }
        }
        public float Capacity(string dept) { float c = dept == "admin" && FounderInOffice ? 0.8f : 0; foreach (var w in StaffOf(dept)) c += 0.6f + 0.6f * w.skill; return c; }
        /// <summary>Share of its work a department gets done, 0 to 1.</summary>
        public float Cover(string dept) { float l = Load(dept), c = Capacity(dept); return l <= 0 ? dept == "admin" ? 1 : c > 0 ? 1 : 0 : Math.Min(1, c / l); }

        public float BuyerDiscount => 0.08f * Cover("buyer"); public float PlannerSpeed => 1 + 0.08f * Cover("planner"); public float PlannerSetup => 1 - 0.25f * Cover("planner"); public float SalesPull => 1 + 0.16f * Cover("sales");
        public int DeliveryDays => Math.Max(1, Home.delivery - (Cover("buyer") > 0.6f ? 1 : 0));
        /// <summary>Money lost each month to unpaid invoices and forgotten orders, as a share of sales.</summary>
        public float PaperLoss => 0.03f * (1 - Cover("admin"));

        /// <summary>What a department does for the company at this moment, in words.</summary>
        public string EffectText(string dept)
        {
            switch (dept)
            {
                case "admin": return PaperLoss < 0.001f ? "All invoices are paid on time" : $"{PaperLoss:P1} of sales is lost to unpaid invoices and mislaid orders";
                case "buyer": return Capacity(dept) <= 0 ? "Nobody bargains with the suppliers" : $"Parts cost {BuyerDiscount:P1} less" + (DeliveryDays < Home.delivery ? " and arrive a day sooner" : "");
                case "planner": return Capacity(dept) <= 0 ? "The foremen plan from day to day" : $"All stations work {PlannerSpeed - 1:P1} faster, retooling takes {1 - PlannerSetup:P0} less";
                case "sales": return Capacity(dept) <= 0 ? "Buyers have to find their own way here" : $"Buyers choose this company's cars {SalesPull - 1:P1} more often";
                default: return $"Design goes at {DesignSpeed:0.0} and research at {ResearchSpeed:0.0} days of work a day" + (Developing != null ? $", the new engine at {EngineSpeed:0.0}" : "");
            }
        }

        public double OfficeCost(int level) => Math.Round(Data.offices[level].cost * priceNow / 10) * 10;
        public string ExpandOffice()
        {
            int n = S.office + 1; if (n >= Data.offices.Length) return "There is no larger office"; if (n > S.hall + 1) return $"The {Hall.name.ToLowerInvariant()} has no room for it. Larger premises come first";
            double cost = OfficeCost(n); if (S.cash < cost) return $"{Data.offices[n].name}: ${cost:N0}"; S.cash -= cost; Book.cashPremises -= cost; S.premises += cost; S.office = n; return null;
        }

        public string HireStaff(Worker w)
        {
            if (OfficeStaff >= Desks) return S.office + 1 < Data.offices.Length ? $"All {Desks} desks are taken. A larger office has more" : $"All {Desks} desks are taken"; if (!S.engineers.Remove(w)) return "No longer available";
            w.id = S.nextId++; w.hired = S.day; S.workers.Add(w); RefreshCrew(); return null;
        }
        /// <summary>People looking for a post in the offices this month.</summary>
        void RefreshCandidates()
        {
            S.engineers.Clear();
            foreach (var d in Data.departments)
            {
                int n = d.id == "engineer" ? S.office >= 3 ? 3 : 2 : S.office >= 2 ? 2 : 1; for (int i = 0; i < n; i++)
                {
                    string name; int guard = 0; do name = Data.people[Rnd(Data.people.Length)]; while (++guard < 40 && (S.workers.Exists(w => w.name == name) || S.engineers.Exists(w => w.name == name) || S.applicants.Exists(w => w.name == name))); float skill = Clamp(0.4f + Home.skill + 0.5f * Rnd(), 0.2f, 0.95f);
                    S.engineers.Add(new Worker { name = name, skill = skill, engineer = d.id == "engineer", role = d.id == "engineer" ? "" : d.id, wage = (int)Math.Round((d.wage + skill * 48 + Rnd() * 8) * Home.wages / 2) * 2 });
                }
            }
        }
    }
}
