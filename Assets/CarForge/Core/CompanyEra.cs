using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    /// <summary>
    /// The passing of time outside the works: prices, wages, the number of buyers and what they are used to, and the
    /// events of the day. Everything follows from the month, so nothing here has to be saved.
    /// </summary>
    public partial class CompanySim
    {
        int eraMonth = -1; float[] partsAt, wagesAt, dutyAt, wanted, purse; float priceNow = 1, othersNow = 1, developNow = 1; Ratings standard;
        readonly Dictionary<string, TechDef> partTech = new Dictionary<string, TechDef>();

        /// <summary>The year with the months as a fraction.</summary>
        public float YearNow => YearOf(Month); float YearOf(int month) => Data.startYear + (Data.startMonth - 1 + month) / 12f;
        float Curve(float[] v, float year)
        {
            var y = Data.era.years; if (year <= y[0]) return v[0]; for (int i = 1; i < y.Length; i++) if (year < y[i]) return v[i - 1] + (v[i] - v[i - 1]) * (year - y[i - 1]) / (y[i] - y[i - 1]); return v[v.Length - 1];
        }

        public int StartOf(EventDef e) => (e.year - Data.startYear) * 12 + e.month - Data.startMonth;
        public bool Active(EventDef e) { int s = StartOf(e); return Month >= s && Month < s + e.months; }
        static bool Touches(EventDef e, CityDef c) => e.countries.Length == 0 || Array.IndexOf(e.countries, c.country) >= 0;
        /// <summary>What is going on in one region now, or anywhere.</summary>
        public List<EventDef> Happening(CityDef c = null) { var l = new List<EventDef>(); foreach (var e in Data.events) if (Active(e) && (c == null || Touches(e, c))) l.Add(e); return l; }

        void RefreshEra()
        {
            if (eraMonth == Month && partsAt != null) return; eraMonth = Month; int nc = Data.cities.Length, ns = Data.segments.Length; float y = YearNow; var st = Data.era.standards;
            partsAt = new float[nc]; wagesAt = new float[nc]; dutyAt = new float[nc]; wanted = new float[nc * ns]; purse = new float[nc * ns]; priceNow = Curve(Data.era.prices, y); othersNow = Curve(Data.era.others, y); developNow = Curve(Data.era.development, y);
            standard = new Ratings { Performance = Curve(st.performance, y), Reliability = Curve(st.reliability, y), Comfort = Curve(st.comfort, y), Finish = Curve(st.finish, y), Room = Curve(st.room, y), Economy = Curve(st.economy, y), Cargo = Curve(st.cargo, y) };
            for (int c = 0; c < nc; c++)
            {
                var city = Data.cities[c]; partsAt[c] = priceNow; wagesAt[c] = Curve(Data.era.wages, y); dutyAt[c] = city.duty; for (int i = 0; i < ns; i++) { wanted[c * ns + i] = (float)Math.Pow(Curve(Data.era.buyers[i].v, y), city.growth); purse[c * ns + i] = Curve(Data.era.budgets[i].v, y); }
                foreach (var e in Data.events) if (Active(e) && Touches(e, city)) { partsAt[c] *= e.parts; wagesAt[c] *= e.wages; if (e.duty >= 0) dutyAt[c] = e.duty; for (int i = 0; i < ns; i++) { wanted[c * ns + i] *= e.buyers[i]; purse[c * ns + i] *= e.budget; } }
            }
            Localise();
        }

        int Index(CityDef c) => Array.IndexOf(Data.cities, c);
        /// <summary>Prices in general, 1908 = 1.</summary>
        public float PriceLevel => priceNow;
        public float WageLevel(CityDef c) => wagesAt[Index(c)] * c.wages;
        public float DutyOf(CityDef c) => dutyAt[Index(c)];
        /// <summary>Monthly pay: agreed when prices were those of 1908 and moving with the wages of the day.</summary>
        public int Pay(Worker w) => (int)Math.Round(w.wage * wagesAt[Index(home)]);

        /// <summary>What buyers are used to by now. A car is judged against this, so standing still means falling behind.</summary>
        public Ratings Standard => standard;
        Ratings Judge(Ratings raw)
        {
            raw.Performance = Clamp(raw.Performance / standard.Performance); raw.Comfort = Clamp(raw.Comfort / standard.Comfort); raw.Finish = Clamp(raw.Finish / standard.Finish); raw.Room = Clamp(raw.Room / standard.Room); raw.Economy = Clamp(raw.Economy / standard.Economy); raw.Cargo = Clamp(raw.Cargo / standard.Cargo); return raw;
        }

        /// <summary>Parts get cheaper for years after they first appear, as more makers offer them.</summary>
        public float Maturity(string part) { partTech.TryGetValue(part, out var t); return 0.62f + 0.38f * (float)Math.Exp(-Math.Max(0, YearNow - Math.Max(1908.2f, t?.year ?? 0)) / 9); }

        /// <summary>Tells the player about events as they begin and end.</summary>
        void EraNews()
        {
            foreach (var e in Data.events)
            {
                int s = StartOf(e); if (Month != s && !(Month == s + e.months && e.kind == "economy" && e.months > 5)) continue; bool here = e.countries.Length == 0 || Touches(e, Home) || S.outlets.Exists(o => o.maker == 0 && Touches(e, City(o.city)));
                if (Month == s) { Publish(e.kind, e.headline, e.body, null, here && (e.kind == "economy" || Touches(e, Home))); if (here) Send("world", "", "The bookkeeper", e.name, $"{e.tip}. Think about what we build, where we sell it and how much lies in stock.", "Market", false, true); }
                else if (here) Send("world", "", "The bookkeeper", $"Over: {e.name.ToLowerInvariant()}", "Trade is finding its way back to normal. Prices and orders will show it within weeks.", "Market", false, true);
            }
        }
    }
}
