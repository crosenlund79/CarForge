using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>The market shared by every manufacturer, what happens to cars after the sale, and the rivals' decisions.</summary>
    public partial class CompanySim
    {
        // ================================================================ demand

        static readonly float[] Season = { 0.70f, 0.78f, 1.05f, 1.20f, 1.25f, 1.20f, 1.12f, 1.05f, 1.00f, 0.95f, 0.85f, 0.85f };
        /// <summary>People who look for a motor car in a month. Grows as motoring spreads and follows the seasons.</summary>
        public float Buyers(SegmentDef s) => s.buyers * (float)Math.Pow(1 + s.growth, Month) * Season[CalendarMonth];

        /// <summary>How well a design suits a group, 0 to 1, before price. Reliability is what the public believes.</summary>
        public float Fit(SegmentDef s, Ratings r, float believed) =>
            s.reliability * believed + s.performance * r.Performance + s.comfort * r.Comfort + s.finish * r.Finish + s.room * r.Room;
        public float Believed(CarModel m, Ratings r) => 0.35f * r.Reliability + 0.65f * m.record;
        public float Age(CarModel m) => m.launched < 0 ? 0 : (S.day - m.launched) / 360f;

        float Reputation(int maker) => maker == 0 ? S.reputation : S.rivals[maker - 1].reputation;
        float Awareness(int maker) => maker == 0 ? S.awareness : S.rivals[maker - 1].awareness;

        /// <summary>Attraction of an offer relative to not buying (which counts as 1).</summary>
        public float Appeal(SegmentDef s, Ratings r, float believed, float price, float reputation, float awareness, float age)
        {
            float fit = Fit(s, r, believed), dear = price / s.budget;
            float u = 7.5f * (fit - s.want) - s.sense * (dear - 0.85f) - 7f * Math.Max(0, dear - 1.35f) + 1.5f * (reputation - 50) / 50 - 0.35f * Math.Max(0, age - 1.5f);
            return awareness * (float)Math.Exp(u);
        }
        float Appeal(SegmentDef s, CarModel m) { var r = Rate(m); return Appeal(s, r, Believed(m, r), m.price, Reputation(m.maker), Awareness(m.maker), Age(m)); }

        public int StockOf(CarModel m) => m.maker == 0 ? OwnStock(m) : m.stockLimit; // rivals keep a plain stock count
        /// <summary>Models buyers can currently ask for.</summary>
        public List<CarModel> Offers() { var l = new List<CarModel>(); foreach (var m in S.models) if (m.launched >= 0 && (m.status == ModelStatus.Ready || StockOf(m) > 0) && (m.maker == 0 || !S.rivals[m.maker - 1].closed)) l.Add(m); return l; }

        public class Share { public CarModel Model; public float Part; public float Fit; }
        /// <summary>How a group's buyers currently divide between all offers. The rest decide not to buy.</summary>
        public List<Share> Shares(SegmentDef s, out float nobody)
        {
            var l = new List<Share>(); float total = 1;
            foreach (var m in Offers()) { float a = Appeal(s, m); var r = Rate(m); total += a; l.Add(new Share { Model = m, Part = a, Fit = Fit(s, r, Believed(m, r)) }); }
            foreach (var x in l) x.Part /= total; nobody = 1 / total; l.Sort((a, b) => b.Part.CompareTo(a.Part)); return l;
        }

        /// <summary>Expected monthly sales of a design at a price against everything now on offer, by group.</summary>
        public float[] Forecast(VehicleDefinition v, int[] grades, int test, float price, CarModel replaces = null, int maker = 0)
        {
            var r = Rate(v, grades, test); var res = new float[Data.segments.Length];
            float believed = replaces != null ? Believed(replaces, r) : 0.35f * r.Reliability + 0.65f * (0.5f * Reputation(maker) / 100 + 0.5f * r.Reliability);
            for (int i = 0; i < res.Length; i++)
            {
                var s = Data.segments[i]; float total = 1; foreach (var m in Offers()) if (m != replaces) total += Appeal(s, m);
                float a = Appeal(s, r, believed, price, Reputation(maker), Awareness(maker), replaces == null ? 0 : Age(replaces)); res[i] = Buyers(s) * a / (total + a);
            }
            return res;
        }

        /// <summary>The strongest reason a group holds back from an offer, in words.</summary>
        public string Reason(SegmentDef s, Ratings r, float believed, float price, bool own)
        {
            float dear = s.sense * (price / s.budget - 0.85f) + 7f * Math.Max(0, price / s.budget - 1.35f), worst = Math.Max(0.35f, dear); string why = dear > 0.35f ? "Too expensive for them" : "A good match";
            void Try(float weight, float value, string text) { float loss = 7.5f * weight * (0.62f - value); if (loss > worst) { worst = loss; why = text; } }
            Try(s.reliability, believed, "They doubt it will keep running"); Try(s.performance, r.Performance, "Too slow for them"); Try(s.comfort, r.Comfort, "Not comfortable enough"); Try(s.finish, r.Finish, "Looks too plain"); Try(s.room, r.Room, "Not enough room");
            if (own && S.awareness < 0.4f && worst < 1.2f) why = "Few people have heard of the company yet";
            return why;
        }

        void TradingDay()
        {
            var offers = Offers();
            for (int i = 0; i < Data.segments.Length; i++)
            {
                var s = Data.segments[i]; S.segmentQueue[i] += Buyers(s) / MonthDays;
                if (S.segmentQueue[i] < 1) continue;
                var weight = new float[offers.Count]; for (int k = 0; k < weight.Length; k++) weight[k] = Appeal(s, offers[k]);
                while (S.segmentQueue[i] >= 1)
                {
                    S.segmentQueue[i]--; int pick = Choose(offers, weight, false); if (pick < 0) continue;
                    if (StockOf(offers[pick]) == 0)
                    {   // sold out: a lost order, and the buyer looks at what is actually there
                        offers[pick].missedMonth++; offers[pick].missed++; pick = Choose(offers, weight, true); if (pick < 0) continue;
                    }
                    Sell(offers[pick], s);
                }
            }
        }

        int Choose(List<CarModel> offers, float[] weight, bool inStock)
        {
            float total = 1; for (int k = 0; k < weight.Length; k++) if (!inStock || StockOf(offers[k]) > 0) total += weight[k];
            float x = Rnd() * total - 1; if (x < 0) return -1;
            for (int k = 0; k < weight.Length; k++) if (!inStock || StockOf(offers[k]) > 0) { x -= weight[k]; if (x < 0) return k; }
            return -1;
        }

        void Sell(CarModel m, SegmentDef s)
        {
            var r = Rate(m); int defects; m.sold++; m.soldMonth++; m.revenue += m.price;
            if (m.maker == 0)
            {
                int at = S.yard.FindIndex(c => c.model == m.id); var car = S.yard[at]; S.yard.RemoveAt(at); defects = car.defects;
                S.cash += m.price; Book.cashSales += m.price; Book.partsUsed += car.cost; Book.sold++; m.partsSold += car.cost; m.labourSold += car.labour; S.totalSold++;
                S.awareness = Math.Min(1, S.awareness + 0.007f * (1 - S.awareness) * (FounderInOffice ? 1.5f : 1));
                foreach (int goal in new[] { 10, 50, 100, 250, 500, 1000 }) if (S.totalSold == goal) Publish("sales", $"{goal} cars sold by {S.company}", goal < 100 ? $"The {goal}th customer drove away in a {m.name}. The company says its order book has never looked healthier." : $"{goal} motor cars now carry the name {S.company}. The {m.name} remains a familiar sight on the county's roads.", m, true);
            }
            else
            {
                var c = S.rivals[m.maker - 1]; m.stockLimit--; c.cash += m.price; c.profitMonth += m.price - PartsCost(m); c.soldMonth++; c.awareness = Math.Min(1, c.awareness + 0.002f);
                defects = Rnd() < 0.35f ? 1 : 0;
            }
            // The fate of the car is settled now but only felt later.
            float trouble = (1 - r.Reliability) * 1.05f; int claims = 0;
            while (claims < 3 && Rnd() < trouble) { trouble -= 0.45f; claims++; S.field.Add(new FieldEvent { day = S.day + 20 + Rnd(260), model = m.id, claim = true }); }
            for (int i = 0; i < defects; i++) if (Rnd() < 0.8f) { claims++; S.field.Add(new FieldEvent { day = S.day + 6 + Rnd(110), model = m.id, claim = true, fault = true }); }
            float value = Fit(s, r, r.Reliability) / Math.Max(0.35f, s.want + 0.12f);
            S.field.Add(new FieldEvent { day = S.day + 60 + Rnd(120), model = m.id, score = 100 * Clamp(0.30f + 0.52f * value - 0.27f * claims) });
        }

        // ================================================================ after the sale

        public double ClaimCost(CarModel m) => 14 + PartsCost(m) * 0.11;
        /// <summary>Repairs per car sold.</summary>
        public static float ClaimRate(CarModel m) => m.sold == 0 ? 0 : (float)m.claims / m.sold;

        void FieldDay()
        {
            for (int i = S.field.Count - 1; i >= 0; i--)
            {
                var e = S.field[i]; if (e.day > S.day) continue; S.field.RemoveAt(i);
                var m = Model(e.model); if (m == null) continue; bool own = m.maker == 0; var c = own ? null : S.rivals[m.maker - 1]; if (c != null && c.closed) continue;
                if (!e.claim)
                {   // the owner has lived with the car long enough to have an opinion
                    float step = own ? 1.5f / (18 + Math.Min(S.totalSold, 160) * 0.35f) : 0.02f;
                    if (own) S.reputation += (e.score - S.reputation) * step; else c.reputation += (e.score - c.reputation) * step;
                    m.record += (Clamp(e.score / 100 + 0.08f) - m.record) * 0.05f; continue;
                }
                double cost = ClaimCost(m); m.claims++; m.recentClaims++; m.warranty += cost; m.record = Math.Max(0.05f, m.record - (S.day - m.campaignDay < 180 ? 0.004f : 0.016f));
                if (own) { S.cash -= cost; Book.cashWarranty -= cost; S.reputation = Math.Max(0, S.reputation - 0.25f); } else { c.cash -= cost; c.profitMonth -= cost; c.reputation = Math.Max(0, c.reputation - 0.12f); }
                if (!m.scandal && m.sold >= 8 && m.recentClaims >= Math.Max(6, (m.soldLast + m.soldMonth) * 0.9f) && ClaimRate(m) > 0.55f) Scandal(m);
            }
        }

        void Scandal(CarModel m)
        {
            m.scandal = true; m.record = Math.Max(0.05f, m.record - 0.12f); if (m.maker == 0) S.reputation = Math.Max(0, S.reputation - 6); else S.rivals[m.maker - 1].reputation -= 5;
            var r = Rate(m); string cause = r.Stress > 1.15f ? "The engine appears too powerful for its frame" : Data.grades[m.grades[0]].cost < 1 || Data.grades[m.grades[1]].cost < 1 ? "Mechanics blame cheap parts that wear out within months" : Data.tests[m.test].reliability < 0 ? "Mechanics say the design was never properly tried on the road" : "Garages speak of careless assembly";
            Publish("trouble", $"Owners complain of the {m.name}", $"Garages report repair after repair on the {m.name}: {m.claims} so far on {m.sold} cars. {cause}. {Maker(m)} has not yet said what it will do.", m, m.maker == 0 || S.day - S.lastMajorNews > 20);
        }

        public double CampaignCost(CarModel m) => Math.Round(m.sold * (8 + PartsCost(m) * 0.05));
        /// <summary>Free repairs for every owner: costs money now, removes pending claims and restores trust.</summary>
        public string RepairCampaign(CarModel m)
        {
            double cost = CampaignCost(m); if (S.cash < cost) return $"The campaign costs ${cost:N0}";
            S.cash -= cost; Book.cashWarranty -= cost; m.warranty += cost; m.campaignDay = S.day; m.recentClaims = 0; m.scandal = false; m.record = Math.Min(0.85f, m.record + 0.16f); S.reputation = Math.Min(100, S.reputation + 4);
            for (int i = S.field.Count - 1; i >= 0; i--) if (S.field[i].model == m.id && S.field[i].claim && Rnd() < 0.7f) S.field.RemoveAt(i);
            Publish("company", $"{S.company} mends its cars for nothing", $"Every owner of a {m.name} may have it put right free of charge. Rivals call the gesture expensive; owners call it decent.", m, false); return null;
        }

        // ================================================================ rivals: same buyers, parts prices, wages, equipment costs and warranty as the player

        const double RivalCarWork = 24, CapacityCost = 260; const float RivalOverhead = 70; // work seconds per average car; dollars per car of monthly capacity
        double RivalUnitCost(CarModel m) => PartsCost(m) * 0.96 + RivalLabour(m);
        double RivalLabour(CarModel m) => RivalCarWork * WorkContent(m.design, m.grades) / 42 * 52 / (MonthDays * DaySeconds) * 1.5; // a third of paid time is idle, as in a real shop

        void StartRival(int i)
        {
            var d = Data.rivals[i]; var c = new RivalState { def = i, cash = d.cash, capacity = d.capacity, reputation = d.lean == 0 ? 48 : 58, planned = d.capacity }; S.rivals.Add(c);
            var v = new VehicleDefinition { name = d.names[0], paint = d.paint, paint2 = d.paint2 }; foreach (var id in d.modules) v.modules[(int)Catalog.Get(id).Slot] = id;
            var m = new CarModel { id = S.nextModel++, maker = i + 1, name = d.names[0], design = v, grades = d.lean == 0 ? new[] { 1, 1, 1 } : new[] { 1, 1, 2 }, test = 1, status = ModelStatus.Ready, launched = 0, stockLimit = d.capacity / 2 };
            m.record = Rate(m).Reliability; m.price = BestPrice(m, i + 1, out _); S.models.Add(m); c.nameIndex = 1; c.plan = "Established maker";
        }

        CarModel RivalModel(int maker) { CarModel best = null; foreach (var m in S.models) if (m.maker == maker && m.status == ModelStatus.Ready) best = m; return best; }

        /// <summary>Price with the highest expected monthly profit within the maker's capacity.</summary>
        int BestPrice(CarModel m, int maker, out double profit)
        {
            double cost = RivalUnitCost(m) + ClaimCost(m) * (1 - Rate(m).Reliability) * 1.4; profit = double.MinValue; int best = 0; var c = S.rivals[maker - 1];
            for (double k = 1.12; k < 2.6; k *= 1.06)
            {
                float sales = 0; foreach (float x in Forecast(m.design, m.grades, m.test, (float)(cost * k), m, maker)) sales += x;
                double p = Math.Min(sales, c.capacity * 1.15f) * cost * (k - 1); if (p > profit) { profit = p; best = (int)Math.Round(cost * k / 5) * 5; }
            }
            return best;
        }

        void TickRivals()
        {
            for (int i = 0; i < S.rivals.Count; i++)
            {
                var c = S.rivals[i]; if (c.closed) continue; var m = RivalModel(i + 1); if (m == null) continue;
                c.progress += Math.Min(c.planned, c.capacity) / MonthDays;
                while (c.progress >= 1)
                {
                    c.progress--; double parts = PartsCost(m) * 0.96; if (c.cash < parts) { c.progress = 0; break; }
                    c.cash -= parts; m.stockLimit++; m.built++; m.builtMonth++;
                }
            }
        }

        void MonthlyRivals()
        {
            for (int i = 0; i < S.rivals.Count; i++)
            {
                var c = S.rivals[i]; var d = Data.rivals[c.def];
                if (c.closed) { if (S.day - c.closedDay >= 300) Reopen(i); continue; }
                var m = RivalModel(i + 1); if (m == null) continue; int stock = 0; foreach (var o in S.models) if (o.maker == i + 1) stock += o.stockLimit;
                double fixedCost = RivalOverhead + c.capacity * RivalLabour(m); c.cash -= fixedCost; double reserve = 5000 + c.capacity * 350; if (c.cash > reserve) c.cash -= (c.cash - reserve) * 0.5; /* paid out to the owners */ c.profitMonth -= fixedCost + c.capacity * CapacityCost * 0.012;
                c.profitLast = c.profitMonth; c.soldLast = c.soldMonth; c.badMonths = c.profitMonth < 0 ? c.badMonths + 1 : 0; int sold = c.soldMonth, missed = m.missedLast; c.profitMonth = 0; c.soldMonth = 0;

                // price follows demand and rivals, but only in steps a customer would accept
                int target = BestPrice(m, i + 1, out double expected); if (stock > Math.Max(3, sold * 1.5f)) target = (int)(target * 0.94f); else if (stock == 0 && missed > 0) target = (int)(target * 1.04f);
                int old = m.price; m.price = (int)Math.Round(Math.Max(m.price * 0.93f, Math.Min(m.price * 1.05f, target)) / 5) * 5;
                float want = 0; foreach (float x in Forecast(m.design, m.grades, m.test, m.price, m, i + 1)) want += x;
                c.planned = (int)Math.Max(0, Math.Round(want * 1.05f + Math.Max(2, want * 0.4f) - stock));
                c.plan = m.price < old - 4 ? $"Cut the {m.name} to ${m.price:N0} to move stock" : m.price > old + 4 ? $"Raised the {m.name} to ${m.price:N0} on strong demand" : c.planned > c.capacity ? "Selling all it can build" : "Holding steady";

                if (c.planned > c.capacity * 1.1f && c.cash > CapacityCost * 2 + 900) { int add = (int)Math.Min(1 + c.capacity * 0.25f, (c.cash - 900) / CapacityCost); c.capacity += add; c.cash -= add * CapacityCost; c.plan = $"Enlarging its works to {c.capacity:0} cars a month"; }
                else if (c.badMonths >= 3 && c.capacity > 2) { c.capacity = Math.Max(2, c.capacity * 0.8f); c.plan = "Laying off staff after poor months"; }

                bool due = S.day - c.lastLaunch > 330 + 60 * i && (S.day - c.lastLaunch > 600 || c.badMonths >= 2 || want < c.capacity * 0.75f || Rnd() < 0.18f);
                if (due && c.cash > 1000) NewRivalModel(i, m);
                if (c.cash < -400 || c.badMonths > 14 && c.cash < 300) Close(i);
            }
        }

        /// <summary>Designs candidates from the same catalogue, judges them against the current market and builds the best.</summary>
        void NewRivalModel(int i, CarModel old)
        {
            var c = S.rivals[i]; var d = Data.rivals[c.def]; var rng = new Random((int)(S.rng & 0x7fffffff)); Rnd(); CarModel best = null; double bestProfit = 0;
            for (int n = 0; n < 60; n++)
            {
                var v = Catalog.Randomize(rng, "1900s"); v.paint = Catalog.Data.paints[rng.Next(Catalog.Data.paints.Length)].id; v.paint2 = "black";
                var m = new CarModel { maker = i + 1, design = v, grades = new[] { d.grades[rng.Next(2)], d.grades[rng.Next(2)], d.grades[rng.Next(2)] }, test = 1 + rng.Next(2), launched = S.day };
                var r = Rate(m); m.record = 0.5f * c.reputation / 100 + 0.5f * r.Reliability; m.price = BestPrice(m, i + 1, out double p);
                if (d.lean == 2 && m.price < 1500) p *= 0.4; if (d.lean == 0 && m.price > 1100) p *= 0.6; // houses keep their character unless it hurts
                if (best == null || p > bestProfit) { best = m; bestProfit = p; }
            }
            c.lastLaunch = S.day; if (best == null || bestProfit <= 0) return;
            string name = d.names[c.nameIndex % d.names.Length] + (c.nameIndex >= d.names.Length ? " II" : ""); c.nameIndex++;
            best.id = S.nextModel++; best.name = best.design.name = name; best.status = ModelStatus.Ready; best.stockLimit = 0; c.cash -= Data.tests[best.test].cost + 200; c.profitMonth -= Data.tests[best.test].cost + 200;
            old.status = ModelStatus.Retired; S.models.Add(best); c.plan = $"Launched the {name}"; c.awareness = Math.Min(1, c.awareness + 0.05f);
            Publish("rival", $"{d.name} unveils the {name}", $"{Praise(Rate(best))} It replaces the {old.name} and costs ${best.price:N0}. Other makers will want to look at their own prices.", best, true);
        }

        void Close(int i)
        {
            var c = S.rivals[i]; c.closed = true; c.closedDay = S.day; c.plan = "Closed"; CarModel last = RivalModel(i + 1);
            foreach (var m in S.models) if (m.maker == i + 1) { m.status = ModelStatus.Retired; m.stockLimit = 0; }
            Publish("rival", $"{Data.rivals[c.def].name} fails", $"After months of losses the makers of the {last?.name} have dismissed their men. Their former customers must now look elsewhere.", last, true);
        }

        void Reopen(int i)
        {
            var c = S.rivals[i]; var d = Data.rivals[c.def]; c.closed = false; c.cash = d.cash; c.capacity = d.capacity; c.badMonths = 0; c.reputation = 45; c.awareness = 0.4f; c.lastLaunch = S.day - 400;
            var v = new VehicleDefinition { name = d.names[0], paint = d.paint, paint2 = d.paint2 }; foreach (var id in d.modules) v.modules[(int)Catalog.Get(id).Slot] = id;
            NewRivalModel(i, new CarModel { name = "firm's old range", design = v, maker = i + 1 });
        }
    }
}
