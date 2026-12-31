using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>The market shared by every manufacturer, what happens to cars after the sale, and the rivals' decisions.</summary>
    public partial class CompanySim
    {
        // ================================================================ demand

        static readonly float[] Season = { 0.70f, 0.78f, 1.05f, 1.20f, 1.25f, 1.20f, 1.12f, 1.05f, 1.00f, 0.95f, 0.85f, 0.85f };
        /// <summary>People of a group who look for a motor car in one region in a month. Grows as motoring spreads and follows the seasons.</summary>
        public float Buyers(CityDef c, int seg) { var s = Data.segments[seg]; return s.buyers * c.buyers[seg] * wanted[Index(c) * Data.segments.Length + seg] * Season[CalendarMonth]; }

        /// <summary>How well a design suits a group, 0 to 1, before price. Reliability is what the public believes.</summary>
        public float Fit(SegmentDef s, Ratings r, float believed) =>
            s.reliability * believed / standard.Reliability + s.performance * r.Performance + s.comfort * r.Comfort + s.finish * r.Finish + s.room * r.Room + s.economy * r.Economy + s.cargo * r.Cargo;
        public float Believed(CarModel m, Ratings r) => 0.35f * r.Reliability + 0.65f * m.record;
        public float Age(CarModel m) => m.launched < 0 ? 0 : (S.day - m.launched) / 360f;
        float Reputation(int maker) => maker == 0 ? S.reputation : S.rivals[maker - 1].reputation;

        /// <summary>As cars become common, a used one of a better kind competes with a new one that offers next to nothing. 0 before 1912.</summary>
        float Dated(SegmentDef s, Ratings r)
        {
            float used = Clamp((YearNow - 1912) / 12); float low(float v, float w) => w <= 0 ? 0 : Math.Max(0, 0.4f - v) * Math.Min(1, w * 8); return used <= 0 ? 0 : used * (low(r.Comfort, s.comfort) + low(r.Room, s.room) + low(r.Performance, s.performance) + 0.5f * low(r.Finish, s.finish) + low(r.Cargo, s.cargo) * 2);
        }

        /// <summary>Attraction of an offer. Everything outside the known makes counts as othersNow.</summary>
        public float Appeal(SegmentDef s, Ratings r, float believed, float price, float reputation, float awareness, float age)
        {
            float fit = Fit(s, r, believed), dear = price / s.budget;
            float u = 7.5f * (fit - s.want) - s.sense * (dear - 0.85f) - 7f * Math.Max(0, dear - 1.35f) + 1.5f * (reputation - 50) / 50 - 0.35f * Math.Max(0, age - 1.5f) - 4.5f * Dated(s, r);
            return awareness * (float)Math.Exp(u);
        }
        float Appeal(CityDef c, int seg, CarModel m) { var r = Rate(m); return Appeal(Local(c, seg), r, Believed(m, r), PriceIn(m, c), Reputation(m.maker), Aware(c, m.maker) * Trust(m.maker, c) * (m.maker == 0 ? SalesPull : 1), Age(m)); }

        public int StockOf(CarModel m) => m.maker == 0 ? OwnStock(m) : m.stockLimit; // rivals keep a plain stock count
        /// <summary>Models buyers can currently ask for, anywhere or in one region.</summary>
        public List<CarModel> Offers(CityDef c = null)
        {
            var l = new List<CarModel>(); foreach (var m in S.models) if (m.launched >= 0 && !m.held && (m.status == ModelStatus.Ready || StockOf(m) > 0) && (m.maker == 0 || !S.rivals[m.maker - 1].closed) && (c == null || SellsIn(m.maker, c))) l.Add(m); return l;
        }

        public class Share { public CarModel Model; public float Part; public float Fit; }
        /// <summary>How a group's buyers in a region currently divide between all offers. The rest choose one of the many small makes, or nothing.</summary>
        public List<Share> Shares(CityDef c, int seg, out float nobody)
        {
            var l = new List<Share>(); float total = othersNow; var s = Local(c, seg);
            foreach (var m in Offers(c)) { float a = Appeal(c, seg, m); var r = Rate(m); total += a; l.Add(new Share { Model = m, Part = a, Fit = Fit(s, r, Believed(m, r)) }); }
            foreach (var x in l) x.Part /= total; nobody = othersNow / total; l.Sort((a, b) => b.Part.CompareTo(a.Part)); return l;
        }

        /// <summary>Sum of what buyers can choose instead of one model, for every region and group.</summary>
        float[] Others(CarModel skip)
        {
            int n = Data.segments.Length; var o = new float[Data.cities.Length * n]; for (int c = 0; c < Data.cities.Length; c++) { var offers = Offers(Data.cities[c]); for (int i = 0; i < n; i++) { float t = othersNow; foreach (var m in offers) if (m != skip) t += Appeal(Data.cities[c], i, m); o[c * n + i] = t; } } return o;
        }

        /// <summary>Expected monthly sales of a design at a price against everything now on offer, by group: in one region, or in all where the maker sells.</summary>
        public float[] Forecast(VehicleDefinition v, int[] grades, int test, float price, CarModel replaces = null, int maker = 0, CityDef only = null)
        {
            var r = Rate(v, grades, test); var res = new float[Data.segments.Length]; float believed = replaces != null ? Believed(replaces, r) : 0.35f * r.Reliability + 0.65f * (0.5f * Reputation(maker) / 100 + 0.5f * r.Reliability);
            foreach (var c in Data.cities)
            {
                if (only != null ? c != only : !SellsIn(maker, c)) continue; float before = 0; var part = new float[res.Length]; var offers = Offers(c); float duty = Abroad(maker, c) ? 1 + DutyOf(c) : 1;
                for (int i = 0; i < res.Length; i++)
                {
                    float total = othersNow; foreach (var m in offers) if (m != replaces) total += Appeal(c, i, m);
                    float a = Appeal(Local(c, i), r, believed, price * duty, Reputation(maker), Math.Max(0.05f, Aware(c, maker)) * Trust(maker, c) * (maker == 0 ? SalesPull : 1), replaces == null ? 0 : Age(replaces)); before += part[i] = Buyers(c, i) * a / (total + a);
                }
                var o = OutletOf(maker, c); float cut = o == null || o.home || before <= 0 ? 1 : Math.Min(1, Capacity(o) / before); for (int i = 0; i < res.Length; i++) res[i] += part[i] * cut;
            }
            return res;
        }

        /// <summary>The strongest reason a group in a region holds back from an offer, in words.</summary>
        public string Reason(CityDef c, int seg, Ratings r, float believed, float price, int maker)
        {
            var s = Local(c, seg); float duty = DutyOf(c); bool abroad = Abroad(maker, c) && duty > 0; float full = abroad ? price * (1 + duty) : price; float Dear(float p) => s.sense * (p / s.budget - 0.85f) + 7f * Math.Max(0, p / s.budget - 1.35f);
            float dear = Dear(full), worst = Math.Max(0.35f, dear); string why = dear > 0.35f ? abroad && Dear(price) < dear * 0.5f ? $"The {duty:P0} duty makes it too expensive" : "Too expensive for them" : "A good match";
            void Try(float weight, float value, string text) { float loss = 7.5f * weight * (0.62f - value); if (loss > worst) { worst = loss; why = text; } }
            Try(s.reliability, believed, "They doubt it will keep running"); Try(s.performance, r.Performance, "Too slow for them"); Try(s.comfort, r.Comfort, "Not comfortable enough"); Try(s.finish, r.Finish, "Looks too plain"); Try(s.room, r.Room, "Not enough room"); Try(s.cargo, r.Cargo, "It carries too little"); Try(s.economy, r.Economy, "It drinks too much petrol");
            if (4.5f * Dated(s, r) > worst) { worst = 4.5f * Dated(s, r); why = "A good used car offers them more"; }
            if (Aware(c, maker) < 0.4f && -Math.Log(Math.Max(0.02f, Aware(c, maker))) > worst) why = $"Few people in {c.name} have heard of the maker";
            return why;
        }

        void TradingDay()
        {
            for (int ci = 0; ci < Data.cities.Length; ci++)
            {
                var c = Data.cities[ci]; var market = S.markets[ci]; List<CarModel> offers = null;
                for (int i = 0; i < Data.segments.Length; i++)
                {
                    market.queue[i] += Buyers(c, i) / MonthDays; if (market.queue[i] < 1) continue;
                    if (offers == null) offers = Offers(c); var weight = new float[offers.Count]; for (int k = 0; k < weight.Length; k++) weight[k] = Appeal(c, i, offers[k]);
                    while (market.queue[i] >= 1)
                    {
                        market.queue[i]--; int pick = Choose(offers, weight, null); if (pick < 0) continue; var m = offers[pick];
                        if (!CanSell(m, c))
                        {   // sold out, or the agency has reached its limit: a lost order, and the buyer looks at what is actually there
                            if (StockOf(m) == 0) { m.missedMonth++; m.missed++; } else OutletOf(m.maker, c).missedMonth++; pick = Choose(offers, weight, c); if (pick < 0) continue;
                        }
                        Sell(offers[pick], c, i);
                    }
                }
            }
        }
        bool CanSell(CarModel m, CityDef c) { if (StockOf(m) == 0) return false; var o = OutletOf(m.maker, c); return o.home || o.soldMonth < Capacity(o); }

        int Choose(List<CarModel> offers, float[] weight, CityDef ready)
        {
            float total = othersNow; for (int k = 0; k < weight.Length; k++) if (ready == null || CanSell(offers[k], ready)) total += weight[k];
            float x = Rnd() * total - othersNow; if (x < 0) return -1;
            for (int k = 0; k < weight.Length; k++) if (ready == null || CanSell(offers[k], ready)) { x -= weight[k]; if (x < 0) return k; }
            return -1;
        }

        void Sell(CarModel m, CityDef c, int seg, int fixedPrice = 0)
        {
            int price = fixedPrice > 0 ? fixedPrice : m.price;
            var s = Local(c, seg); var office = OutletOf(m.maker, c); double freight = Freight(m.maker, c); office.sold++; office.soldMonth++; office.revenueMonth += price - freight; office.costMonth += freight;
            var r = Rate(m); StockCar car = null; m.sold++; if (fixedPrice == 0) m.soldMonth++; m.revenue += price;
            if (m.maker == 0)
            {
                int at = S.yard.FindIndex(x => x.model == m.id); car = S.yard[at]; S.yard.RemoveAt(at);
                S.cash += price - freight; Book.cashSales += price; Book.cashFreight -= freight; office.costMonth += car.cost; Book.partsUsed += car.cost; Book.sold++; m.partsSold += car.cost; m.labourSold += car.labour; S.totalSold++;
                Know(c.id, 0, 0.007f * (1 - Aware(c, 0)) * (FounderInOffice && office.home ? 1.5f : 1));
                foreach (int goal in new[] { 10, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 20000 }) if (S.totalSold == goal) Publish("sales", $"{goal} cars sold by {S.company}", goal < 100 ? $"The {goal}th customer drove away in a {m.name}. The company says its order book has never looked healthier." : $"{goal} motor cars now carry the name {S.company}. The {m.name} is a familiar sight on the roads round {Home.name}.", m, true);
            }
            else
            {
                var maker = S.rivals[m.maker - 1]; m.stockLimit--; maker.cash += m.price - freight; maker.profitMonth += m.price - freight - PartsCost(m); maker.soldMonth++; office.costMonth += RivalUnitCost(m); Know(c.id, m.maker, 0.002f);
            }
            // The fate of the car is settled now but only felt later.
            int claims = Fate(m, car, r);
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
                double cost = ClaimCost(m); Tally(m, e); MayHurt(m, e); m.claims++; m.recentClaims++; m.warranty += cost; m.record = Math.Max(0.05f, m.record - (S.day - m.campaignDay < 180 ? 0.004f : 0.016f));
                if (own) { S.cash -= cost; Book.cashWarranty -= cost; S.reputation = Math.Max(0, S.reputation - 0.25f); } else { c.cash -= cost; c.profitMonth -= cost; c.reputation = Math.Max(0, c.reputation - 0.12f); }
                if (!m.scandal && m.sold >= 8 && m.recentClaims >= Math.Max(6, (m.soldLast + m.soldMonth) * 0.9f) && ClaimRate(m) > 0.55f) Scandal(m);
            }
        }

        void Scandal(CarModel m)
        {
            m.scandal = true; m.record = Math.Max(0.05f, m.record - 0.12f); if (m.maker == 0) S.reputation = Math.Max(0, S.reputation - 6); else S.rivals[m.maker - 1].reputation -= 5;
            var r = Rate(m); string cause = m.flaws.Exists(f => f.claims > 3) ? $"Again and again it is the {FlawName(m.flaws.Find(f => f.claims > 3).slot)}" : r.Stress > 1.15f ? "The engine appears too powerful for its frame" : Data.grades[m.grades[0]].cost < 1 || Data.grades[m.grades[1]].cost < 1 ? "Mechanics blame cheap parts that wear out within months" : Data.tests[m.test].reliability < 0 ? "Mechanics say the design was never properly tried on the road" : "Garages speak of careless assembly";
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

        // ================================================================ rivals: same buyers, wages, equipment costs, freight and warranty as the player, at the prices of their own city

        const double RivalCarWork = 24, CapacityCost = 260; const float RivalOverhead = 70; // work seconds per average car; dollars per car of monthly capacity
        double RivalUnitCost(CarModel m) => PartsCost(m) * 0.96 + RivalLabour(m);
        double RivalLabour(CarModel m) => RivalCarWork * WorkContent(m.design, m.grades) / 42 * 52 * WageLevel(HomeOf(m.maker)) * Productivity / (MonthDays * DaySeconds) * 1.5; // a third of paid time is idle, as in a real shop

        /// <summary>The trade as a whole learns to build with fewer hands.</summary>
        float Productivity => (float)Math.Exp(-Math.Max(0, YearNow - 1910) * 0.034);
        void StartRival(int i)
        {
            var d = Data.rivals[i]; var c = new RivalState { def = i, cash = d.cash, capacity = d.capacity, reputation = d.lean == 0 ? 48 : 58, planned = d.capacity }; S.rivals.Add(c); SettleRival(i);
            AddRivalModel(i, d.modules, d.paint, d.paint2); if (d.secondModules.Length > 0) AddRivalModel(i, d.secondModules, d.secondPaint, "black"); c.plan = "Established maker";
        }
        void AddRivalModel(int i, string[] modules, string paint, string paint2)
        {
            var d = Data.rivals[i]; var c = S.rivals[i]; string name = d.names[c.nameIndex++]; var v = new VehicleDefinition { name = name, paint = paint, paint2 = paint2 }; foreach (var id in modules) v.modules[(int)Catalog.Get(id).Slot] = id; BestFittings(v, c);
            var m = new CarModel { id = S.nextModel++, maker = i + 1, name = name, design = v, grades = d.lean == 0 ? new[] { 1, 1, 1 } : new[] { 1, 1, 2 }, test = 1, status = ModelStatus.Ready, launched = S.day, stockLimit = Math.Max(1, d.capacity / 3), planned = d.capacity / 2 };
            m.record = Rate(m).Reliability; HideFlaws(m); m.price = BestPrice(m, i + 1, Others(m), out _); S.models.Add(m);
        }
        /// <summary>Home, territories and knowledge a maker starts with.</summary>
        void SettleRival(int i)
        {
            var d = Data.rivals[i]; var c = S.rivals[i]; c.techs.Clear(); c.techs.AddRange(d.techs); S.outlets.RemoveAll(o => o.maker == i + 1);
            S.outlets.Add(new Outlet { maker = i + 1, city = d.home, home = true, level = 1 }); Know(d.home, i + 1, 0.66f - Aware(City(d.home), i + 1));
            foreach (var t in d.territories) { S.outlets.Add(new Outlet { maker = i + 1, city = t, level = 1 }); Know(t, i + 1, 0.34f - Aware(City(t), i + 1)); }
        }
        bool RivalKnows(RivalState c, string part) { var t = TechFor(part); return t == null || c.techs.Contains(t.id); }
        void BestFittings(VehicleDefinition v, RivalState c) { v.fittings = new string[FitKinds.Length]; for (int k = 0; k < FitKinds.Length; k++) foreach (var f in Fittings(k)) if (RivalKnows(c, f.id)) v.fittings[k] = f.id; }

        /// <summary>Models a rival now builds, oldest first.</summary>
        public List<CarModel> RangeOf(int maker) { var l = new List<CarModel>(); foreach (var m in S.models) if (m.maker == maker && m.status == ModelStatus.Ready) l.Add(m); return l; }

        /// <summary>Expected monthly sales of a rival's car over all its regions, and what they earn before fixed costs.</summary>
        float Expect(CarModel m, int maker, float[] others, float price, double cost, float[] byCity, out double profit)
        {
            var r = Rate(m); float bel = Believed(m, r), total = 0, age = Age(m); int n = Data.segments.Length; profit = 0;
            for (int c = 0; c < Data.cities.Length; c++)
            {
                var city = Data.cities[c]; var o = OutletOf(maker, city); if (o == null) continue; float aware = Aware(city, maker) * Trust(maker, city), p = Abroad(maker, city) ? price * (1 + DutyOf(city)) : price, sales = 0;
                for (int i = 0; i < n; i++) { float a = Appeal(Local(city, i), r, bel, p, Reputation(maker), aware, age); sales += Buyers(city, i) * a / (others[c * n + i] + a); }
                if (!o.home) sales = Math.Min(sales, Capacity(o)); if (byCity != null) byCity[c] = sales; total += sales; profit += sales * (price - cost - Freight(maker, city));
            }
            return total;
        }

        /// <summary>Price with the highest expected monthly profit within the maker's capacity.</summary>
        int BestPrice(CarModel m, int maker, float[] others, out double profit)
        {
            double cost = RivalUnitCost(m) + ClaimCost(m) * (1 - Rate(m).Reliability) * 1.4; profit = double.MinValue; int best = 0; var c = S.rivals[maker - 1];
            for (double k = 1.12; k < 2.6; k *= 1.06)
            {
                float sales = Expect(m, maker, others, (float)(cost * k), cost, null, out double p); if (sales > c.capacity * 1.15f) p *= c.capacity * 1.15f / sales;
                if (p > profit) { profit = p; best = (int)Math.Round(cost * k / 5) * 5; }
            }
            return best;
        }

        void TickRivals()
        {
            for (int i = 0; i < S.rivals.Count; i++)
            {
                var c = S.rivals[i]; if (c.closed) continue; c.progress += Math.Min(c.planned, c.capacity) / MonthDays;
                while (c.progress >= 1)
                {
                    c.progress--; CarModel m = null; foreach (var x in RangeOf(i + 1)) if (m == null || x.planned - x.builtMonth > m.planned - m.builtMonth) m = x; if (m == null) break;
                    double parts = PartsCost(m) * 0.96; if (c.cash < parts) { c.progress = 0; break; }
                    c.cash -= parts; m.stockLimit++; m.built++; m.builtMonth++;
                }
            }
        }

        void MonthlyRivals()
        {
            for (int i = 0; i < S.rivals.Count; i++)
            {
                var c = S.rivals[i]; var d = Data.rivals[c.def]; int maker = i + 1; if (!c.closed) RivalQuality(i);
                if (c.closed) { if (S.day - c.closedDay >= 300) Reopen(i); continue; }
                var range = RangeOf(maker); if (range.Count == 0) continue; double labour = 0; foreach (var m in range) labour += RivalLabour(m) / range.Count; double selling = 0; foreach (var o in S.outlets) if (o.maker == maker && !o.home) selling += Upkeep(o);
                double fixedCost = RivalOverhead * priceNow * HomeOf(maker).rent + c.capacity * labour + selling; c.cash -= fixedCost; double reserve = (5000 + c.capacity * 350) * priceNow; if (c.cash > reserve) c.cash -= (c.cash - reserve) * 0.5; /* paid out to the owners */ c.profitMonth -= fixedCost + c.capacity * CapacityCost * priceNow * 0.012;
                c.profitLast = c.profitMonth; c.soldLast = c.soldMonth; c.badMonths = c.profitMonth < 0 ? c.badMonths + 1 : 0; c.profitMonth = 0; c.soldMonth = 0; c.planned = 0; float want = 0; string move = null;
                foreach (var m in range)
                {   // price follows demand and rivals, but only in steps a customer would accept
                    var others = Others(m); int stock = m.stockLimit, old = m.price, target = BestPrice(m, maker, others, out _); if (stock > Math.Max(3, m.soldLast * 1.5f)) target = (int)(target * 0.94f); else if (stock == 0 && m.missedLast > 0) target = (int)(target * 1.04f); if (c.war > S.day) target = (int)(target * 0.93f);
                    m.price = (int)Math.Round(Math.Max(m.price * 0.93f, Math.Min(m.price * 1.05f, target)) / 5) * 5; float w = Expect(m, maker, others, m.price, 0, null, out _); want += w;
                    m.planned = (int)Math.Max(0, Math.Round(w * 1.05f + Math.Max(1.5f, w * 0.4f) - stock)); c.planned += m.planned;
                    if (m.price < old - 4) move = $"Cut the {m.name} to ${m.price:N0} to move stock"; else if (m.price > old + 4 && move == null) move = $"Raised the {m.name} to ${m.price:N0} on strong demand";
                }
                if (d.bent == "price" && c.war < S.day - 700 && S.leader == 0 && c.badMonths < 2 && c.cash > 3000 && Rnd() < 0.12f) { c.war = S.day + 210; Publish("rival", $"{d.name} takes up the fight", $"The house will not leave the front rank to {S.company} without a struggle and lowers its prices for the season.", range[range.Count - 1], S.day - S.lastMajorNews > 15); }
                c.plan = c.war > S.day ? $"Undercutting {S.company}" : move ?? (c.planned > c.capacity ? "Selling all it can build" : "Holding steady");
                double place = CapacityCost * priceNow; if (c.planned > c.capacity * 1.1f && c.cash > place * 2 + 900) { int add = (int)Math.Min(1 + c.capacity * 0.12f, (c.cash - 900) / place); c.capacity += add; c.cash -= add * place; c.plan = $"Enlarging its works to {c.capacity:0} cars a month"; }
                else if (c.badMonths >= 3 && c.capacity > 2) { c.capacity = Math.Max(2, c.capacity * 0.8f); c.plan = "Laying off staff after poor months"; }
                if (Rnd() < (0.05f + 0.035f * Behind(c)) * (d.bent == "engineer" ? 1.5f : d.bent == "craft" ? 0.75f : 1) && c.cash > 1500) RivalLearns(c); MoveRival(i, range);
                bool due = S.day - c.lastLaunch > 330 + 30 * i && (S.day - c.lastLaunch > 600 || c.badMonths >= 2 || want < c.capacity * 0.75f || Rnd() < 0.18f);
                if (due && c.cash > 1000) NewRivalModel(i, range.Count > 1 ? range[0] : want > c.capacity ? range[0] : null);
                if (c.cash < -400 || c.badMonths > 14 && c.cash < 300) Close(i);
            }
        }

        /// <summary>Projects a rival could take up now, oldest first.</summary>
        List<TechDef> Open(RivalState c) { var l = new List<TechDef>(); foreach (var t in Data.techs) if (!t.later && t.year <= Year && !c.techs.Contains(t.id) && Array.TrueForAll(t.needs, c.techs.Contains)) l.Add(t); l.Sort((a, b) => a.year != b.year ? a.year.CompareTo(b.year) : string.CompareOrdinal(a.id, b.id)); return l; }
        int Behind(RivalState c) => Open(c).Count;
        void RivalLearns(RivalState c)
        {
            var l = Open(c); if (l.Count == 0) return;
            var pick = l[Rnd(Math.Min(3, l.Count))]; c.techs.Add(pick.id); c.cash -= Math.Min(pick.cost * 0.6, c.cash * 0.25); c.plan = $"Mastered: {pick.name.ToLowerInvariant()}";
        }

        /// <summary>Rivals open, enlarge and close agencies for the same reasons and at the same prices as the player.</summary>
        void MoveRival(int i, List<CarModel> range)
        {
            var c = S.rivals[i]; int maker = i + 1; string name = Data.rivals[c.def].name; bool Matters(string city) => S.outlets.Exists(o => o.maker == 0 && o.city == city);
            foreach (var o in S.outlets.FindAll(x => x.maker == maker && !x.home))
            {
                double earned = o.revenueMonth - o.costMonth - Upkeep(o); o.closedMonths = earned < 0 ? o.closedMonths + 1 : 0;
                if (o.closedMonths >= 6 && (S.day - c.lastMove > 60 || c.cash < 500)) { S.outlets.Remove(o); c.lastMove = S.day; c.plan = $"Withdrew from {City(o.city).name}"; if (Matters(o.city)) Publish("rival", $"{name} leaves {City(o.city).name}", $"The agency of {name} has closed its doors for want of customers. Those who still wanted one must now choose another make.", null, false); return; }
                if (o.missedMonth >= 2 && o.level < Data.outlets.Length && c.cash > OutletCost(maker, City(o.city), o.level + 1) * 3) { c.cash -= OutletCost(maker, City(o.city), o.level + 1); o.level++; c.plan = $"Enlarged its agency in {City(o.city).name}"; return; }
            }
            int agencies = 0; foreach (var o in S.outlets) if (o.maker == maker) agencies++; if (agencies > 4 || S.day - c.lastMove < 240 || c.cash < 2500 || c.badMonths > 0 || Rnd() > 0.3f) return; CityDef best = null; double bestGain = 120;
            foreach (var city in Data.cities)
            {
                if (OutletOf(maker, city, true) != null) continue; double cost = OutletCost(maker, city, 1); if (cost > c.cash * 0.4) continue; double gain = -Data.outlets[0].upkeep * city.agency * priceNow;
                foreach (var m in range) { float sales = 0; foreach (float x in Forecast(m.design, m.grades, m.test, m.price, m, maker, city)) sales += x; gain += Math.Min(sales * 2.5f, Data.outlets[0].capacity) * (m.price - RivalUnitCost(m) - Freight(maker, city)); } // the name becomes known in time
                if (gain > bestGain) { bestGain = gain; best = city; }
            }
            if (best == null) return; c.cash -= OutletCost(maker, best, 1); S.outlets.Add(new Outlet { maker = maker, city = best.id, level = 1, opens = S.day + OpeningDays(maker, best) }); Know(best.id, maker, 0.12f); c.lastMove = S.day; c.plan = $"Opening an agency in {best.name}";
            Publish("rival", $"{name} comes to {best.name}", $"{name} of {HomeOf(maker).name} has rented a showroom in {best.name}. Local makers will not have the buyers to themselves.", range[range.Count - 1], Matters(best.id) && S.day - S.lastMajorNews > 30);
        }

        /// <summary>Designs candidates from the parts the house masters, judges them against the current markets and builds the best.</summary>
        void NewRivalModel(int i, CarModel old)
        {
            bool surprise = Rnd() < 0.15f; var c = S.rivals[i]; var d = Data.rivals[c.def]; var rng = new Random((int)(S.rng & 0x7fffffff)); Rnd(); CarModel best = null; double bestProfit = 0; var others = Others(old);
            for (int n = 0, tries = 0; n < 60 && tries < 1500; tries++)
            {
                var v = Catalog.Compose(rng, x => RivalKnows(c, x.id) ? 1 + 2.5f * Math.Max(0, (TechFor(x.id)?.year ?? 1908) - (Year - 9)) / 9 : 0); if (v == null) continue; n++; var paint = Catalog.Data.paints[rng.Next(Catalog.Data.paints.Length)]; if (paint.tech != "" && !c.techs.Contains(paint.tech)) paint = Catalog.Data.paints[rng.Next(16)]; v.paint = paint.id; v.paint2 = "black"; BestFittings(v, c);
                var m = new CarModel { maker = i + 1, design = v, grades = new[] { d.grades[rng.Next(2)], d.grades[rng.Next(2)], d.grades[rng.Next(2)] }, test = 1 + rng.Next(2), launched = S.day };
                var r = Rate(m); m.record = 0.5f * c.reputation / 100 + 0.5f * r.Reliability; m.price = BestPrice(m, i + 1, others, out double p);
                if (d.lean == 2 && m.price < 1500 * priceNow) p *= 0.4; if (d.lean == 0 && m.price > 1100 * priceNow) p *= 0.6; if (!surprise) p *= Character(d.bent, v, r, m); // houses keep their character unless it hurts, and now and then surprise everybody
                if (best == null || p > bestProfit) { best = m; bestProfit = p; }
            }
            c.lastLaunch = S.day; if (best == null || bestProfit <= 0) return;
            string name = d.names[c.nameIndex % d.names.Length] + (c.nameIndex >= d.names.Length ? c.nameIndex >= 2 * d.names.Length ? " III" : " II" : ""); c.nameIndex++;
            best.id = S.nextModel++; best.name = best.design.name = name; best.status = ModelStatus.Ready; best.stockLimit = 0; if (old != null) { best.parent = old.id; best.generation = old.generation + 1; best.record = 0.6f * best.record + 0.4f * old.record; } HideFlaws(best); best.planned = (int)Math.Ceiling(c.capacity / 2); c.planned += best.planned; c.cash -= Data.tests[best.test].cost + 200; c.profitMonth -= Data.tests[best.test].cost + 200;
            if (old != null) { old.status = ModelStatus.Retired; old.ended = S.day; } S.models.Add(best); c.plan = $"Launched the {name}"; foreach (var o in S.outlets) if (o.maker == i + 1) Know(o.city, i + 1, 0.05f);
            bool near = S.outlets.Exists(o => o.maker == i + 1 && S.outlets.Exists(x => x.maker == 0 && x.city == o.city));
            Publish("rival", $"{d.name} unveils the {name}", $"{Praise(Rate(best))} It {(old != null ? $"replaces the {old.name} and " : "")}costs ${best.price:N0} in {HomeOf(i + 1).name}. Other makers will want to look at their own prices.", best, near && S.day - S.lastMajorNews > 12);
        }

        /// <summary>How well a design suits what a house stands for, as a factor on what it expects to earn.</summary>
        float Character(string bent, VehicleDefinition v, Ratings r, CarModel m)
        {
            switch (bent)
            {
                case "price": return 0.75f + 0.5f * Clamp(1.4f - m.price / (900 * priceNow)); case "craft": return 0.6f + 0.35f * r.Finish + 0.35f * r.Comfort; case "sport": return 0.6f + 0.75f * r.Performance; case "haul": return 0.7f + 0.35f * r.Cargo + 0.3f * r.Reliability;
                case "engineer": { float fresh = 0; foreach (var id in v.modules) if (TechFor(id) is TechDef t && t.year > Year - 5) fresh++; return 0.7f + 0.12f * fresh; } default: return 1;
            }
        }

        void Close(int i)
        {
            var c = S.rivals[i]; c.closed = true; c.closedDay = S.day; c.plan = "Closed"; var range = RangeOf(i + 1); CarModel last = range.Count > 0 ? range[range.Count - 1] : null;
            foreach (var m in S.models) if (m.maker == i + 1) { m.status = ModelStatus.Retired; m.stockLimit = 0; } S.outlets.RemoveAll(o => o.maker == i + 1);
            Publish("rival", $"{Data.rivals[c.def].name} fails", $"After months of losses the makers of the {last?.name} have dismissed their men in {HomeOf(i + 1).name}. Their former customers must now look elsewhere.", last, true);
        }

        void Reopen(int i)
        {
            var c = S.rivals[i]; var d = Data.rivals[c.def]; c.closed = false; c.cash = d.cash * priceNow * 1.5; c.capacity = d.capacity; c.badMonths = 0; c.reputation = 45; c.lastLaunch = c.lastMove = S.day - 400; var known = new List<string>(c.techs);
            SettleRival(i); foreach (var t in known) if (!c.techs.Contains(t)) c.techs.Add(t); NewRivalModel(i, null);
        }
    }
}
