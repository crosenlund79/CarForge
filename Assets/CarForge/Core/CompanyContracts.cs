using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>Orders for a number of cars at once: from the post, from hotels, cab owners, town councils. A fixed price, clear demands and a date.</summary>
    public partial class CompanySim
    {
        public ContractDef ContractKind(string id) { foreach (var d in Data.contracts) if (d.id == id) return d; return null; }
        public List<Contract> OpenContracts => S.contracts.FindAll(c => c.state <= 1);

        /// <summary>Null when a model meets what the customer asks for, otherwise the first thing that is missing.</summary>
        public string Unsuited(Contract c, CarModel m)
        {
            if (m.status != ModelStatus.Ready) return "Not ready"; var d = ContractKind(c.kind); var r = Rate(m); string Short(float have, float want, string name) => have * 100 + 0.5f < want * 100 ? $"{name} {have * 100:0}, they ask for {want * 100:0}" : null;
            return Short(r.Reliability, d.reliability, "Reliability") ?? Short(r.Cargo, d.cargo, "Load") ?? Short(r.Room, d.room, "Room") ?? Short(r.Comfort, d.comfort, "Comfort") ?? Short(r.Finish, d.finish, "Finish") ?? Short(r.Performance, d.performance, "Speed") ?? Short(r.Economy, d.economy, "Economy");
        }
        void MonthlyContracts()
        {
            foreach (var c in S.contracts) if (c.state == 0 && S.day > c.expires) { c.state = 4; RivalTakes(c); } S.contracts.RemoveAll(c => c.state > 1 && S.day - c.due > 1440); if (S.totalSold < 6 || S.contracts.FindAll(c => c.state == 0).Count >= 3) return;
            if (Rnd() > 0.10f + S.reputation * 0.002f + 0.12f * Cover("sales")) return; var kinds = new List<ContractDef>(); foreach (var d in Data.contracts) if (Year >= d.from && Year <= d.to && !S.contracts.Exists(c => c.kind == d.id && (c.state <= 1 || S.day - c.offered < 500))) kinds.Add(d); if (kinds.Count == 0) return;
            var places = S.outlets.FindAll(o => o.maker == 0 && o.opens <= S.day); if (places.Count == 0) return; var kind = kinds[Rnd(kinds.Count)]; var city = City(places[Rnd(places.Count)].city); int rate = 0; foreach (var m in S.models) if (m.maker == 0) rate += Math.Max(m.builtLast, m.soldLast); int seg = 0; for (int i = 0; i < Data.segments.Length; i++) if (Data.segments[i].id == kind.segment) seg = i;
            int n = Math.Max(3, (int)Math.Round(Math.Min(kind.most, (3 + rate * (0.35f + 0.9f * Rnd())) * kind.size))); if (n > 20) n = n / 5 * 5; int price = (int)Math.Round(Local(city, seg).budget * kind.price * (0.94f + 0.14f * Rnd()) / 10) * 10; int days = 90 + 30 * Math.Min(6, (int)(n / Math.Max(3f, rate * 0.35f)));
            var o2 = new Contract { id = S.nextId++, kind = kind.id, city = city.id, quantity = n, price = price, offered = S.day, expires = S.day + 45, days = days }; S.contracts.Add(o2); Send("contract", "", "The sales office", $"{kind.name}, {city.name}: {n} cars", $"{kind.text} They want {n} cars within {days / 30} months and pay ${price:N0} for each. The offer stands for six weeks.", "Contracts", false, true);
        }
        public string Accept(Contract c, CarModel m) { if (c.state != 0) return "This offer is no longer open"; var why = Unsuited(c, m); if (why != null) return why; c.state = 1; c.model = m.id; c.due = S.day + c.days; Publish("contract", $"{ContractKind(c.kind).name} orders from {S.company}", $"{c.quantity} cars of the type {m.name} have been ordered for {City(c.city).name}. They are to be delivered by {DateText(c.due)}.", m, c.quantity >= 25 && S.day - S.lastMajorNews > 15); return null; }
        public void Decline(Contract c) { if (c.state == 0) c.expires = S.day - 1; }
        public double Penalty(Contract c) => Math.Round((c.quantity - c.delivered) * c.price * 0.10);

        /// <summary>Finished cars go to signed contracts before they go to the showroom, but one is always left for buyers when there are several.</summary>
        void ContractDay()
        {
            foreach (var c in S.contracts)
            {
                if (c.state != 1) continue; var m = Model(c.model); int seg = 0; for (int i = 0; i < Data.segments.Length; i++) if (Data.segments[i].id == ContractKind(c.kind).segment) seg = i;
                while (c.delivered < c.quantity && m != null && !m.held && OwnStock(m) > (c.first ? 0 : 1)) { Sell(m, City(c.city), seg, c.price); c.delivered++; }
                if (c.delivered >= c.quantity) { c.state = 2; S.reputation = Math.Min(100, S.reputation + 1.5f + Math.Min(2.5f, c.quantity / 40f)); Know(c.city, 0, 0.05f); Send("contract", "", "The sales office", $"{ContractKind(c.kind).name}: all delivered", $"The last of the {c.quantity} cars has been handed over. The customer is content, and others have noticed.", "Contracts", false, true); }
                else if (S.day >= c.due) { double p = Penalty(c); S.cash -= p; Book.cashSelling -= p; c.state = 3; c.penalty = p; S.reputation = Math.Max(0, S.reputation - 3.5f); Send("contract", "", "The sales office", $"{ContractKind(c.kind).name}: contract lost", $"We delivered {c.delivered} of {c.quantity} cars. The customer takes the rest elsewhere and we have to pay ${p:N0}.", "Contracts", true, true); }
            }
        }
        /// <summary>An order the player leaves goes to a rival whose car fits it, if there is one.</summary>
        void RivalTakes(Contract c)
        {
            CarModel best = null; foreach (var m in S.models) if (m.maker != 0 && m.status == ModelStatus.Ready && !S.rivals[m.maker - 1].closed && SellsIn(m.maker, City(c.city)) && m.price <= c.price * 1.15f && Unsuited(c, m) == null && (best == null || Reputation(m.maker) > Reputation(best.maker))) best = m; if (best == null) return;
            var r = S.rivals[best.maker - 1]; double gain = c.quantity * (c.price - RivalUnitCost(best) - Freight(best.maker, City(c.city))); r.cash += gain; r.profitMonth += gain; best.sold += c.quantity; best.built += c.quantity; r.reputation = Math.Min(100, r.reputation + 1); Publish("contract", $"{ContractKind(c.kind).name} chooses {Maker(best)}", $"{c.quantity} cars of the type {best.name} go to {City(c.city).name}. Other makers had been asked first.", best, false);
        }
    }
}
