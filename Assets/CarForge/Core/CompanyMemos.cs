using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// Internal messages. Problems are looked for once a day; each is reported once, after it has lasted a little, and its
    /// memo is closed when it is over. Deliberate pauses, stock targets and unfinished building work are not problems.
    /// </summary>
    public partial class CompanySim
    {
        public event Action<Memo> Memoed; const int Cooldown = 12; // days before a problem that came back is worth another memo

        public int UnreadMemos { get { int n = 0; foreach (var m in S.memos) if (!m.read) n++; return n; } }
        public List<Memo> OpenProblems => S.memos.FindAll(m => m.ongoing && m.solved < 0);

        Memo Send(string kind, string key, string from, string subject, string body, string page, bool urgent, bool typed, ProductionLine line = null, Station station = null)
        {
            var m = new Memo { id = S.nextId++, day = S.day, kind = kind, key = key, from = from, subject = subject, body = body, page = page, urgent = urgent, typed = typed, ongoing = key != "", line = line?.Id ?? 0, station = station?.Id ?? 0 };
            S.memos.Add(m); while (S.memos.Count > 120) S.memos.RemoveAt(0); Memoed?.Invoke(m); return m;
        }

        readonly HashSet<string> found = new HashSet<string>();
        /// <summary>Reports a problem that has now lasted 'patience' days, unless it is already on somebody's desk.</summary>
        void Problem(string key, int patience, string kind, string from, string subject, string body, string page, bool urgent, bool typed = false, ProductionLine line = null, Station station = null)
        {
            found.Add(key); var w = S.watches.Find(x => x.key == key); if (w == null) S.watches.Add(w = new Watch { key = key, since = S.day }); else if (w.since < 0) w.since = S.day; w.seen = S.day;
            if (S.day - w.since < patience) return; var last = S.memos.FindLast(m => m.key == key); if (last != null && (last.solved < 0 || S.day - last.solved < Cooldown)) { last.solved = -1; return; }
            Send(kind, key, from, subject, body, page, urgent, typed, line, station);
        }

        void WatchDay()
        {
            found.Clear(); if (S.bankrupt) return; string foreman = Foreman();
            foreach (var l in Line.Lines)
            {
                var m = Model(l.Model); if (l.Paused || m != null && m.held) continue; string car = m == null ? "cars" : $"the {m.name}"; var seq = Line.StationsOf(l);
                if (!l.Sound) { if (l.Built > 0 || l.Started > 0) Problem($"route{l.Id}", 3, "route", foreman, $"{l.Name} is broken", $"{l.Name} cannot deliver cars any more. {l.Issues[0].Text}.", "Factory", true, false, l, l.Issues[0].Station); continue; }
                foreach (var s in seq)
                {
                    string name = s.Def.name.ToLowerInvariant(); if (s.Install > 0 || !NeedsCrew(s.Def)) continue; if (s.Crew == 0 && m != null) Problem($"crew{s.Id}", 3, "crew", foreman, $"Nobody works in the {name}", $"{l.Name} stands still at the {name}. " + (s.Setup > 0 ? "It has to be retooled, and there is nobody to do it." : "Send somebody over, or hire a new hand."), "People", true, false, l, s);
                    else if (s.Status == StationStatus.NoParts) { var need = Missing(s); if (need.Count > 0 && EngineOf(need[0]) is OwnEngine eng && eng.source != 1) Problem($"engines{l.Id}", 3, "parts", foreman, $"{l.Name} waits for engines", $"There is no {eng.Title} left in the stores. " + (ShopTrouble() is string bad ? bad + "." : $"The engine works cannot make more than {ShopCapacity(eng, out int slow):0} a month; the {StageNames[slow].ToLowerInvariant()} is the slowest."), "Engines", true, false, l, s); else if (need.Count > 0) Problem($"parts{l.Id}", OnOrder(need[0]) > 0 ? DeliveryDays + 3 : 2, "parts", "The storekeeper", $"{l.Name} is out of parts", $"The {name} waits for: {string.Join(", ", need.ConvertAll(k => PartName(k).ToLowerInvariant()))}. We cannot finish {car} without them." + (m != null && m.keepParts == 0 ? " Nothing is re-ordered automatically for this model." : S.cash < 300 ? " There was no money for the last order." : ""), "Supplies", true, false, l, s); }
                }
                if (m == null && Own.Exists(x => x.status == ModelStatus.Ready)) Problem($"model{l.Id}", 4, "route", foreman, $"{l.Name} has nothing to build", "The line is complete, but nobody has told us which car to build on it.", "Factory", false, false, l);
            }
            double due = WageBill + Rent + MachineCost + S.loan * LoanRate; int left = MonthDays - S.day % MonthDays;
            if (S.cash < 0) Problem("bank", 0, "money", "The bank", "Your account is overdrawn", $"We must remind you that the account of {S.company} is overdrawn. Unless it is put in order within {Overtime} days, we shall call in our claims and close it.", "Finance", true, true);
            else if (left <= 8 && S.cash < due) Problem("due", 0, "money", "The bookkeeper", "Wages and rent are not covered", $"${due:N0} is due at the end of the month and we have ${S.cash:N0}. Unless cars are sold in time we shall have to ask the bank.", "Finance", true, true);
            if (S.books.Count > 3 && S.books[S.books.Count - 2].Profit < -120 && S.books[S.books.Count - 3].Profit < -120 && S.books[S.books.Count - 4].Profit < -120) Problem("loss", 0, "money", "The bookkeeper", "Three months of losses", $"We have lost ${-(S.books[S.books.Count - 2].Profit + S.books[S.books.Count - 3].Profit + S.books[S.books.Count - 4].Profit):N0} in three months. Wages, rent and sales offices cost the same whether we sell or not.", "Finance", false, true);
            if (S.project != "" && ResearchSpeed <= 0) Problem("board", 5, "research", "The drawing office", "The drawing board is empty", $"Nobody is working on {Tech(S.project).name.ToLowerInvariant()}. You could do it yourself, or engage an engineer.", "Offices", false, true);
            foreach (var o in S.outlets) if (o.maker == 0 && !o.home && o.missedLast >= 2) Problem("full" + o.city, 0, "sales", $"The agent in {City(o.city).name}", "More buyers than I can serve", $"{o.missedLast} customers left last month because the agency cannot handle more than {Capacity(o)} cars a month. A larger one would pay.", "World", false, true);
            if (PaperLoss > 0.008f) Problem("admin", 6, "office", "The bookkeeper", "The paperwork is beyond me", $"Invoices lie unopened and orders go missing. It costs us about {PaperLoss:P1} of our sales. We need clerks in the office.", "Offices", false, true);
            foreach (var m in Own) { int n = 0; foreach (var t in S.faults) if (t.model == m.id && t.month > Month - 12) n += t.count - t.studied; if (m.sold >= 15 && n >= 8 && n > (m.soldLast * 12 + m.sold) * 0.03f && S.day - m.studied > 200 && InquiryOf(m) == null) Problem("faults" + m.id, 0, "quality", "The bookkeeper", $"Many repairs on the {m.name}", $"We have paid for {n} repairs on cars built during the last year and do not know why. An investigation costs ${InquiryCost(m):N0}.", "Quality", false, true); foreach (var f in m.flaws) if (f.known && f.cured < 0 && Danger[f.slot] == 2) Problem($"danger{m.id}", 25, "quality", "The drawing office", $"The {FlawName(f.slot)} of the {m.name}", $"We know that the {FlawName(f.slot)} can fail, and still build cars with it. People may get hurt.", "Quality", true, true); }
            foreach (var c in S.contracts) if (c.state == 1 && c.due - S.day < 40 && c.delivered < c.quantity * 0.6f) Problem("contract" + c.id, 0, "contract", "The sales office", $"{ContractKind(c.kind).name}: we are late", $"{c.delivered} of {c.quantity} cars are delivered and {c.due - S.day} days are left.", "Contracts", true, true);
            foreach (var m in Own) if (m.scandal) Problem("scandal" + m.id, 0, "sales", "The bookkeeper", $"Trouble with the {m.name}", $"The papers write about breakdowns of the {m.name} and buyers lose faith. A repair campaign would cost ${CampaignCost(m):N0} and restore some trust.", "Market", true, true);
            foreach (var w in S.watches) if (!found.Contains(w.key)) { w.since = -1; foreach (var m in S.memos) if (m.key == w.key && m.solved < 0) m.solved = S.day; }
            S.watches.RemoveAll(w => w.since < 0 && S.day - w.seen > Cooldown);
        }
        string Foreman() { Worker best = null; foreach (var w in S.workers) if (!w.founder && !InOffice(w) && (best == null || w.hired < best.hired)) best = w; return best == null ? "The workshop" : $"{best.name}, foreman"; }
    }
}
