using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// The world: a few sales regions round important cities, the agencies through which makers reach them, and what
    /// distance and borders cost. A region without an agency of the company cannot be sold to.
    /// </summary>
    public partial class CompanySim
    {
        CityDef home; SegmentDef[][] local;
        public CityDef Home => home; public CityDef HomeOf(int maker) => maker == 0 ? home : City(Data.rivals[maker - 1].home);
        public CityDef City(string id) { foreach (var c in Data.cities) if (c.id == id) return c; return null; }
        public MarketState Market(string city) => S.markets.Find(m => m.city == city);

        /// <summary>Settles the company in its city and works out the buyer groups of every region: same people, other budgets and priorities.</summary>
        void Localise()
        {
            home = City(S.home); local = new SegmentDef[Data.cities.Length][];
            for (int c = 0; c < local.Length; c++)
            {
                var d = Data.cities[c]; local[c] = new SegmentDef[Data.segments.Length];
                for (int i = 0; i < Data.segments.Length; i++)
                {
                    var s = Data.segments[i]; float rel = Math.Max(0.02f, s.reliability + d.reliability), per = Math.Max(0.02f, s.performance + d.performance), com = s.comfort <= 0 ? 0 : Math.Max(0.02f, s.comfort + d.comfort), fin = s.finish <= 0 ? 0 : Math.Max(0.02f, s.finish + d.finish), room = s.room <= 0 ? 0 : Math.Max(0.02f, s.room + d.room), own = s.economy + s.cargo, k = (s.reliability + s.performance + s.comfort + s.finish + s.room + own) / (rel + per + com + fin + room + own);
                    local[c][i] = new SegmentDef { id = s.id, name = s.name, tip = s.tip, icon = s.icon, buyers = s.buyers * d.buyers[i], growth = s.growth * d.growth, budget = s.budget * d.budgets[i] * (purse == null ? 1 : purse[c * Data.segments.Length + i]), economy = s.economy * k, cargo = s.cargo * k, sense = s.sense, want = s.want, reliability = rel * k, performance = per * k, comfort = com * k, finish = fin * k, room = room * k };
                }
            }
        }
        /// <summary>A buyer group as it is in one region.</summary>
        public SegmentDef Local(CityDef c, int seg) => local[Array.IndexOf(Data.cities, c)][seg];

        void OpenMarkets()
        {
            foreach (var c in Data.cities) if (Market(c.id) == null) S.markets.Add(new MarketState { city = c.id, aware = new float[Data.rivals.Length + 1], queue = new float[Data.segments.Length] });
            S.outlets.Add(new Outlet { city = S.home, home = true, level = 1 }); Know(S.home, 0, S.awareness);
        }

        public float Aware(CityDef c, int maker) => S.markets[Array.IndexOf(Data.cities, c)].aware[maker];
        void Know(string city, int maker, float more) { var a = Market(city).aware; a[maker] = Clamp(a[maker] + more); }

        /// <summary>People buy more readily from a maker of their own city or country, whose works can mend the car.</summary>
        public float Trust(int maker, CityDef c) => HomeOf(maker) == c ? 1.3f : Abroad(maker, c) ? 0.8f : 1;

        // ---------------------------------------------------------------- distance and borders

        /// <summary>Great-circle distance in kilometres.</summary>
        public static double Distance(CityDef a, CityDef b)
        {
            const double k = Math.PI / 180; double s = Math.Sin((b.lat - a.lat) * k / 2), t = Math.Sin((b.lon - a.lon) * k / 2); return 12742 * Math.Asin(Math.Sqrt(s * s + Math.Cos(a.lat * k) * Math.Cos(b.lat * k) * t * t));
        }
        public bool Abroad(int maker, CityDef c) => HomeOf(maker).country != c.country;
        /// <summary>Carriage of one car to a region, paid by the maker. Cars sold at home are driven away from the works.</summary>
        public double Freight(int maker, CityDef c) => HomeOf(maker) == c ? 0 : Math.Round((12 + Distance(HomeOf(maker), c) * 0.011) * priceNow);
        /// <summary>What the buyer pays: the maker's price, and import duty for a car from abroad.</summary>
        public float PriceIn(CarModel m, CityDef c) => Abroad(m.maker, c) ? m.price * (1 + DutyOf(c)) : m.price;

        // ---------------------------------------------------------------- agencies

        public Outlet OutletOf(int maker, CityDef c, bool planned = false) { foreach (var o in S.outlets) if (o.maker == maker && o.city == c.id && (planned || o.opens <= S.day)) return o; return null; }
        public bool SellsIn(int maker, CityDef c) => OutletOf(maker, c) != null;
        public int Capacity(Outlet o) => o.home ? 9999 : Data.outlets[o.level - 1].capacity;
        public double OutletCost(int maker, CityDef c, int level) => Math.Round(Data.outlets[level - 1].cost * c.agency * (1 + Distance(HomeOf(maker), c) / 12000 + (Abroad(maker, c) ? 0.15 : 0)) * priceNow / 10) * 10;
        public double Upkeep(Outlet o) => o.home ? 0 : Math.Round(Data.outlets[o.level - 1].upkeep * City(o.city).agency * priceNow);
        public double Advertising(CityDef c, int level) => Math.Round(Data.advertising[level] * c.agency * priceNow);
        public int OpeningDays(int maker, CityDef c) => 12 + (int)(Distance(HomeOf(maker), c) / 300);

        /// <summary>Opens an agency, or enlarges the one that is there. Null on success.</summary>
        public string Invest(CityDef c)
        {
            var o = OutletOf(0, c, true); if (o != null && o.home) return "Buyers here come to the works. No agency is needed"; if (o != null && o.opens > S.day) return "The agency has not opened yet"; int level = o == null ? 1 : o.level + 1; if (level > Data.outlets.Length) return "This is the largest agency there is";
            double cost = OutletCost(0, c, level); if (S.cash < cost) return $"{Data.outlets[level - 1].name} in {c.name} costs ${cost:N0}"; S.cash -= cost; Book.cashSelling -= cost;
            if (o != null) { o.level = level; o.costMonth += cost; return null; }
            S.outlets.Add(new Outlet { city = c.id, level = 1, opens = S.day + OpeningDays(0, c), costMonth = cost }); Know(c.id, 0, 0.10f); return null;
        }
        public string CloseOutlet(Outlet o) { if (o.home) return "The company sells from its own works here"; S.outlets.Remove(o); return null; }

        void PayOutlets()
        {
            foreach (var o in S.outlets) if (o.maker == 0) { double cost = (o.opens <= S.day ? Upkeep(o) : 0) + Advertising(City(o.city), o.marketing); S.cash -= cost; Book.cashSelling -= cost; o.costMonth += cost; }
        }

        /// <summary>Names are forgotten slowly; advertising and a shop window keep them alive.</summary>
        void MonthlyMarkets()
        {
            foreach (var m in S.markets) for (int i = 0; i < m.aware.Length; i++) { m.aware[i] *= 0.99f; if (i == 0 && m.city == S.home) m.aware[i] = Math.Max(0.15f, m.aware[i]); }
            foreach (var o in S.outlets)
            {
                float push = o.maker > 0 ? 0.045f : o.marketing == 0 ? 0.012f : 0.02f + 0.03f * o.marketing; if (o.maker == 0) push += 0.015f * Cover("sales"); if (o.opens <= S.day) Know(o.city, o.maker, push * (1 - Aware(City(o.city), o.maker)));
                o.soldLast = o.soldMonth; o.missedLast = o.missedMonth; o.revenueLast = o.revenueMonth; o.costLast = o.costMonth; o.soldMonth = o.missedMonth = 0; o.revenueMonth = o.costMonth = 0;
            }
        }

        /// <summary>What one region thinks of a model, most important first: for the market page and the map.</summary>
        public List<string> Explain(CityDef c, CarModel m)
        {
            var l = new List<string>(); var o = OutletOf(m.maker, c); if (o == null) { l.Add(m.maker == 0 ? "The company does not sell here" : "Not sold here"); return l; } var r = Rate(m); float bel = Believed(m, r), aware = Aware(c, m.maker);
            for (int i = 0; i < Data.segments.Length; i++) { var shares = Shares(c, i, out _); var mine = shares.Find(x => x.Model == m); string why = Reason(c, i, r, bel, m.price, m.maker); if (why == "A good match" && shares.Count > 0 && shares[0].Model != m) why = $"Likes it, but prefers the {shares[0].Model.name}"; l.Add($"{Data.segments[i].name}: {(mine == null ? 0 : mine.Part):P0} choose it. {why}"); }
            if (aware < 0.35f) l.Add($"Only {aware:P0} of buyers know the name. Advertising and sales make it known"); if (Abroad(m.maker, c) && DutyOf(c) > 0) l.Add($"Import duty makes it ${PriceIn(m, c):N0} here instead of ${m.price:N0}"); if (Freight(m.maker, c) > 0) l.Add($"Carriage takes ${Freight(m.maker, c):N0} from every sale");
            if (!o.home && o.soldLast >= Capacity(o)) l.Add($"The agency handled all {Capacity(o)} cars it can in a month"); return l;
        }
    }
}
